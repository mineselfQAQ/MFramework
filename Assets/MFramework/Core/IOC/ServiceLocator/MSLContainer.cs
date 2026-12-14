using System;
using System.Collections.Generic;

namespace MFramework.Core.IOC
{
    /// <summary>
    /// IOC 服务定位器的基础实现。
    /// </summary>
    public class MSLContainer : ISLContainer
    {
        private enum SLMode
        {
            Singleton, // 单例
            Factory, // 每次解析调用工厂，不缓存结果
        }
        
        private readonly Dictionary<Type, IFactory> _factoryDic = new Dictionary<Type, IFactory>(); // 键为服务类型，值为对应的工厂。
        private readonly List<IFactory> _createdSingletonFactories = new List<IFactory>();
        // 键为依赖方，值为该单例直接依赖的服务；仅记录容器拥有的单例工厂。
        private readonly Dictionary<IFactory, HashSet<IFactory>> _singletonDependencies = new Dictionary<IFactory, HashSet<IFactory>>();
        // 记录当前工厂创建链，用于捕获工厂内部的嵌套 Resolve。
        private readonly List<IFactory> _resolvingFactories = new List<IFactory>();
        private bool _disposed;
        
        public void RegisterFactory<T>(Func<T> factory)
        {
            ThrowIfDisposed();
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Factory, containerOwnsInstance: false));
        }
        
        public void RegisterSingleton<T>(T instance)
        {
            ThrowIfDisposed();
            if (instance is null) throw new ArgumentNullException(nameof(instance));

            Register<T>(new Factory<T>(() => instance, SLMode.Singleton, containerOwnsInstance: false));
        }
        
        public void RegisterSingleton<T>(Func<T> factory)
        {
            ThrowIfDisposed();
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Singleton, containerOwnsInstance: true));
        }

        public void RegisterDependency<TDependent, TDependency>()
        {
            ThrowIfDisposed();

            IFactory dependent = GetRegisteredFactory(typeof(TDependent));
            IFactory dependency = GetRegisteredFactory(typeof(TDependency));

            if (!dependent.ShouldTrackForDisposal || !dependency.ShouldTrackForDisposal)
            {
                throw new UnityFrameworkException(
                    $"只能为容器拥有的单例工厂声明生命周期依赖：{typeof(TDependent)} -> {typeof(TDependency)}");
            }

            AddSingletonDependency(dependent, dependency);
        }

        public T Resolve<T>()
        {
            ThrowIfDisposed();
            if (_factoryDic.TryGetValue(typeof(T), out IFactory registeredFactory))
            {
                IFactory<T> factory = (IFactory<T>)registeredFactory;

                EnsureNotResolving(registeredFactory);
                TrackNestedSingletonDependency(registeredFactory);
                _resolvingFactories.Add(registeredFactory);

                try
                {
                    T instance = factory.Create();
                    if (factory.ShouldTrackForDisposal && factory.TryMarkTrackedForDisposal())
                    {
                        _createdSingletonFactories.Add(factory);
                    }

                    return instance;
                }
                finally
                {
                    _resolvingFactories.RemoveAt(_resolvingFactories.Count - 1);
                }
            }

            throw new UnityFrameworkException($"类型未注册：{typeof(T)}");
        }

        public bool IsRegistered<T>()
        {
            ThrowIfDisposed();
            return _factoryDic.ContainsKey(typeof(T));
        }

        public void Dispose()
        {
            if (_disposed) return;

            List<IFactory> disposalOrder = GetDisposalOrder();

            // 释放期间拒绝解析，避免已注册服务在 Dispose 时重入容器。
            _disposed = true;

            List<Exception> exceptions = null;
            for (int i = 0; i < disposalOrder.Count; i++)
            {
                try
                {
                    disposalOrder[i].Dispose();
                }
                catch (Exception exception)
                {
                    if (exceptions == null) exceptions = new List<Exception>();
                    exceptions.Add(exception);
                }
            }

            _factoryDic.Clear();
            _createdSingletonFactories.Clear();
            _singletonDependencies.Clear();
            _resolvingFactories.Clear();

            if (exceptions != null)
            {
                throw new AggregateException("释放 Service Locator 注册项时发生异常。", exceptions);
            }
        }

        private void ThrowIfDisposed()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(MSLContainer));
        }

        private void Register<T>(IFactory<T> factory)
        {
            if (_factoryDic.ContainsKey(typeof(T)))
            {
                throw new UnityFrameworkException($"类型已注册：{typeof(T)}");
            }

            _factoryDic[typeof(T)] = factory;
        }

        private IFactory GetRegisteredFactory(Type serviceType)
        {
            if (_factoryDic.TryGetValue(serviceType, out IFactory factory))
            {
                return factory;
            }

            throw new UnityFrameworkException($"类型未注册：{serviceType}");
        }

        private void TrackNestedSingletonDependency(IFactory dependency)
        {
            if (!dependency.ShouldTrackForDisposal) return;

            for (int i = _resolvingFactories.Count - 1; i >= 0; i--)
            {
                IFactory dependent = _resolvingFactories[i];
                if (dependent.ShouldTrackForDisposal)
                {
                    AddSingletonDependency(dependent, dependency);
                    return;
                }
            }
        }

        private void AddSingletonDependency(IFactory dependent, IFactory dependency)
        {
            if (ReferenceEquals(dependent, dependency))
            {
                throw new UnityFrameworkException($"检测到循环依赖：{dependent.ServiceType} -> {dependency.ServiceType}");
            }

            if (!_singletonDependencies.TryGetValue(dependent, out HashSet<IFactory> dependencies))
            {
                dependencies = new HashSet<IFactory>();
                _singletonDependencies[dependent] = dependencies;
            }

            if (!dependencies.Add(dependency)) return;

            if (HasDependencyPath(dependency, dependent))
            {
                dependencies.Remove(dependency);
                if (dependencies.Count == 0) _singletonDependencies.Remove(dependent);

                throw new UnityFrameworkException(
                    $"检测到循环依赖：{dependent.ServiceType} -> {dependency.ServiceType}");
            }
        }

        private bool HasDependencyPath(IFactory start, IFactory target)
        {
            var visited = new HashSet<IFactory>();
            var pending = new Stack<IFactory>();
            pending.Push(start);

            while (pending.Count > 0)
            {
                IFactory current = pending.Pop();
                if (!visited.Add(current)) continue;
                if (ReferenceEquals(current, target)) return true;

                if (_singletonDependencies.TryGetValue(current, out HashSet<IFactory> dependencies))
                {
                    foreach (IFactory dependency in dependencies)
                    {
                        pending.Push(dependency);
                    }
                }
            }

            return false;
        }

        private void EnsureNotResolving(IFactory factory)
        {
            int cycleStart = _resolvingFactories.IndexOf(factory);
            if (cycleStart < 0) return;

            var path = new List<string>();
            for (int i = cycleStart; i < _resolvingFactories.Count; i++)
            {
                path.Add(_resolvingFactories[i].ServiceType.ToString());
            }

            path.Add(factory.ServiceType.ToString());
            throw new UnityFrameworkException($"解析服务时检测到循环依赖：{string.Join(" -> ", path)}");
        }

        private List<IFactory> GetDisposalOrder()
        {
            var createdFactories = new HashSet<IFactory>(_createdSingletonFactories);
            var dependencyCounts = new Dictionary<IFactory, int>();
            var creationIndexes = new Dictionary<IFactory, int>();
            var readyFactories = new List<IFactory>();
            var disposalOrder = new List<IFactory>(_createdSingletonFactories.Count);

            for (int i = 0; i < _createdSingletonFactories.Count; i++)
            {
                IFactory factory = _createdSingletonFactories[i];
                dependencyCounts[factory] = 0;
                creationIndexes[factory] = i;
            }

            foreach (IFactory dependent in _createdSingletonFactories)
            {
                if (!_singletonDependencies.TryGetValue(dependent, out HashSet<IFactory> dependencies)) continue;

                foreach (IFactory dependency in dependencies)
                {
                    if (!createdFactories.Contains(dependency)) continue;
                    dependencyCounts[dependency]++;
                }
            }

            foreach (IFactory factory in _createdSingletonFactories)
            {
                if (dependencyCounts[factory] == 0) readyFactories.Add(factory);
            }

            while (readyFactories.Count > 0)
            {
                int latestCreationIndex = 0;
                for (int i = 1; i < readyFactories.Count; i++)
                {
                    if (creationIndexes[readyFactories[i]] > creationIndexes[readyFactories[latestCreationIndex]])
                    {
                        latestCreationIndex = i;
                    }
                }

                IFactory factory = readyFactories[latestCreationIndex];
                readyFactories.RemoveAt(latestCreationIndex);
                disposalOrder.Add(factory);

                if (!_singletonDependencies.TryGetValue(factory, out HashSet<IFactory> dependencies)) continue;

                foreach (IFactory dependency in dependencies)
                {
                    if (!createdFactories.Contains(dependency)) continue;

                    dependencyCounts[dependency]--;
                    if (dependencyCounts[dependency] == 0) readyFactories.Add(dependency);
                }
            }

            if (disposalOrder.Count != _createdSingletonFactories.Count)
            {
                throw new UnityFrameworkException("释放单例时检测到循环依赖。");
            }

            return disposalOrder;
        }

        private class Factory<T> : IFactory<T>
        {
            private readonly Func<T> _creator;
            private readonly Lazy<T> _lazy;
            private readonly bool _containerOwnsInstance;
            private bool _tracked;
            private bool _disposed;

            public SLMode Mode { get; }
            public Type ServiceType => typeof(T);
            public bool ShouldTrackForDisposal => _containerOwnsInstance;

            public Factory(Func<T> creator, SLMode mode, bool containerOwnsInstance)
            {
                Mode = mode;
                _containerOwnsInstance = containerOwnsInstance;

                if (mode == SLMode.Singleton) _lazy = new Lazy<T>(creator);
                else _creator = creator;
            }

            public T Create()
            {
                T instance = Mode == SLMode.Singleton
                    ? _lazy.Value
                    : _creator();

                if (instance is null)
                {
                    throw new UnityFrameworkException($"类型创建失败：{typeof(T)}");
                }

                return instance;
            }

            object IFactory.Create() => Create();

            public bool TryMarkTrackedForDisposal()
            {
                if (!ShouldTrackForDisposal || _tracked) return false;

                _tracked = true;
                return true;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;

                if (_containerOwnsInstance &&
                    _lazy.IsValueCreated &&
                    _lazy.Value is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }
        }

        private interface IFactory : IDisposable
        {
            object Create();
            SLMode Mode { get; }
            Type ServiceType { get; }
            bool ShouldTrackForDisposal { get; }
            bool TryMarkTrackedForDisposal();
        }
        
        private interface IFactory<T> : IFactory
        {
            new T Create();
        }
    }
}
