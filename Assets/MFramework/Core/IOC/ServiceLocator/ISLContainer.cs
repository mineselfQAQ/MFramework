using System;

namespace MFramework.Core.IOC
{
    public interface ISLContainer : ISLContainerRegistry, ISLContainerProvider, ISLContainerChecker, IDisposable
    {
    }

    public interface ISLContainerRegistry
    {
        /// <summary>
        /// 每次调用 Resolve 时执行工厂；容器不缓存、不跟踪或释放返回值，也不保证返回新的对象实例。
        /// 返回对象由其实际所有者按生命周期释放。
        /// </summary>
        void RegisterFactory<T>(Func<T> factory);
        /// <summary>
        /// 注册由调用方创建并拥有的实例。容器不会释放该实例。
        /// </summary>
        void RegisterSingleton<T>(T instance);

        /// <summary>
        /// 注册单例工厂。容器在首次解析时创建实例，并在容器释放时释放该实例（如果实例实现了 IDisposable）。
        /// </summary>
        void RegisterSingleton<T>(Func<T> factory);
    }
    
    public interface ISLContainerProvider
    {
        T Resolve<T>();
    }

    public interface ISLContainerChecker
    {
        /// <summary>
        /// 检查指定服务类型是否已注册，不触发解析或实例创建。
        /// </summary>
        bool IsRegistered<T>();
    }
}
