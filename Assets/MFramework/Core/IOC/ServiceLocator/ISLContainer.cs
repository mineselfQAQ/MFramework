using System;

namespace MFramework.Core.IOC
{
    public interface ISLContainer : ISLContainerRegistry, ISLContainerProvider
    {
    }

    public interface ISLContainerRegistry
    {
        /// <summary>
        /// 每次调用 Resolve 时执行工厂；容器不缓存返回值，也不保证返回新的对象实例。
        /// </summary>
        void RegisterFactory<T>(Func<T> factory);
        void RegisterSingleton<T>(T instance);
        void RegisterSingleton<T>(Func<T> factory);
    }
    
    public interface ISLContainerProvider
    {
        T Resolve<T>();
    }

    public interface ISLContainerChecker
    {
        bool IsRegistered<T>();
        bool IsFactory<T>();
        bool IsInstance<T>();
    }
}
