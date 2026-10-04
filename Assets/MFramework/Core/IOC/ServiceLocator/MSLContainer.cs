using System;
using System.Collections.Generic;

namespace MFramework.Core.IOC
{
    /// <summary>
    /// IOC 服务定位器的基础实现。
    /// </summary>
    public class MSLContainer : ISLContainer, ISLContainerChecker
    {
        private enum SLMode
        {
            Singleton, // 单例
            Factory, // 每次解析调用工厂，不缓存结果
        }
        
        private readonly Dictionary<Type, object> _factoryDic = new Dictionary<Type, object>(); // 键为服务类型，值为对应的工厂。
        private bool _disposed;
        
        public void RegisterFactory<T>(Func<T> factory)
        {
            ThrowIfDisposed();
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Factory, false));
        }
        
        public void RegisterSingleton<T>(T instance)
        {
            ThrowIfDisposed();
            if (instance is null) throw new ArgumentNullException(nameof(instance));

            Register<T>(new Factory<T>(() => instance, SLMode.Singleton, false));
        }
        
        public void RegisterSingleton<T>(Func<T> factory)
        {
            ThrowIfDisposed();
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Singleton, true));
        }

        public T Resolve<T>()
        {
            ThrowIfDisposed();
            if (_factoryDic.TryGetValue(typeof(T), out object obj))
            {
                IFactory<T> factory = (IFactory<T>)obj;
                return factory.Create();
            }

            throw new UnityFrameworkException($"类型未注册：{typeof(T)}");
        }

        public bool IsRegistered<T>()
        {
            ThrowIfDisposed();
            return _factoryDic.ContainsKey(typeof(T));
        }

        public bool IsFactory<T>()
        {
            ThrowIfDisposed();
            if (_factoryDic.TryGetValue(typeof(T), out object obj))
            {
                IFactory<T> factory = (IFactory<T>)obj;
                if(factory.Mode == SLMode.Factory)
                {
                    return true;
                }
            }
            return false;
        }
        
        public bool IsInstance<T>()
        {
            ThrowIfDisposed();
            if (_factoryDic.TryGetValue(typeof(T), out object obj))
            {
                IFactory<T> factory = (IFactory<T>)obj;
                if(factory.Mode == SLMode.Singleton)
                {
                    return true;
                }
            }
            return false;
        }

        public void Dispose()
        {
            if (_disposed) return;

            // 释放期间拒绝解析，避免已注册服务在 Dispose 时重入容器。
            _disposed = true;

            List<Exception> exceptions = null;
            foreach (object registeredFactory in _factoryDic.Values)
            {
                try
                {
                    ((IFactory)registeredFactory).Dispose();
                }
                catch (Exception exception)
                {
                    if (exceptions == null) exceptions = new List<Exception>();
                    exceptions.Add(exception);
                }
            }

            _factoryDic.Clear();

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
            private readonly bool _ownsSingleton;
            private bool _disposed;

            public SLMode Mode { get; }

            public Factory(Func<T> creator, SLMode mode, bool ownsSingleton)
            {
                Mode = mode;
                _ownsSingleton = ownsSingleton;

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

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;

                if (_ownsSingleton &&
                    Mode == SLMode.Singleton &&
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
        }
        
        private interface IFactory<T> : IFactory
        {
            new T Create();
        }
    }
}
