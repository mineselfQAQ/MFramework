using System;

namespace MFramework.Core
{
    internal static class ExLog
    {
        public static string Build(Exception exception, object message)
        {
            return message == null
                ? exception.ToString()
                : $"{message}\n{exception}";
        }
    }
}
