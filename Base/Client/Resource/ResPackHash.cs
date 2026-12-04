//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包文件的 MD5 和按块比较
//---

using System;
using System.Buffers;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace MyGame
{
    /// <summary>
    /// 资源包校验。打包算一次，真机打开缓存时再对一下，不在每帧里做。
    /// </summary>
    public static class ResPackHash
    {
        /// <summary>
        /// 十六进制字符。
        /// </summary>
        private static readonly char[] Hex = "0123456789abcdef".ToCharArray();

        /// <summary>
        /// 计算文件 MD5，小写十六进制。读失败时为空。
        /// </summary>
        /// <param name="path">本地文件。</param>
        /// <returns>MD5。失败时为空。</returns>
        public static string FileMd5(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return null;
            }

            try
            {
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var md5 = MD5.Create())
                {
                    return ToHex(md5.ComputeHash(stream));
                }
            }
            catch (Exception exception)
            {
                Logger.Error("[ResPack] 计算 MD5 失败 " + path + "：" + exception.Message);
                return null;
            }
        }

        /// <summary>
        /// 两个文件长度和内容是否一致。按块比较，不把整文件读进内存。
        /// </summary>
        /// <param name="left">第一个文件。</param>
        /// <param name="right">第二个文件。</param>
        /// <returns>一致时为 true。</returns>
        public static bool SameFile(string left, string right)
        {
            if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right) || !File.Exists(left) || !File.Exists(right))
            {
                return false;
            }

            var leftInfo = new FileInfo(left);
            var rightInfo = new FileInfo(right);
            if (leftInfo.Length != rightInfo.Length)
            {
                return false;
            }

            var pool = ArrayPool<byte>.Shared;
            var leftBuffer = pool.Rent(81920);
            var rightBuffer = pool.Rent(81920);
            try
            {
                using (var leftStream = new FileStream(left, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                using (var rightStream = new FileStream(right, FileMode.Open, FileAccess.Read, FileShare.Read, 1))
                {
                    int read;
                    while ((read = leftStream.Read(leftBuffer, 0, leftBuffer.Length)) > 0)
                    {
                        var filled = 0;
                        while (filled < read)
                        {
                            var next = rightStream.Read(rightBuffer, filled, read - filled);
                            if (next <= 0)
                            {
                                return false;
                            }

                            filled += next;
                        }

                        for (var i = 0; i < read; i++)
                        {
                            if (leftBuffer[i] != rightBuffer[i])
                            {
                                return false;
                            }
                        }
                    }

                    return rightStream.Read(rightBuffer, 0, 1) == 0;
                }
            }
            finally
            {
                pool.Return(leftBuffer);
                pool.Return(rightBuffer);
            }
        }

        /// <summary>
        /// 用包文件名和 MD5 算出这一版的版本号。顺序固定，同一批文件每次结果相同。
        /// </summary>
        /// <param name="bundles">这一版的包。</param>
        /// <returns>版本号。没有包时为空字符串。</returns>
        public static string VersionOf(IList<ResPackBundle> bundles)
        {
            if (bundles == null || bundles.Count == 0)
            {
                return string.Empty;
            }

            var names = new string[bundles.Count];
            for (var i = 0; i < bundles.Count; i++)
            {
                names[i] = bundles[i] != null ? bundles[i].FileName : string.Empty;
            }

            Array.Sort(names, StringComparer.Ordinal);
            var builder = new StringBuilder();
            for (var i = 0; i < names.Length; i++)
            {
                var md5 = string.Empty;
                for (var bundleIndex = 0; bundleIndex < bundles.Count; bundleIndex++)
                {
                    var bundle = bundles[bundleIndex];
                    if (bundle != null && bundle.FileName == names[i])
                    {
                        md5 = bundle.Md5 ?? string.Empty;
                        break;
                    }
                }

                builder.Append(names[i]).Append('\n').Append(md5).Append('\n');
            }

            using (var md5 = MD5.Create())
            {
                return ToHex(md5.ComputeHash(Encoding.UTF8.GetBytes(builder.ToString())));
            }
        }

        /// <summary>
        /// 摘要转小写十六进制。
        /// </summary>
        /// <param name="hash">摘要字节。</param>
        /// <returns>十六进制文本。</returns>
        private static string ToHex(byte[] hash)
        {
            var chars = new char[hash.Length * 2];
            for (var i = 0; i < hash.Length; i++)
            {
                chars[i * 2] = Hex[hash[i] >> 4];
                chars[i * 2 + 1] = Hex[hash[i] & 15];
            }

            return new string(chars);
        }
    }
}
