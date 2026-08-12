using System;
using System.Runtime.CompilerServices;

using MFramework.Core.Internal;

namespace MFramework.Core.CoreEx
{
    public class CSharpFrameworkException : FrameworkException
    {
        public CSharpFrameworkException(
            string message,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
            : base(Build(message, file, line, member))
        {
        }

        public CSharpFrameworkException(
            string message,
            Exception innerException,
            [CallerFilePath] string file = "",
            [CallerLineNumber] int line = 0,
            [CallerMemberName] string member = "")
            : base(Build(message, file, line, member), innerException)
        {
        }

        private static string Build(
            string message,
            string file,
            int line,
            string member)
        {
            CallerLocation location = IntUtilEx.GetCallerLocation(file, line, member);
            return $"[E][I][{location}] {message}";
        }
    }
}
