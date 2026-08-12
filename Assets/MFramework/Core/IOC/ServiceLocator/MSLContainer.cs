using System;
using System.Collections.Generic;

namespace MFramework.Core.IOC
{
    /// <summary>
    /// IOC的Service Locator实现，仅实现最基础功能
    /// </summary>
    public class MSLContainer : ISLContainer, ISLContainerChecker
    {
        private enum SLMode
        {
            Singleton, // 单例
            Transient, // 瞬态
        }
        
        private readonly Dictionary<Type, object> _factoryDic = new Dictionary<Type, object>(); // Key-Type Value-IFactory<T>
        
        public void RegisterTransient<T>(T instance)
        {
            if (instance is null) throw new ArgumentNullException(nameof(instance));

            Register<T>(new Factory<T>(() => instance, SLMode.Transient));
        }
        
        public void RegisterTransient<T>(Func<T> factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Transient));
        }
        
        public void RegisterSingleton<T>(T instance)
        {
            if (instance is null) throw new ArgumentNullException(nameof(instance));

            Register<T>(new Factory<T>(() => instance, SLMode.Singleton));
        }
        
        public void RegisterSingleton<T>(Func<T> factory)
        {
            if (factory == null) throw new ArgumentNullException(nameof(factory));

            Register<T>(new Factory<T>(factory, SLMode.Singleton));
        }

        public T Resolve<T>()
        {
            if (_factoryDic.TryGetValue(typeof(T), out object obj))
            {
                IFactory<T> factory = (IFactory<T>)obj;
                return factory.Create();
            }

            throw new UnityFrameworkException($"类型未注册：{typeof(T)}");
        }

        public bool IsRegistered<T>()
        {
            return _factoryDic.ContainsKey(typeof(T));
        }

        public bool IsTransient<T>()
        {
            if (_factoryDic.TryGetValue(typeof(T), out object obj))
            {
                IFactory<T> factory = (IFactory<T>)obj;
                if(factory.Mode == SLMode.Transient)
                {
                    return true;
                }
            }
            return false;
        }
        
        public bool IsInstance<T>()
        {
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

            public SLMode Mode { get; }

            public Factory(Func<T> creator, SLMode mode)
            {
                Mode = mode;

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
                if (Mode == SLMode.Singleton &&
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
