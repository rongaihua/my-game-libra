//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包二进制补丁：生成差分、打包、在目标目录应用
//---

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Octodiff.Core;
using Octodiff.Diagnostics;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 补丁。差分用 Octodiff，清单是 patch.txt，应用时先写临时文件再替换。
    /// </summary>
    public static class ResPackPatch
    {
        /// <summary>
        /// 删除目标文件。
        /// </summary>
        public const int Remove = 0;

        /// <summary>
        /// 补丁里带了完整新文件。
        /// </summary>
        public const int Add = 1;

        /// <summary>
        /// 用差分把旧文件改成新文件。
        /// </summary>
        public const int ApplyDelta = 2;

        /// <summary>
        /// 补丁目录里的清单文件名。
        /// </summary>
        public const string ConfigName = "patch.txt";

        /// <summary>
        /// 按旧文件和新文件写出差分。
        /// </summary>
        /// <param name="oldPath">上一版文件。</param>
        /// <param name="newPath">这一版文件。</param>
        /// <param name="deltaPath">差分输出。</param>
        /// <returns>写完时为 true。</returns>
        public static bool CreateDelta(string oldPath, string newPath, string deltaPath)
        {
            if (string.IsNullOrEmpty(oldPath) || string.IsNullOrEmpty(newPath) || string.IsNullOrEmpty(deltaPath))
            {
                return Fail("差分路径为空。");
            }

            if (!File.Exists(oldPath) || !File.Exists(newPath))
            {
                return Fail("差分的源文件不存在。");
            }

            if (File.Exists(deltaPath))
            {
                File.Delete(deltaPath);
            }

            try
            {
                using (var oldFile = new FileStream(oldPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var newFile = new FileStream(newPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var deltaFile = new FileStream(deltaPath, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                using (var signature = new MemoryStream())
                {
                    new SignatureBuilder().Build(oldFile, new SignatureWriter(signature));
                    signature.Position = 0;
                    new DeltaBuilder().BuildDelta(
                        newFile,
                        new SignatureReader(signature, NullProgressReporter.Instance),
                        new AggregateCopyOperationsDecorator(new BinaryDeltaWriter(deltaFile)));
                }

                return true;
            }
            catch (Exception exception)
            {
                return Fail("差分失败 " + oldPath + "：" + exception.Message);
            }
        }

        /// <summary>
        /// 把补丁目录应用到目标目录。补丁目录里要有 patch.txt。
        /// </summary>
        /// <param name="patchDir">解开的补丁目录。</param>
        /// <param name="destDir">要被改写的目录。</param>
        /// <returns>全部操作成功时为 true。</returns>
        public static bool ApplyDirectory(string patchDir, string destDir)
        {
            if (string.IsNullOrEmpty(patchDir) || string.IsNullOrEmpty(destDir))
            {
                return Fail("补丁目录为空。");
            }

            var configPath = patchDir + "/" + ConfigName;
            if (!File.Exists(configPath))
            {
                return Fail("找不到补丁清单 " + configPath);
            }

            ResPackPatchConfig config;
            try
            {
                config = JsonUtility.FromJson<ResPackPatchConfig>(File.ReadAllText(configPath));
            }
            catch (Exception exception)
            {
                return Fail("补丁清单读失败：" + exception.Message);
            }

            if (config == null || config.Files == null || config.Files.Length == 0)
            {
                return Fail("补丁清单是空的。");
            }

            Directory.CreateDirectory(destDir);
            for (var i = 0; i < config.Files.Length; i++)
            {
                if (!Execute(config.Files[i], patchDir, destDir))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 把目录里的文件打成 zip。只收这一层的文件。
        /// </summary>
        /// <param name="dir">源目录。</param>
        /// <param name="zipPath">zip 路径。</param>
        /// <returns>写完时为 true。</returns>
        public static bool Zip(string dir, string zipPath)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir) || string.IsNullOrEmpty(zipPath))
            {
                return Fail("补丁压缩的目录无效。");
            }

            try
            {
                if (File.Exists(zipPath))
                {
                    File.Delete(zipPath);
                }

                var files = Directory.GetFiles(dir);
                using (var stream = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    for (var i = 0; i < files.Length; i++)
                    {
                        var entry = zip.CreateEntry(Path.GetFileName(files[i]), System.IO.Compression.CompressionLevel.Optimal);
                        using (var input = new FileStream(files[i], FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                        using (var output = entry.Open())
                        {
                            input.CopyTo(output);
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                return Fail("补丁压缩失败：" + exception.Message);
            }
        }

        /// <summary>
        /// 解开 zip。条目只允许文件名，拒绝带目录上跳的路径。
        /// </summary>
        /// <param name="zipPath">zip 路径。</param>
        /// <param name="dir">输出目录。</param>
        /// <returns>解开时为 true。</returns>
        public static bool Unzip(string zipPath, string dir)
        {
            if (string.IsNullOrEmpty(zipPath) || !File.Exists(zipPath) || string.IsNullOrEmpty(dir))
            {
                return Fail("补丁包无效。");
            }

            try
            {
                Directory.CreateDirectory(dir);
                using (var stream = new FileStream(zipPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    foreach (var entry in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            continue;
                        }

                        var fullName = entry.FullName.Replace('\\', '/');
                        if (fullName.IndexOf("..", StringComparison.Ordinal) >= 0 || !SafeName(entry.Name))
                        {
                            return Fail("补丁包里有非法路径：" + entry.FullName);
                        }

                        var dest = dir + "/" + entry.Name;
                        using (var input = entry.Open())
                        using (var output = new FileStream(dest, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                        {
                            input.CopyTo(output);
                        }
                    }
                }

                return true;
            }
            catch (Exception exception)
            {
                return Fail("解开补丁失败：" + exception.Message);
            }
        }

        /// <summary>
        /// 写出补丁清单。条目按操作排序，删除在前，差分在后。
        /// </summary>
        /// <param name="dir">补丁目录。</param>
        /// <param name="entries">文件操作。</param>
        /// <returns>写完时为 true。</returns>
        public static bool WriteConfig(string dir, List<ResPackPatchEntry> entries)
        {
            if (string.IsNullOrEmpty(dir) || entries == null || entries.Count == 0)
            {
                return Fail("没有可写的补丁清单。");
            }

            entries.Sort(Compare);
            var config = new ResPackPatchConfig();
            config.Files = entries.ToArray();
            try
            {
                Directory.CreateDirectory(dir);
                File.WriteAllText(dir + "/" + ConfigName, JsonUtility.ToJson(config, true));
                return true;
            }
            catch (Exception exception)
            {
                return Fail("写补丁清单失败：" + exception.Message);
            }
        }

        /// <summary>
        /// 执行一条补丁。文件名只允许这一层，避免写出目录外面。
        /// </summary>
        /// <param name="entry">一条操作。</param>
        /// <param name="patchDir">补丁目录。</param>
        /// <param name="destDir">目标目录。</param>
        /// <returns>成功时为 true。</returns>
        private static bool Execute(ResPackPatchEntry entry, string patchDir, string destDir)
        {
            if (entry == null || !SafeName(entry.FileName))
            {
                return Fail("补丁文件名无效。");
            }

            var dest = destDir + "/" + entry.FileName;
            switch (entry.Operation)
            {
                case Remove:
                    if (File.Exists(dest))
                    {
                        File.Delete(dest);
                    }

                    return true;
                case Add:
                    return CopyReplace(patchDir + "/" + entry.FileName, dest);
                case ApplyDelta:
                    if (!SafeName(entry.DeltaFileName) || !File.Exists(dest))
                    {
                        return Fail("差分目标不存在：" + dest);
                    }

                    var temp = dest + ".tmp";
                    if (File.Exists(temp))
                    {
                        File.Delete(temp);
                    }

                    if (!ApplyFileDelta(dest, patchDir + "/" + entry.DeltaFileName, temp))
                    {
                        if (File.Exists(temp))
                        {
                            File.Delete(temp);
                        }

                        return false;
                    }

                    File.Delete(dest);
                    File.Move(temp, dest);
                    return true;
                default:
                    return Fail("未知补丁操作 " + entry.Operation);
            }
        }

        /// <summary>
        /// 把差分应用到新文件。新文件流要能回读，Octodiff 会再校验哈希。
        /// </summary>
        /// <param name="oldPath">旧文件。</param>
        /// <param name="deltaPath">差分。</param>
        /// <param name="newPath">新文件。</param>
        /// <returns>应用成功时为 true。</returns>
        private static bool ApplyFileDelta(string oldPath, string deltaPath, string newPath)
        {
            if (!File.Exists(oldPath) || !File.Exists(deltaPath))
            {
                return Fail("差分文件不存在：" + deltaPath);
            }

            try
            {
                using (var oldFile = new FileStream(oldPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var deltaFile = new FileStream(deltaPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var newFile = new FileStream(newPath, FileMode.Create, FileAccess.ReadWrite, FileShare.Read, 1))
                {
                    new DeltaApplier().Apply(oldFile, new BinaryDeltaReader(deltaFile, NullProgressReporter.Instance), newFile);
                }

                return true;
            }
            catch (Exception exception)
            {
                return Fail("应用差分失败 " + oldPath + "：" + exception.Message);
            }
        }

        /// <summary>
        /// 流式拷到临时文件再替换，避免拷到一半盖掉目标。
        /// </summary>
        /// <param name="sourcePath">源文件。</param>
        /// <param name="destPath">目标文件。</param>
        /// <returns>替换完成时为 true。</returns>
        private static bool CopyReplace(string sourcePath, string destPath)
        {
            if (!File.Exists(sourcePath))
            {
                return Fail("补丁里缺少文件 " + sourcePath);
            }

            var temp = destPath + ".tmp";
            try
            {
                var directory = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrEmpty(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }

                using (var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var target = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                {
                    source.CopyTo(target);
                }

                if (File.Exists(destPath))
                {
                    File.Delete(destPath);
                }

                File.Move(temp, destPath);
                return true;
            }
            catch (Exception exception)
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }

                return Fail("拷贝补丁文件失败 " + sourcePath + "：" + exception.Message);
            }
        }

        /// <summary>
        /// 文件名不能带目录。
        /// </summary>
        /// <param name="name">文件名。</param>
        /// <returns>只是这一层的文件名时为 true。</returns>
        private static bool SafeName(string name)
        {
            if (string.IsNullOrEmpty(name) || name == "." || name == "..")
            {
                return false;
            }

            return name.IndexOf('/') < 0 && name.IndexOf('\\') < 0 && name.IndexOf("..", StringComparison.Ordinal) < 0;
        }

        /// <summary>
        /// 删除优先，其次新增，最后差分。
        /// </summary>
        /// <param name="left">左。</param>
        /// <param name="right">右。</param>
        /// <returns>比较结果。</returns>
        private static int Compare(ResPackPatchEntry left, ResPackPatchEntry right)
        {
            var operation = left.Operation.CompareTo(right.Operation);
            if (operation != 0)
            {
                return operation;
            }

            return string.CompareOrdinal(left.FileName, right.FileName);
        }

        /// <summary>
        /// 记下失败原因。编辑器里同时打到 Console，真机走日志。
        /// </summary>
        /// <param name="message">原因。</param>
        /// <returns>恒为 false。</returns>
        private static bool Fail(string message)
        {
            Logger.Error("[ResPack] " + message);
#if UNITY_EDITOR
            Debug.LogError("[ResPack] " + message);
#endif
            return false;
        }
    }

    /// <summary>
    /// 补丁清单。JsonUtility 读写这一份。
    /// </summary>
    [Serializable]
    public sealed class ResPackPatchConfig
    {
        /// <summary>
        /// 文件操作。
        /// </summary>
        public ResPackPatchEntry[] Files;
    }

    /// <summary>
    /// 补丁里的一个文件。
    /// </summary>
    [Serializable]
    public sealed class ResPackPatchEntry
    {
        /// <summary>
        /// 操作，见 <see cref="ResPackPatch"/> 上的常量。
        /// </summary>
        public int Operation;

        /// <summary>
        /// 目标文件名。
        /// </summary>
        public string FileName;

        /// <summary>
        /// 差分文件名。新增和删除时为空。
        /// </summary>
        public string DeltaFileName;
    }
}
