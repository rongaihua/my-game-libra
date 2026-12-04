//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 真机按版本号决定打补丁还是整包下载
//---

using System.IO;

namespace MyGame
{
    /// <summary>
    /// 远端缓存的更新。补丁只在本地版本等于上一版时应用，对不上就留给后面的整包下载。
    /// 缓存文件留在持久目录，关游戏不删，下一局继续用。
    /// </summary>
    public static class ResPackUpdate
    {
        /// <summary>
        /// 资源管理器创建打包后端时调用一次。包体内不走这里。
        /// </summary>
        /// <param name="manifest">清单。</param>
        public static void Prepare(ResPackManifest manifest)
        {
            if (manifest == null || manifest.Location != EResPackLocation.Remote)
            {
                return;
            }

            if (Installed(manifest))
            {
                NoteIfComplete(manifest);
                return;
            }

            if (string.IsNullOrEmpty(manifest.PatchUrl) || string.IsNullOrEmpty(manifest.PatchFrom))
            {
                return;
            }

            if (ReadVersion() != manifest.PatchFrom)
            {
                return;
            }

            var zip = ResPackPaths.CacheDir + "/patch.zip";
            var work = ResPackPaths.CacheDir + "/patch_work";
            try
            {
                Directory.CreateDirectory(ResPackPaths.CacheDir);
                if (File.Exists(zip))
                {
                    File.Delete(zip);
                }

                if (!ResPackRemote.Download(manifest.PatchUrl, zip, null))
                {
                    return;
                }

                if (Directory.Exists(work))
                {
                    Directory.Delete(work, true);
                }

                if (!ResPackPatch.Unzip(zip, work))
                {
                    return;
                }

                if (!ResPackPatch.ApplyDirectory(work, ResPackPaths.CacheDir) || !FilesMatch(manifest))
                {
                    Logger.Error("[ResPack] 补丁打完和清单不一致，改为整包下载。");
                    DropCache(manifest);
                    return;
                }

                WriteVersion(manifest.Version);
                Logger.Info("[ResPack] 已应用补丁，版本 " + manifest.Version);
            }
            finally
            {
                if (File.Exists(zip))
                {
                    File.Delete(zip);
                }

                if (Directory.Exists(work))
                {
                    Directory.Delete(work, true);
                }
            }
        }

        /// <summary>
        /// 缓存里的包都和清单一致时，写下当前版本号。
        /// </summary>
        /// <param name="manifest">清单。</param>
        public static void NoteIfComplete(ResPackManifest manifest)
        {
            if (manifest == null || manifest.Location != EResPackLocation.Remote || string.IsNullOrEmpty(manifest.Version))
            {
                return;
            }

            if (ReadVersion() == manifest.Version)
            {
                return;
            }

            if (!FilesMatch(manifest))
            {
                return;
            }

            WriteVersion(manifest.Version);
        }

        /// <summary>
        /// 版本号已经是这一版，或者每个包的 MD5 都对得上。
        /// </summary>
        /// <param name="manifest">清单。</param>
        /// <returns>可以当这一版用时为 true。</returns>
        private static bool Installed(ResPackManifest manifest)
        {
            if (!string.IsNullOrEmpty(manifest.Version) && ReadVersion() == manifest.Version)
            {
                return true;
            }

            return FilesMatch(manifest);
        }

        /// <summary>
        /// 清单里的每个包都在缓存里，并且 MD5 一致。没有 MD5 的只要求文件在。
        /// </summary>
        /// <param name="manifest">清单。</param>
        /// <returns>全部对齐时为 true。</returns>
        private static bool FilesMatch(ResPackManifest manifest)
        {
            if (manifest.BundleCount == 0)
            {
                return false;
            }

            for (var i = 0; i < manifest.BundleCount; i++)
            {
                var fileName = manifest.BundleFileAt(i);
                var path = ResPackPaths.CacheFile(fileName);
                if (!File.Exists(path))
                {
                    return false;
                }

                manifest.TryGetBundleFile(fileName, out var md5, out _);
                if (string.IsNullOrEmpty(md5))
                {
                    continue;
                }

                var actual = ResPackHash.FileMd5(path);
                if (!string.Equals(actual, md5, System.StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 补丁没对上时清掉缓存里的包和版本号，后面按清单整包重下。
        /// </summary>
        /// <param name="manifest">清单。</param>
        private static void DropCache(ResPackManifest manifest)
        {
            for (var i = 0; i < manifest.BundleCount; i++)
            {
                var path = ResPackPaths.CacheFile(manifest.BundleFileAt(i));
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }

            if (File.Exists(ResPackPaths.VersionFile))
            {
                File.Delete(ResPackPaths.VersionFile);
            }
        }

        /// <summary>
        /// 读本地版本号。没有文件时为空字符串。
        /// </summary>
        /// <returns>版本号。</returns>
        private static string ReadVersion()
        {
            if (!File.Exists(ResPackPaths.VersionFile))
            {
                return string.Empty;
            }

            return File.ReadAllText(ResPackPaths.VersionFile).Trim();
        }

        /// <summary>
        /// 写下当前版本号。
        /// </summary>
        /// <param name="version">版本号。</param>
        private static void WriteVersion(string version)
        {
            if (string.IsNullOrEmpty(version))
            {
                return;
            }

            Directory.CreateDirectory(ResPackPaths.CacheDir);
            File.WriteAllText(ResPackPaths.VersionFile, version);
        }
    }
}
