using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;

using MFramework.Core.Event;
using MFramework.Core.Tracker;

namespace MFramework.Core.CoreEx
{
    public enum CoreState
    {
        None,
        Bootstrapping,
        Bootstrapped,
        Initializing,
        Running,
        ShuttingDown,
        Shutdown,
        Failed
    }

    /// <summary>
    /// 框架核心。
    /// </summary>
    public class MFrameworkCore : IRuntimeServiceContext, IModuleContext
    {
        private readonly List<IFrameworkLifecycle> _lifecycles = new();
        private readonly List<IFrameworkLifecycle> _startedLifecycles = new();
        private readonly List<IRuntimeService> _runtimeServices = new();
        private readonly List<IRuntimeService> _initializedRuntimeServices = new();

        private readonly List<IRuntimeUpdateService> _runtimeUpdateServices = new();
        private readonly List<IRuntimeFixedUpdateService> _runtimeFixedUpdateServices = new();
        private readonly List<IRuntimeLateUpdateService> _runtimeLateUpdateServices = new();
        private readonly List<IRuntimeApplicationFocusService> _runtimeApplicationFocusServices = new();
        private readonly List<IRuntimeApplicationPauseService> _runtimeApplicationPauseServices = new();

        private readonly TrackerEventPublisher _trackerEventPublisher;
        private readonly TrackerCollector _trackerCollector = new TrackerCollector();
        private MTracker _runningTracker;

        private Action<TrackerStartedEvent> _onBootstrapping;
        private Action<TrackerStoppedEvent> _onBootstrapped;
        private Action<TrackerStartedEvent> _onInitializing;
        private Action<TrackerStoppedEvent> _onInitialized;
        private Action<TrackerStartedEvent> _onShuttingDown;
        private Action<TrackerStoppedEvent> _onShutdown;

        private CoreState _state = CoreState.None;
        private bool _containerDisposed;

        protected MEventBus EventBus { get; } = new MEventBus();

        public CoreState State => _state;
        public Exception Failure { get; private set; }
        public IDIContainer Container { get; }
        public bool IsApplicationPaused { get; private set; }
        public bool HasApplicationFocus { get; private set; } = true;

        public MFrameworkCore(IDIContainer container = null)
        {
            Container = container;

            // Running不单独设置事件：OnInitialized之后即进入Running，OnShuttingDown之前即离开Running。
            EventBus.Register<TrackerStartedEvent>(OnBootstrapping);
            EventBus.Register<TrackerStoppedEvent>(OnBootstrapped);
            EventBus.Register<TrackerStartedEvent>(OnInitializing);
            EventBus.Register<TrackerStoppedEvent>(OnInitialized);
            EventBus.Register<TrackerStartedEvent>(OnShuttingDown);
            EventBus.Register<TrackerStoppedEvent>(OnShutdown);

            _trackerEventPublisher = new TrackerEventPublisher(EventBus);
        }

        public void OnBootstrapping(Action<TrackerStartedEvent> action) => _onBootstrapping = action;
        public void OnBootstrapped(Action<TrackerStoppedEvent> action) => _onBootstrapped = action;
        public void OnInitializing(Action<TrackerStartedEvent> action) => _onInitializing = action;
        public void OnInitialized(Action<TrackerStoppedEvent> action) => _onInitialized = action;
        public void OnShuttingDown(Action<TrackerStartedEvent> action) => _onShuttingDown = action;
        public void OnShutdown(Action<TrackerStoppedEvent> action) => _onShutdown = action;

        protected virtual void OnBootstrapping(TrackerStartedEvent e)
        {
            if (e.Name == "BOOTSTRAP")
            {
                _onBootstrapping?.Invoke(e);
            }
        }

        protected virtual void OnBootstrapped(TrackerStoppedEvent e)
        {
            if (e.Name == "BOOTSTRAP" && e.Succeeded)
            {
                _onBootstrapped?.Invoke(e);
            }
        }

        protected virtual void OnInitializing(TrackerStartedEvent e)
        {
            if (e.Name == "INITIALIZE")
            {
                _onInitializing?.Invoke(e);
            }
        }

        protected virtual void OnInitialized(TrackerStoppedEvent e)
        {
            if (e.Name == "INITIALIZE" && e.Succeeded)
            {
                _onInitialized?.Invoke(e);
            }
        }

        protected virtual void OnShuttingDown(TrackerStartedEvent e)
        {
            if (e.Name == "SHUTDOWN")
            {
                _onShuttingDown?.Invoke(e);
            }
        }

        protected virtual void OnShutdown(TrackerStoppedEvent e)
        {
            if (e.Name == "SHUTDOWN" && e.Succeeded)
            {
                _onShutdown?.Invoke(e);
            }
        }

        #region Core

