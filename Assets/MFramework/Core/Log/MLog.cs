using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

using MFramework.Core.CoreEx;
using MFramework.Core.Tracker;

using UnityEngine;

namespace MFramework.Core
{
    /// <summary>
    /// Log系统(控制台输出+输出日志)
    /// </summary>
    public static class MLog
    {
        public enum LogFilter : byte
        {
            /// <summary>
            /// 记录：Exception Error Warning Debug
            /// </summary>
            Debug, // 默认值

            /// <summary>
            /// 记录：Exception Error Warning
            /// </summary>
            Warning,

            /// <summary>
            /// 记录：Exception Error
            /// </summary>
            Error,

            /// <summary>
            /// 不记录
            /// </summary>
            Off,
        }


        public enum LogLevel : byte
        {
            Error, // 默认值
            Warning,
            Debug,
            Exception,
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal const LogFilter BUILD_FILTER = LogFilter.Debug;
#else
        internal const LogFilter BUILD_FILTER = LogFilter.Error;
#endif

        private static ILog _default;
        public static ILog Default => _default ??= new UserLog();
        private static ILog _selfLog;

        private static readonly Dictionary<Type, UserLog> _userLogs = new Dictionary<Type, UserLog>();

        private static LogFilter _logFilter;

        private static FileStream _stream;
        private static StreamWriter _writer;

        private static LogType? _lastLogType;
        private static bool _isBootstrapped;

        private const string FILE_NAME = "log.txt";

        public static void Bootstrap()
        {
            if (_isBootstrapped) return;

            _default = Default;
            _selfLog = new InternalLog();
            _lastLogType = null;

#if !UNITY_EDITOR
            try
            {
                Directory.CreateDirectory(MPath.LOG_DIRECTORY_PATH);
                string path = GetLogFilePath();
                _stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
                var writer = new StreamWriter(_stream, Encoding.UTF8);
                _writer = writer;
                _writer.WriteLine("==================================");
                _writer.WriteLine($"===日志开始[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]===");
                _writer.WriteLine("==================================");

                Application.logMessageReceived += OnLogCallback;
            }
            catch
            {
                Application.logMessageReceived -= OnLogCallback;
                StreamWriter writer = _writer;
                _writer = null;
                _stream = null;
                writer?.Dispose();
                throw;
            }
#endif

            _isBootstrapped = true;
            _selfLog.D("Log模块：开启");
        }

        public static void Shutdown(MFrameworkCore core)
        {
            if (!_isBootstrapped) return;

            try
            {
#if !UNITY_EDITOR
                Application.logMessageReceived -= OnLogCallback;
                if (_writer != null)
                {
                    _writer.WriteLine("==================================");
                    _writer.WriteLine($"===日志结束[{DateTime.Now:yyyy-MM-dd HH:mm:ss}]===");
                    _writer.WriteLine("==================================");

                    string log = core?.GetLog() ?? string.Empty;
                    _writer.WriteLine(log);
                    if (core?.Failure != null)
                    {
                        _writer.WriteLine("框架失败：");
                        _writer.WriteLine(core.Failure);
                    }

                    _selfLog?.D($"程序退出  {typeof(TrackerCollector)}统计情况：\n{log}");
                    _writer.Flush();
                    _stream?.Flush(flushToDisk: true);
                }
#endif
            }
            finally
            {
                try
                {
#if !UNITY_EDITOR
                    StreamWriter writer = _writer;
                    _writer = null;
                    _stream = null;
                    writer?.Dispose();
#endif
                }
                finally
                {
                    _lastLogType = null;
                    _isBootstrapped = false;
                }
            }
        }

        public static UserLog Create<T>()
        {
            return GetOrCreateUserLog(typeof(T));
        }

        public static UserLog Create<T>(LogFilter filter)
        {
            return GetOrCreateUserLog(typeof(T), filter);
        }

        private static UserLog GetOrCreateUserLog(Type type, LogFilter? filter = null)
        {
            if (_userLogs.TryGetValue(type, out UserLog log))
            {
                return log;
            }

            UserLog newLog = filter == null
                ? new UserLog()
                : new UserLog(filter.Value);

            _userLogs.Add(type, newLog);
            return newLog;
        }

        // 仅应该调用一次
        internal static void SetDefaultLogFilter(LogFilter logFilter) => _logFilter = logFilter;

        public static LogFilter GetDefaultLogFilter() => _logFilter;

        private static void OnLogCallback(string logString, string stackTrace, LogType type)
        {
            string time = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}";

            bool isError = type == LogType.Exception || type == LogType.Error || type == LogType.Assert;
            bool lastIsError = _lastLogType == LogType.Exception ||
                                 _lastLogType == LogType.Error ||
                                 _lastLogType == LogType.Assert;

            if (isError && !lastIsError) _writer.WriteLine();
            if (type == LogType.Exception)
            {
                // Exception用Unity流程(自己throw/UnityAPI)
                _writer.WriteLine($"[{time}] {logString}\n{stackTrace.TrimEnd()}");
            }
            else
            {
                // ScriptOnly无法获取到stackTrace，所以实现在logString中
                _writer.WriteLine($"[{time}] {logString}");
            }
            if (isError) _writer.WriteLine();

            _lastLogType = type;

            if (isError)
            {
                _writer.Flush();
                _stream.Flush(flushToDisk: true);
            }
        }

        private static string GetLogFilePath()
        {
            return Path.Combine(MPath.LOG_DIRECTORY_PATH, FILE_NAME);
        }

#if UNITY_EDITOR
        [UnityEditor.Callbacks.OnOpenAsset(0)]
        public static bool OnOpenAsset(int instanceID, int line)
        {
            string stackTrace = GetStackTrace();
            string fileName = nameof(LogBase);

            if (!string.IsNullOrEmpty(stackTrace) && stackTrace.Contains($"{fileName}.cs"))
            {
                var matches = Regex.Match(stackTrace, @"\(at (.+)\)", RegexOptions.IgnoreCase);
                string pathLine = "";
                while (matches.Success)
                {
                    pathLine = matches.Groups[1].Value;

                    if (!pathLine.Contains($"{fileName}.cs"))
                    {
                        int splitIndex = pathLine.LastIndexOf(":");
                        string path = pathLine.Substring(0, splitIndex);
                        line = System.Convert.ToInt32(pathLine.Substring(splitIndex + 1));
                        string fullPath = Application.dataPath.Substring(0, Application.dataPath.LastIndexOf("Assets"));
                        fullPath = fullPath + path;
                        UnityEditorInternal.InternalEditorUtility.OpenFileAtLineExternal(fullPath.Replace('/', '\\'), line);
                        break;
                    }
                    matches = matches.NextMatch();
                }
                return true;
            }
            return false;
        }

        private static string GetStackTrace()
        {
            System.Type ConsoleWindowType = typeof(UnityEditor.EditorWindow).Assembly.GetType("UnityEditor.ConsoleWindow");
            FieldInfo fieldInfo = ConsoleWindowType.GetField
                ("ms_ConsoleWindow", BindingFlags.Static | BindingFlags.NonPublic);
            object consoleInstance = fieldInfo.GetValue(null);
            if (consoleInstance != null)
            {
                if ((object)UnityEditor.EditorWindow.focusedWindow == consoleInstance)
                {
                    fieldInfo = ConsoleWindowType.GetField
                        ("m_ActiveText", BindingFlags.Instance | BindingFlags.NonPublic);
                    string activeText = fieldInfo.GetValue(consoleInstance).ToString();

                    return activeText;
                }
            }
            return null;
        }
#endif
    }
}
