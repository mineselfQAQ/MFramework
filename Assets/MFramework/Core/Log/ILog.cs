using System;
using System.Runtime.CompilerServices;

namespace MFramework.Core
{
    public interface ILog
    {
        /// <summary>
        /// 记录正常过程和调试信息。
        /// </summary>
        void D(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "");

        /// <summary>
        /// 记录已经恢复或降级处理的异常情况。
        /// </summary>
        void W(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "");

        /// <summary>
        /// 记录没有异常对象、通过明确失败值向调用方表达的操作失败。
        /// </summary>
        void E(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "");

        /// <summary>
        /// 记录当前层已经消费且不会继续向上抛出的异常。
        /// </summary>
        void EX(
            Exception exception,
            object message = null,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "");
    }
}