        public virtual void Bootstrap()
        {
            EnsureState(CoreState.None);
            _state = CoreState.Bootstrapping;

            try
            {
                RunTrackedOperation(1, "BOOTSTRAP", () =>
                {
                    foreach (var lifecycle in _lifecycles)
                    {
                        lifecycle.Bootstrap();
                        _startedLifecycles.Add(lifecycle);
                    }
                });

                _state = CoreState.Bootstrapped;
            }
            catch (Exception exception)
            {
                var failure = CleanupAfterFailure(exception, "框架启动失败");
                if (ReferenceEquals(failure, exception)) throw;

                throw failure;
            }
        }

        public virtual void Initialize()
        {
            EnsureState(CoreState.Bootstrapped);
            _state = CoreState.Initializing;
            IRuntimeService initializingService = null;

            try
            {
                RunTrackedOperation(2, "INITIALIZE", () =>
                {
                    foreach (var service in _runtimeServices)
                    {
                        initializingService = service;
                        service.Initialize();
                        _initializedRuntimeServices.Add(service);
                        initializingService = null;
                    }
                });

                _runningTracker = MTrackerFactory.CreateTracker(3, "RUNNING", _trackerEventPublisher, _trackerCollector);
                _runningTracker.Start();

                _state = CoreState.Running;
            }
            catch (Exception exception)
            {
                var failure = CleanupAfterFailure(exception, "框架初始化失败", initializingService);
                if (ReferenceEquals(failure, exception)) throw;

                throw failure;
            }
        }

        public virtual void Shutdown()
        {
            if (_state == CoreState.None || _state == CoreState.Shutdown || _state == CoreState.Failed) return;
            if (_state != CoreState.Bootstrapped && _state != CoreState.Running)
            {
                throw new CSharpFrameworkException($"非法状态转换: 当前-{_state} 需要-{CoreState.Bootstrapped}或{CoreState.Running}");
            }

            _state = CoreState.ShuttingDown;
            var cleanupExceptions = new List<Exception>();
            MTracker shutdownTracker = null;

            TryCleanup(StopRunningTracker, cleanupExceptions);

            try
            {
                shutdownTracker = MTrackerFactory.CreateTracker(4, "SHUTDOWN", _trackerEventPublisher, _trackerCollector);
                shutdownTracker.Start();
            }
            catch (Exception exception)
            {
                cleanupExceptions.Add(exception);
            }

            ShutdownInitializedRuntimeServices(cleanupExceptions);
            ShutdownLifecycles(cleanupExceptions);
            ClearRuntimeServiceCollections();
            DisposeContainer(cleanupExceptions);

            if (shutdownTracker != null)
            {
                bool shutdownSucceeded = cleanupExceptions.Count == 0;
                TryCleanup(() => shutdownTracker.Stop(shutdownSucceeded), cleanupExceptions);
            }

            TryCleanup(EventBus.Clear, cleanupExceptions);

            if (cleanupExceptions.Count == 0)
            {
                _state = CoreState.Shutdown;
                return;
            }

            Failure = new AggregateException("框架关闭失败", cleanupExceptions);
            _state = CoreState.Failed;
            throw Failure;
        }

        public virtual void FixedUpdate()
        {
            if (_state != CoreState.Running) return;

            foreach (var service in _runtimeFixedUpdateServices)
            {
                service.FixedUpdate();
            }
        }

        public virtual void Update()
        {
            if (_state != CoreState.Running) return;

            foreach (var service in _runtimeUpdateServices)
            {
                service.Update();
            }
        }

        public virtual void LateUpdate()
        {
            if (_state != CoreState.Running) return;

            foreach (var service in _runtimeLateUpdateServices)
            {
                service.LateUpdate();
            }
        }

        public virtual void OnApplicationFocus(bool hasFocus)
        {
            if (_state != CoreState.Running) return;

            HasApplicationFocus = hasFocus;

            foreach (var service in _runtimeApplicationFocusServices)
            {
                service.OnApplicationFocus(hasFocus);
            }
        }

        public virtual void OnApplicationPause(bool pauseStatus)
        {
            if (_state != CoreState.Running) return;

            IsApplicationPaused = pauseStatus;

            foreach (var service in _runtimeApplicationPauseServices)
            {
                service.OnApplicationPause(pauseStatus);
            }
        }

        public virtual bool Register(IRuntimeService service)
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            if (_runtimeServices.Contains(service)) return false;

            _runtimeServices.Add(service);

            if (service is IRuntimeFixedUpdateService fixedUpdateService)
            {
                _runtimeFixedUpdateServices.Add(fixedUpdateService);
            }
            if (service is IRuntimeUpdateService updateService)
            {
                _runtimeUpdateServices.Add(updateService);
            }
            if (service is IRuntimeLateUpdateService lateUpdateService)
            {
                _runtimeLateUpdateServices.Add(lateUpdateService);
            }
            if (service is IRuntimeApplicationPauseService applicationPauseService)
            {
                _runtimeApplicationPauseServices.Add(applicationPauseService);
            }
            if (service is IRuntimeApplicationFocusService applicationFocusService)
            {
                _runtimeApplicationFocusServices.Add(applicationFocusService);
            }

