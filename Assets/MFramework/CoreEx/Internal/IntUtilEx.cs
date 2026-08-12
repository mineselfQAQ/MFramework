namespace MFramework.Core.Internal
{
    /// <summary>
    /// 内置功能(仅供框架使用)
    /// </summary>
    internal static class IntUtilEx
    {
        # region Debug
        internal static CallerLocation GetCallerLocation(string file, int line, string member)
        {
            return CallerLocation.From(file, line, member);
        }
        # endregion
    }
}
