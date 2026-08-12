using MFramework.Core.Internal;

namespace MFramework.Core
{
    /// <summary>
    /// 开发者Log
    /// </summary>
    public class UserLog : LogBase
    {
        public UserLog() { }
        
        public UserLog(MLog.LogFilter logFilter) : base(logFilter) { }

        protected override string SrcName => IntConsts.UserName;
    }
}