            try
            {
                if (service is IRuntimeServiceWithContext serviceWithContext)
                {
                    serviceWithContext.BindContext(this);
                }
            }
            catch
            {
                Unregister(service);
                throw;
            }

            return true;
        }

        public virtual bool Unregister(IRuntimeService service)
        {
            if (service == null) return false;

            bool removed = _runtimeServices.Remove(service);

            if (service is IRuntimeFixedUpdateService fixedUpdateService)
            {
                _runtimeFixedUpdateServices.Remove(fixedUpdateService);
            }
            if (service is IRuntimeUpdateService updateService)
            {
                _runtimeUpdateServices.Remove(updateService);
            }
            if (service is IRuntimeLateUpdateService lateUpdateService)
            {
                _runtimeLateUpdateServices.Remove(lateUpdateService);
            }
            if (service is IRuntimeApplicationPauseService applicationPauseService)
            {
                _runtimeApplicationPauseServices.Remove(applicationPauseService);
            }
            if (service is IRuntimeApplicationFocusService applicationFocusService)
            {
                _runtimeApplicationFocusServices.Remove(applicationFocusService);
            }

            return removed;
        }

        #endregion

        public void AddLifecycle(IFrameworkLifecycle lifecycle)
        {
            EnsureState(CoreState.None);
            if (lifecycle == null || _lifecycles.Contains(lifecycle)) return;

            _lifecycles.Add(lifecycle);
        }

        public string GetLog()
        {
            return _trackerCollector.GetLog();
        }

        private Exception CleanupAfterFailure(
            Exception primaryException,
            string message,
            IRuntimeService partiallyInitializedService = null)
        {
            var cleanupExceptions = new List<Exception>();

            TryCleanup(StopRunningTracker, cleanupExceptions);

            if (partiallyInitializedService != null)
            {
                TryCleanup(partiallyInitializedService.Shutdown, cleanupExceptions);
            }

            ShutdownInitializedRuntimeServices(cleanupExceptions);
            ShutdownLifecycles(cleanupExceptions);
            ClearRuntimeServiceCollections();
            DisposeContainer(cleanupExceptions);
            TryCleanup(EventBus.Clear, cleanupExceptions);

            _state = CoreState.Failed;

            if (cleanupExceptions.Count == 0)
            {
                Failure = primaryException;
                return primaryException;
            }

            cleanupExceptions.Insert(0, primaryException);
            Failure = new AggregateException(message, cleanupExceptions);
            return Failure;
        }

        private void ShutdownInitializedRuntimeServices(List<Exception> cleanupExceptions)
        {
            for (int i = _initializedRuntimeServices.Count - 1; i >= 0; i--)
            {
                TryCleanup(_initializedRuntimeServices[i].Shutdown, cleanupExceptions);
            }

            _initializedRuntimeServices.Clear();
        }

        private void ShutdownLifecycles(List<Exception> cleanupExceptions)
        {
            for (int i = _startedLifecycles.Count - 1; i >= 0; i--)
            {
                TryCleanup(_startedLifecycles[i].Shutdown, cleanupExceptions);
            }

            _startedLifecycles.Clear();
            _lifecycles.Clear();
        }

        private void ClearRuntimeServiceCollections()
        {
            _runtimeServices.Clear();
            _runtimeFixedUpdateServices.Clear();
            _runtimeUpdateServices.Clear();
            _runtimeLateUpdateServices.Clear();
            _runtimeApplicationFocusServices.Clear();
            _runtimeApplicationPauseServices.Clear();
        }

        private void DisposeContainer(List<Exception> cleanupExceptions)
        {
            if (_containerDisposed || Container == null) return;

            _containerDisposed = true;
            TryCleanup(Container.Dispose, cleanupExceptions);
        }

        private void StopRunningTracker()
        {
            var runningTracker = _runningTracker;
            _runningTracker = null;
            runningTracker?.Stop();
        }

        private void RunTrackedOperation(int id, string name, Action operation)
        {
            var tracker = MTrackerFactory.CreateTracker(id, name, _trackerEventPublisher, _trackerCollector);
            Exception operationException = null;

            try
            {
                tracker.Start();
                operation();
            }
            catch (Exception exception)
            {
                operationException = exception;
            }

            try
            {
                tracker.Stop(operationException == null);
            }
            catch (Exception trackerException)
            {
                if (operationException == null) throw;

                throw new AggregateException($"{name}失败，且Tracker关闭时发生错误", operationException, trackerException);
            }

            if (operationException != null)
            {
                ExceptionDispatchInfo.Capture(operationException).Throw();
            }
        }

        private void EnsureState(CoreState required)
        {
            if (_state != required)
            {
                throw new CSharpFrameworkException($"非法状态转换: 当前-{_state} 需要-{required}");
            }
        }

        private static void TryCleanup(Action cleanup, List<Exception> cleanupExceptions)
        {
            try
            {
                cleanup();
            }
            catch (Exception exception)
            {
                cleanupExceptions.Add(exception);
            }
        }
    }
}
