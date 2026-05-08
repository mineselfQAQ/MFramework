using System.Security.Cryptography;
using MFramework.Core;
using System.IO;
using System;
using System.Text;

using MFramework.Util;
namespace MFramework
{
    public class AESUtlity
    {
        private static AesCryptoServiceProvider AESCSP;

        // 默认Key与IV（向量）  注意：提供*ASCII字符**（因为1个byte）
        private const string KEY = "mineself0817QAQx";
        private const string IV = "xQAQ0817mineself";

        public static int AESEncryptFile(string filePath, string outputPath, string key = KEY, string iv = IV)
        {
            CreateAESCSP(key, iv);
            ICryptoTransform trans = AESCSP.CreateEncryptor();

            return AESFile(trans, filePath, outputPath, key, iv);
        }
        public static int AESDecryptFile(string filePath, string outputPath, string key = KEY, string iv = IV)
        {
            CreateAESCSP(key, iv);
            ICryptoTransform trans = AESCSP.CreateDecryptor();

            return AESFile(trans, filePath, outputPath, key, iv);
        }
        public static byte[] AESDecryptFileToStream(string filePath, string key = KEY, string iv = IV)
        {
            CreateAESCSP(key, iv);
            ICryptoTransform trans = AESCSP.CreateDecryptor();

            return AESFileToStream(trans, filePath, key, iv);
        }
        public static string AESDecryptFileToCacheFile(string filePath, string key = KEY, string iv = IV)
        {
            return AESFileToCacheFile(filePath, key, iv);
        }

        private static int AESFile(ICryptoTransform trans, string filePath, string outputPath, string key = KEY, string iv = IV)
        {
            if (!File.Exists(filePath))
            {
                MLog.Default?.E($"AB加解密失败：输入文件不存在，file={filePath}");
                return -1;
            }

            int keyCount = key.Length;
            int ivCount = iv.Length;
            if (keyCount < 7 || keyCount > 16 || ivCount < 7 || ivCount > 16)
            {
                MLog.Default?.E($"AB加解密失败：Key或IV长度不合法，keyLength={keyCount}, ivLength={ivCount}");
                return -1;
            }

            if (AESEncryptOrDecrypt(filePath, outputPath, trans) == -1)
            {
                return -1;
            }

            return 1;
        }
        private static byte[] AESFileToStream(ICryptoTransform trans, string filePath, string key = KEY, string iv = IV)
        {
            if (!File.Exists(filePath))
            {
                MLog.Default?.E($"AB解密失败：输入文件不存在，file={filePath}");
                return null;
            }

            int keyCount = key.Length;
            int ivCount = iv.Length;
            if (keyCount < 7 || keyCount > 16 || ivCount < 7 || ivCount > 16)
            {
                MLog.Default?.E($"AB解密失败：Key或IV长度不合法，keyLength={keyCount}, ivLength={ivCount}");
                return null;
            }

            return AESDecryptStream(filePath, trans);
        }
        private static string AESFileToCacheFile(string filePath, string key = KEY, string iv = IV)
        {
            if (!File.Exists(filePath))
            {
                MLog.Default?.E($"AB解密失败：输入文件不存在，file={filePath}");
                return null;
            }

            int keyCount = key.Length;
            int ivCount = iv.Length;
            if (keyCount < 7 || keyCount > 16 || ivCount < 7 || ivCount > 16)
            {
                MLog.Default?.E($"AB解密失败：Key或IV长度不合法，keyLength={keyCount}, ivLength={ivCount}");
                return null;
            }

            string cacheFile = GetDecryptCacheFilePath(filePath);
            if (IsDecryptCacheValid(filePath, cacheFile))
            {
                return cacheFile;
            }

            CreateAESCSP(key, iv);
            using (ICryptoTransform trans = AESCSP.CreateDecryptor())
            {
                if (AESDecryptToFile(filePath, cacheFile, trans) == -1)
                {
                    return null;
                }
            }

            return cacheFile;
        }

        private static AesCryptoServiceProvider CreateAESCSP(string key, string iv)
        {
            // 已存在无需创建
            if (AESCSP != null)
            {
                return AESCSP;
            }

            // Tip：ASCII字符3bytes，那么16个以内一个16bytes
            byte[] keyBytes = System.Text.Encoding.ASCII.GetBytes(key);
            byte[] ivBytes = System.Text.Encoding.ASCII.GetBytes(iv);
            // 需要128bits的Key与IV（由Provider定义）
            byte[] keyBytes2 = new byte[16];
            byte[] ivBytes2 = new byte[16];
            Array.Copy(keyBytes, keyBytes2, keyBytes.Length);
            Array.Copy(ivBytes, ivBytes2, ivBytes.Length);

            // 创建Provider
            AESCSP = new AesCryptoServiceProvider()
            {
                Mode = CipherMode.CBC,
                Padding = PaddingMode.PKCS7,
                KeySize = 128,
                BlockSize = 128,
                Key = keyBytes2,
                IV = ivBytes2,
            };

            return AESCSP;
        }

