using System;
using System.Runtime.CompilerServices;

using MFramework.Core.Internal;

using UnityEngine;

namespace MFramework.Core
{
    public abstract class LogBase : ILog
    {
        protected abstract string SrcName { get; }

        private readonly MLog.LogFilter? _logFilter;

        protected LogBase()
        {
        }

        protected LogBase(MLog.LogFilter logFilter)
        {
            _logFilter = logFilter;
        }

        public void D(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
        {
            if (GetLogFilter() > MLog.LogFilter.Debug) return;

            DInternal(message, BuildCallerLocation(file, line, member));
        }

        public void W(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
        {
            if (GetLogFilter() > MLog.LogFilter.Warning) return;

            WInternal(message, BuildCallerLocation(file, line, member));
        }

        public void E(
            object message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
        {
            if (GetLogFilter() > MLog.LogFilter.Error) return;

            EInternal(message, BuildCallerLocation(file, line, member));
        }

        public void EX(
            Exception exception,
            object message = null,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
        {
            if (exception == null) throw new ArgumentNullException(nameof(exception));
            if (GetLogFilter() > MLog.LogFilter.Error) return;

            string callerLocation = BuildCallerLocation(file, line, member);
            string info = LogFormatter.Build(
                MLog.LogLevel.Exception,
                SrcName,
                callerLocation,
                ExLog.Build(exception, message));

            Debug.LogError(info);
        }

        protected virtual void DInternal(object message, string callerLocation)
        {
            string info = LogFormatter.Build(MLog.LogLevel.Debug, SrcName, callerLocation, message);
            Debug.Log(info);
        }

        protected virtual void WInternal(object message, string callerLocation)
        {
            string info = LogFormatter.Build(MLog.LogLevel.Warning, SrcName, callerLocation, message);
            Debug.LogWarning(info);
        }

        protected virtual void EInternal(object message, string callerLocation)
        {
            string info = LogFormatter.Build(MLog.LogLevel.Error, SrcName, callerLocation, message);

            string stackTrace = GetStackTrace(3);
            if (stackTrace != null)
            {
                Debug.LogError($"{info}\n{stackTrace}");
            }
            else
            {
                Debug.LogError(info);
            }
        }

        private MLog.LogFilter GetLogFilter()
        {
            return _logFilter ?? MLog.GetDefaultLogFilter();
        }

        private static string GetStackTrace(int skipFrames)
        {
#if !UNITY_EDITOR
            var stackTrace = new System.Diagnostics.StackTrace(skipFrames, true);
            return stackTrace.ToString();
#else
            return null;
#endif
        }

        private static string BuildCallerLocation(string file, int line, string member)
        {
            CallerLocation location = IntUtilEx.GetCallerLocation(file, line, member);
            return location.ToString();
        }
    }
}
