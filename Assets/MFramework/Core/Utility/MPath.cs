using System.IO;

using UnityEngine;

namespace MFramework.Core
{
    /// <summary>
    /// 框架统一路径入口。仅描述路径，不隐式创建目录。
    /// </summary>
    public static class MPath
    {
        public static readonly string ASSETS_PATH = Application.dataPath;
        public static readonly string STREAMING_ASSETS_PATH = Application.streamingAssetsPath;
        public static readonly string PERSISTENT_DATA_PATH = Application.persistentDataPath;
        public static readonly string TEMPORARY_CACHE_PATH = Application.temporaryCachePath;

        public static readonly string FRAMEWORK_PERSISTENT_PATH = Path.Combine(PERSISTENT_DATA_PATH, "MFramework");
        public static readonly string LOG_DIRECTORY_PATH = Path.Combine(FRAMEWORK_PERSISTENT_PATH, "Logs");
        public static readonly string SETTINGS_DIRECTORY_PATH = Path.Combine(FRAMEWORK_PERSISTENT_PATH, "Settings");
    }
}