        /// <summary>
        /// 加密或解密AES文件
        /// </summary>
        private static int AESEncryptOrDecrypt(string filePath, string outputPath, ICryptoTransform trans)
        {
            try
            {
                using (FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    byte[] inputBytes = null;
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        using (CryptoStream cryptoStream = new CryptoStream(memoryStream, trans, CryptoStreamMode.Write))
                        {
                            using (BinaryReader binaryReader = new BinaryReader(fileStream))
                            {
                                inputBytes = new byte[fileStream.Length];
                                binaryReader.Read(inputBytes, 0, inputBytes.Length);
                            }

                            cryptoStream.Write(inputBytes, 0, inputBytes.Length);
                            cryptoStream.FlushFinalBlock();

                            // 路径不一定存在需要创建，FileMode.OpenOrCreate不行（Create指的是文件创建而不是前面的文件夹）
                            MPathUtility.CreateFolderIfNotExist(outputPath, true);

                            using (FileStream fileStream2 = new FileStream(outputPath, FileMode.CreateNew, FileAccess.Write))
                            {
                                memoryStream.WriteTo(fileStream2);
                            }
                        }
                    }
                }

                return 1;
            }
            catch (Exception ex)
            {
                MLog.Default?.E($"AB加解密失败：file={filePath}, output={outputPath}, error={ex.Message}");
                return -1;
            }
        }
        private static byte[] AESDecryptStream(string filePath, ICryptoTransform trans)
        {
            try
            {
                byte[] outputBytes = null;
                using (FileStream fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    byte[] inputBytes = null;
                    using (MemoryStream memoryStream = new MemoryStream())
                    {
                        using (CryptoStream cryptoStream = new CryptoStream(memoryStream, trans, CryptoStreamMode.Write))
                        {
                            using (BinaryReader binaryReader = new BinaryReader(fileStream))
                            {
                                inputBytes = new byte[fileStream.Length];
                                binaryReader.Read(inputBytes, 0, inputBytes.Length);
                            }

                            cryptoStream.Write(inputBytes, 0, inputBytes.Length);
                            cryptoStream.FlushFinalBlock();

                            outputBytes = memoryStream.ToArray();
                        }
                    }
                }

                return outputBytes;
            }
            catch (Exception ex)
            {
                MLog.Default?.E($"AB解密到内存失败：file={filePath}, error={ex.Message}");
                return null;
            }
        }
        private static int AESDecryptToFile(string filePath, string outputPath, ICryptoTransform trans)
        {
            string tempOutputPath = $"{outputPath}.tmp";
            try
            {
                MPathUtility.CreateFolderIfNotExist(tempOutputPath, true);

                using (FileStream inputStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (FileStream outputStream = new FileStream(tempOutputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                using (CryptoStream cryptoStream = new CryptoStream(inputStream, trans, CryptoStreamMode.Read))
                {
                    cryptoStream.CopyTo(outputStream);
                }

                if (File.Exists(outputPath))
                {
                    File.Delete(outputPath);
                }

                File.Move(tempOutputPath, outputPath);
                File.SetLastWriteTimeUtc(outputPath, File.GetLastWriteTimeUtc(filePath));
                return 1;
            }
            catch (Exception ex)
            {
                DeleteFileIfExists(tempOutputPath);

                MLog.Default?.E($"AB解密到缓存文件失败：file={filePath}, output={outputPath}, error={ex.Message}");
                return -1;
            }
        }

        private static void DeleteFileIfExists(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                }
            }
            catch
            {
            }
        }

        private static bool IsDecryptCacheValid(string filePath, string cacheFile)
        {
            if (!File.Exists(cacheFile)) return false;
            if (new FileInfo(cacheFile).Length <= 0) return false;

            return File.GetLastWriteTimeUtc(cacheFile) >= File.GetLastWriteTimeUtc(filePath);
        }

        private static string GetDecryptCacheFilePath(string filePath)
        {
            FileInfo fileInfo = new FileInfo(filePath);
            string normalizedPath = filePath.Replace('\\', '/');
            string fileName = Path.GetFileName(filePath);
            string pathHash = GetPathHash(normalizedPath);
            return $"{MPathCache.TEMPORARY_CACHE_PATH}/MFramework/ABDecrypt/{pathHash}_{fileInfo.Length}_{fileInfo.LastWriteTimeUtc.Ticks}_{fileName}";
        }

        private static string GetPathHash(string value)
        {
            using (SHA1 sha1 = SHA1.Create())
            {
                byte[] hash = sha1.ComputeHash(Encoding.UTF8.GetBytes(value));
                StringBuilder builder = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }
    }
}
