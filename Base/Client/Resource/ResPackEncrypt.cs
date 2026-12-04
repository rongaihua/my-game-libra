//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 按包文件名计算偏移，并在打包时把偏移写到文件头
//---

using System;
using System.IO;

namespace MyGame
{
    /// <summary>
    /// 文件偏移加密。密钥、长度范围和哈希与 ChatRoom 的资源包一致，打包和真机读同一份计算。
    /// </summary>
    public static class ResPackEncrypt
    {
        /// <summary>
        /// 偏移密钥。
        /// </summary>
        private const string Key = "libra";

        /// <summary>
        /// 最短偏移。
        /// </summary>
        private const int MinOffset = 4;

        /// <summary>
        /// 最长偏移。
        /// </summary>
        private const int MaxOffset = 64;

        /// <summary>
        /// 密钥哈希，进程内只算一次。
        /// </summary>
        private static readonly int KeyHash = Dek(Key);

        /// <summary>
        /// 这个包文件要跳过的字节数。文件名为空时是 0。
        /// </summary>
        /// <param name="fileName">包文件名，不含目录。</param>
        /// <returns>偏移字节数。</returns>
        public static int Offset(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return 0;
            }

            var hash = ((Dek(fileName) ^ KeyHash) & int.MaxValue) % MaxOffset;
            return Math.Max(hash, MinOffset);
        }

        /// <summary>
        /// 把偏移字节补到文件头。补的是原文件开头的同样长度，后面仍是完整原文件。
        /// </summary>
        /// <param name="path">已经打好的包文件。</param>
        /// <returns>写完并替换原文件时为 true。</returns>
        public static bool Prefix(string path)
        {
            var offset = Offset(Path.GetFileName(path));
            if (offset <= 0 || string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return false;
            }

            var temp = path + ".tmp";
            try
            {
                var head = new byte[offset];
                using (var source = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                {
                    source.Read(head, 0, head.Length);
                    using (var target = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 1))
                    {
                        target.Write(head, 0, head.Length);
                        source.Position = 0;
                        source.CopyTo(target);
                    }
                }

                File.Delete(path);
                File.Move(temp, path);
                return true;
            }
            catch (Exception exception)
            {
                if (File.Exists(temp))
                {
                    File.Delete(temp);
                }

                UnityEngine.Debug.LogError("[ResPack] 加密失败 " + path + "：" + exception.Message);
                return false;
            }
        }

        /// <summary>
        /// DEK 哈希。结果已去掉符号位，和 ChatRoom 的 HashHelper.GetHashCode 一致。
        /// </summary>
        /// <param name="text">原文。</param>
        /// <returns>非负哈希。</returns>
        private static int Dek(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return 0;
            }

            var hash = text.Length;
            for (var i = 0; i < text.Length; i++)
            {
                hash = (hash << 5) ^ (hash >> 27) ^ text[i];
            }

            return hash & int.MaxValue;
        }
    }
}
