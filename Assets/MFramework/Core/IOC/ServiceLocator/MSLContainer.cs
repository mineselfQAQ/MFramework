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

        public T Resolve<T>()
        {
            ThrowIfDisposed();
            if (_factoryDic.TryGetValue(typeof(T), out IFactory registeredFactory))
            {
                IFactory<T> factory = (IFactory<T>)registeredFactory;
                T instance = factory.Create();
                if (factory.ShouldTrackForDisposal && factory.TryMarkTrackedForDisposal())
                {
                    _createdSingletonFactories.Add(factory);
                }

                return instance;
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

            // 释放期间拒绝解析，避免已注册服务在 Dispose 时重入容器。
            _disposed = true;

            List<Exception> exceptions = null;
            for (int i = _createdSingletonFactories.Count - 1; i >= 0; i--)
            {
                try
                {
                    _createdSingletonFactories[i].Dispose();
                }
                catch (Exception exception)
                {
                    if (exceptions == null) exceptions = new List<Exception>();
                    exceptions.Add(exception);
                }
            }

            _factoryDic.Clear();
            _createdSingletonFactories.Clear();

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

        private class Factory<T> : IFactory<T>
        {
            private readonly Func<T> _creator;
            private readonly Lazy<T> _lazy;
            private readonly bool _containerOwnsInstance;
            private bool _tracked;
            private bool _disposed;

            public SLMode Mode { get; }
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
            bool ShouldTrackForDisposal { get; }
            bool TryMarkTrackedForDisposal();
        }
        
        private interface IFactory<T> : IFactory
        {
            new T Create();
        }
    }
}
