using MFramework.Core.Internal;

namespace MFramework.Core
{
    /// <summary>
    /// 框架层面Log
    /// <para>
    /// InternalLog遵循DefaultLogFilter，具有相同的等级
    /// </para>
    /// </summary>
    public class InternalLog : LogBase
    {
        public InternalLog() { }
        
        public InternalLog(MLog.LogFilter logFilter) : base(logFilter) { }

        protected override string SrcName => IntConsts.InternalName;
    }
}
