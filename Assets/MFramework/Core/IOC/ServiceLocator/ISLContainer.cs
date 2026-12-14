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
        /// 工厂创建期间的嵌套 Resolve 会自动记录生命周期依赖；实例创建完成后才解析并长期持有的依赖，使用 RegisterDependency 显式声明。
        /// </summary>
        void RegisterSingleton<T>(Func<T> factory);

        /// <summary>
        /// 显式声明两个由容器拥有的单例之间的生命周期依赖。
        /// dependent 的释放先于 dependency；适用于单例创建完成后才解析并长期持有 dependency 的场景。
        /// 两个类型必须已经通过单例工厂注册。
        /// </summary>
        void RegisterDependency<TDependent, TDependency>();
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
