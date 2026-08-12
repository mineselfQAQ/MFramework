using MFramework.Core.CoreEx;
using MFramework.Core.IOC;

namespace MFramework.Core
{
    /// <summary>
    /// Unity层扩展。
    /// </summary>
    public class MCore : MFrameworkCore
    {
        public MCore()
            : base(MIOCContainer.CreateDI())
        {
        }
    }
}
