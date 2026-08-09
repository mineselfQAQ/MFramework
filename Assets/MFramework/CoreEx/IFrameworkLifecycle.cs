namespace MFramework.Core.CoreEx
{
    /// <summary>
    /// 拥有一组完整的框架启动与关闭职责。
    /// </summary>
    public interface IFrameworkLifecycle
    {
        void Bootstrap();

        void Shutdown();
    }
}
