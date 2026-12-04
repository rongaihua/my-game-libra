//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 对照上一版快照生成资源包补丁，并在替换快照前先校验
//---

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 补丁构建。快照放在 Library 里，打补丁失败不替换快照。
    /// </summary>
    public static class ResPackPatchBuild
    {
        /// <summary>
        /// 上一版包文件。不放在本次输出目录里，避免打包前被清掉。
        /// </summary>
        private const string SnapshotDir = "Library/MyGameResPackSnapshot";

        /// <summary>
        /// 这次的补丁工作目录。
        /// </summary>
        private const string WorkDir = "Library/MyGameResPackPatch";

        /// <summary>
        /// 和上一版做差分。没有上一版或没有差异时跳过，不算失败。
        /// </summary>
        /// <param name="outputDir">这一版打好的包目录。</param>
        /// <param name="zipPath">补丁 zip。跳过时为空。</param>
        /// <param name="fromVersion">上一版版本号。跳过时为空。</param>
        /// <returns>做出补丁或确认可以跳过时为 true。</returns>
        public static bool TryBuild(string outputDir, out string zipPath, out string fromVersion)
        {
            zipPath = null;
            fromVersion = null;
            if (!Directory.Exists(SnapshotDir))
            {
                Debug.LogWarning("[ResPack] 没有上一版快照，跳过补丁。");
                return true;
            }

            var versionPath = SnapshotDir + "/version.txt";
            if (!File.Exists(versionPath))
            {
                Debug.LogWarning("[ResPack] 上一版没有版本号，跳过补丁。");
                return true;
            }

            fromVersion = File.ReadAllText(versionPath).Trim();
            if (fromVersion.Length == 0)
            {
                Debug.LogWarning("[ResPack] 上一版版本号是空的，跳过补丁。");
                fromVersion = null;
                return true;
            }

            var oldFiles = Abs(SnapshotDir);
            var newFiles = Abs(outputDir);
            if (oldFiles.Count == 0 || newFiles.Count == 0)
            {
                Debug.LogError("[ResPack] 补丁两边都要有包文件。");
                fromVersion = null;
                return false;
            }

            if (SameSet(oldFiles, newFiles))
            {
                Debug.Log("[ResPack] 和上一版没有差异，不生成补丁。");
                fromVersion = null;
                return true;
            }

            var filesDir = WorkDir + "/files";
            var unzipDir = WorkDir + "/unzip";
            var appliedDir = WorkDir + "/applied";
            zipPath = WorkDir + "/patch.zip";
            try
            {
                if (Directory.Exists(WorkDir))
                {
                    Directory.Delete(WorkDir, true);
                }

                Directory.CreateDirectory(filesDir);
                var entries = new List<ResPackPatchEntry>();
                foreach (var pair in oldFiles)
                {
                    if (!newFiles.TryGetValue(pair.Key, out var newPath))
                    {
                        entries.Add(new ResPackPatchEntry { Operation = ResPackPatch.Remove, FileName = pair.Key });
                        continue;
                    }

                    if (ResPackHash.SameFile(pair.Value, newPath))
                    {
                        continue;
                    }

                    var deltaName = pair.Key + ".diff";
                    if (!ResPackPatch.CreateDelta(pair.Value, newPath, filesDir + "/" + deltaName))
                    {
                        fromVersion = null;
                        zipPath = null;
                        return false;
                    }

                    entries.Add(new ResPackPatchEntry
                    {
                        Operation = ResPackPatch.ApplyDelta,
                        FileName = pair.Key,
                        DeltaFileName = deltaName
                    });
                }

                foreach (var pair in newFiles)
                {
                    if (oldFiles.ContainsKey(pair.Key))
                    {
                        continue;
                    }

                    File.Copy(pair.Value, filesDir + "/" + pair.Key);
                    entries.Add(new ResPackPatchEntry { Operation = ResPackPatch.Add, FileName = pair.Key });
                }

                if (!ResPackPatch.WriteConfig(filesDir, entries) || !ResPackPatch.Zip(filesDir, zipPath))
                {
                    fromVersion = null;
                    zipPath = null;
                    return false;
                }

                if (!CopyAbs(SnapshotDir, appliedDir) || !ResPackPatch.Unzip(zipPath, unzipDir) || !ResPackPatch.ApplyDirectory(unzipDir, appliedDir))
                {
                    Debug.LogError("[ResPack] 补丁打到上一版上失败。");
                    fromVersion = null;
                    zipPath = null;
                    return false;
                }

                if (!SameSet(Abs(appliedDir), newFiles))
                {
                    Debug.LogError("[ResPack] 补丁校验后和这一版不一致。");
                    fromVersion = null;
                    zipPath = null;
                    return false;
                }

                Debug.Log("[ResPack] 补丁已校验：" + zipPath);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ResPack] 生成补丁失败：" + exception.Message);
                fromVersion = null;
                zipPath = null;
                return false;
            }
        }

        /// <summary>
        /// 用这一版替换快照。先写到旁边的目录，成功后再换名。
        /// </summary>
        /// <param name="outputDir">这一版的包目录。</param>
        /// <param name="version">这一版的版本号。</param>
        /// <returns>替换完成时为 true。</returns>
        public static bool SaveSnapshot(string outputDir, string version)
        {
            var next = SnapshotDir + "_next";
            try
            {
                if (Directory.Exists(next))
                {
                    Directory.Delete(next, true);
                }

                if (!CopyAbs(outputDir, next))
                {
                    return false;
                }

                File.WriteAllText(next + "/version.txt", version ?? string.Empty);
                if (Directory.Exists(SnapshotDir))
                {
                    Directory.Delete(SnapshotDir, true);
                }

                Directory.Move(next, SnapshotDir);
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogError("[ResPack] 保存快照失败：" + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// 目录里的包文件，键是文件名。
        /// </summary>
        /// <param name="dir">目录。</param>
        /// <returns>文件名到完整路径。</returns>
        private static Dictionary<string, string> Abs(string dir)
        {
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            if (!Directory.Exists(dir))
            {
                return map;
            }

            var files = Directory.GetFiles(dir, "*.ab");
            for (var i = 0; i < files.Length; i++)
            {
                map[Path.GetFileName(files[i])] = files[i];
            }

            return map;
        }

        /// <summary>
        /// 两个目录的包文件名和内容是否一致。
        /// </summary>
        /// <param name="left">左边。</param>
        /// <param name="right">右边。</param>
        /// <returns>一致时为 true。</returns>
        private static bool SameSet(Dictionary<string, string> left, Dictionary<string, string> right)
        {
            if (left.Count != right.Count)
            {
                return false;
            }

            foreach (var pair in left)
            {
                if (!right.TryGetValue(pair.Key, out var path) || !ResPackHash.SameFile(pair.Value, path))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 只拷贝包文件，不拷版本号。
        /// </summary>
        /// <param name="from">源目录。</param>
        /// <param name="to">目标目录。</param>
        /// <returns>拷完时为 true。</returns>
        private static bool CopyAbs(string from, string to)
        {
            if (!Directory.Exists(from))
            {
                Debug.LogError("[ResPack] 快照目录不存在：" + from);
                return false;
            }

            Directory.CreateDirectory(to);
            var files = Directory.GetFiles(from, "*.ab");
            if (files.Length == 0)
            {
                Debug.LogError("[ResPack] 目录里没有包文件：" + from);
                return false;
            }

            for (var i = 0; i < files.Length; i++)
            {
                File.Copy(files[i], Path.Combine(to, Path.GetFileName(files[i])), true);
            }

            return true;
        }
    }
}
#endif
