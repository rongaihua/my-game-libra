//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包清单：资源路径对应哪个包，以及包在包内还是远端
//---

using System.Collections.Generic;
using System.Text;

namespace MyGame
{
    /// <summary>
    /// 一次打包写出的清单。运行时只解析一次，按资源路径查包文件名。
    /// </summary>
    public sealed class ResPackManifest
    {
        /// <summary>
        /// 这一包资源放哪。
        /// </summary>
        public EResPackLocation Location { get; }

        /// <summary>
        /// 加密方式。旧清单没有这一行时当作不加密。
        /// </summary>
        public EResEncryptMethod Encrypt { get; }

        /// <summary>
        /// 远端根地址。单个包自己有地址时以那个为准。
        /// </summary>
        public string RemoteUrl { get; }

        /// <summary>
        /// 这一版的版本号。
        /// </summary>
        public string Version { get; }

        /// <summary>
        /// 补丁所基于的上一版版本号。没有补丁时为空。
        /// </summary>
        public string PatchFrom { get; }

        /// <summary>
        /// 补丁 zip 的地址。没有补丁时为空。
        /// </summary>
        public string PatchUrl { get; }

        /// <summary>
        /// 资源路径到包文件名。
        /// </summary>
        private readonly Dictionary<string, string> mAssets;

        /// <summary>
        /// 包文件名到校验和地址。
        /// </summary>
        private readonly Dictionary<string, ResPackFile> mFiles;

        /// <summary>
        /// 包文件名，顺序和清单一致。
        /// </summary>
        private readonly List<string> mFileNames;

        /// <summary>
        /// 构造。
        /// </summary>
        /// <param name="location">落点。</param>
        /// <param name="encrypt">加密方式。</param>
        /// <param name="remoteUrl">远端根地址。</param>
        /// <param name="version">版本号。</param>
        /// <param name="patchFrom">补丁的上一版。</param>
        /// <param name="patchUrl">补丁地址。</param>
        /// <param name="assets">资源路径到包文件名。</param>
        /// <param name="files">包文件信息。</param>
        /// <param name="fileNames">包文件名顺序。</param>
        private ResPackManifest(
            EResPackLocation location,
            EResEncryptMethod encrypt,
            string remoteUrl,
            string version,
            string patchFrom,
            string patchUrl,
            Dictionary<string, string> assets,
            Dictionary<string, ResPackFile> files,
            List<string> fileNames)
        {
            Location = location;
            Encrypt = encrypt;
            RemoteUrl = remoteUrl ?? string.Empty;
            Version = version ?? string.Empty;
            PatchFrom = patchFrom ?? string.Empty;
            PatchUrl = patchUrl ?? string.Empty;
            mAssets = assets;
            mFiles = files;
            mFileNames = fileNames;
        }

        /// <summary>
        /// 清单里的资源数量。
        /// </summary>
        public int AssetCount => mAssets.Count;

        /// <summary>
        /// 包文件数量。
        /// </summary>
        public int BundleCount => mFileNames.Count;

        /// <summary>
        /// 按下标取包文件名。
        /// </summary>
        /// <param name="index">下标。</param>
        /// <returns>包文件名。越界时为空。</returns>
        public string BundleFileAt(int index)
        {
            if (index < 0 || index >= mFileNames.Count)
            {
                return null;
            }

            return mFileNames[index];
        }

        /// <summary>
        /// 查资源在哪个包文件里。
        /// </summary>
        /// <param name="assetPath">工程路径。</param>
        /// <param name="bundleFile">包文件名。</param>
        /// <returns>清单里有这项时为 true。</returns>
        public bool TryGetBundle(string assetPath, out string bundleFile)
        {
            if (string.IsNullOrEmpty(assetPath))
            {
                bundleFile = null;
                return false;
            }

            return mAssets.TryGetValue(assetPath, out bundleFile);
        }

        /// <summary>
        /// 查包文件的 MD5 和单独地址。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <param name="md5">MD5。没有时为空。</param>
        /// <param name="url">单独地址。没有时为空。</param>
        /// <returns>清单里有这个包时为 true。</returns>
        public bool TryGetBundleFile(string fileName, out string md5, out string url)
        {
            md5 = null;
            url = null;
            if (string.IsNullOrEmpty(fileName) || !mFiles.TryGetValue(fileName, out var file))
            {
                return false;
            }

            md5 = file.Md5;
            url = file.Url;
            return true;
        }

        /// <summary>
        /// 拼远端文件地址。包自己有地址时用那个，否则接在根地址后面。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <returns>完整地址。两边都空时为空字符串。</returns>
        public string RemoteFileUrl(string fileName)
        {
            if (TryGetBundleFile(fileName, out _, out var url) && !string.IsNullOrWhiteSpace(url))
            {
                return url;
            }

            if (string.IsNullOrWhiteSpace(RemoteUrl) || string.IsNullOrEmpty(fileName))
            {
                return string.Empty;
            }

            var root = RemoteUrl.Trim();
            if (root.EndsWith("/"))
            {
                return root + fileName;
            }

            return root + "/" + fileName;
        }

        /// <summary>
        /// 写成清单正文。打包脚本和运行时共用这一份格式。
        /// </summary>
        /// <param name="location">落点。</param>
        /// <param name="encrypt">加密方式。</param>
        /// <param name="remoteUrl">远端根地址。</param>
        /// <param name="version">版本号。</param>
        /// <param name="patchFrom">补丁的上一版。</param>
        /// <param name="patchUrl">补丁地址。</param>
        /// <param name="bundles">按包分组的资源。</param>
        /// <returns>清单正文。</returns>
        public static string Build(
            EResPackLocation location,
            EResEncryptMethod encrypt,
            string remoteUrl,
            string version,
            string patchFrom,
            string patchUrl,
            IList<ResPackBundle> bundles)
        {
            var builder = new StringBuilder(1024);
            builder.Append("location=").Append((int)location).Append('\n');
            builder.Append("encrypt=").Append((int)encrypt).Append('\n');
            builder.Append("remoteUrl=").Append(remoteUrl ?? string.Empty).Append('\n');
            builder.Append("version=").Append(version ?? string.Empty).Append('\n');
            builder.Append("patchFrom=").Append(patchFrom ?? string.Empty).Append('\n');
            builder.Append("patchUrl=").Append(patchUrl ?? string.Empty).Append('\n');
            if (bundles != null)
            {
                for (var i = 0; i < bundles.Count; i++)
                {
                    var bundle = bundles[i];
                    if (bundle == null || string.IsNullOrEmpty(bundle.FileName) || bundle.Assets.Count == 0)
                    {
                        continue;
                    }

                    builder.Append("bundle=").Append(bundle.FileName).Append('\n');
                    if (!string.IsNullOrEmpty(bundle.Md5))
                    {
                        builder.Append("md5=").Append(bundle.Md5).Append('\n');
                    }

                    if (!string.IsNullOrEmpty(bundle.Url))
                    {
                        builder.Append("url=").Append(bundle.Url).Append('\n');
                    }

                    for (var assetIndex = 0; assetIndex < bundle.Assets.Count; assetIndex++)
                    {
                        builder.Append(bundle.Assets[assetIndex]).Append('\n');
                    }
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// 解析清单。格式不对时返回空。
        /// </summary>
        /// <param name="text">清单正文。</param>
        /// <returns>清单。解析失败时为空。</returns>
        public static ResPackManifest Parse(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return null;
            }

            var location = EResPackLocation.InPackage;
            var encrypt = EResEncryptMethod.None;
            var remoteUrl = string.Empty;
            var version = string.Empty;
            var patchFrom = string.Empty;
            var patchUrl = string.Empty;
            var sawLocation = false;
            ResPackFile current = null;
            var assets = new Dictionary<string, string>();
            var files = new Dictionary<string, ResPackFile>();
            var fileNames = new List<string>();
            var lines = text.Split('\n');
            for (var i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0)
                {
                    continue;
                }

                if (line.StartsWith("location="))
                {
                    if (!int.TryParse(line.Substring("location=".Length), out var value) || value < 0 || value > 1)
                    {
                        return null;
                    }

                    location = (EResPackLocation)value;
                    sawLocation = true;
                    continue;
                }

                if (line.StartsWith("encrypt="))
                {
                    if (!int.TryParse(line.Substring("encrypt=".Length), out var value) || value < 0 || value > 1)
                    {
                        return null;
                    }

                    encrypt = (EResEncryptMethod)value;
                    continue;
                }

                if (line.StartsWith("remoteUrl="))
                {
                    remoteUrl = line.Substring("remoteUrl=".Length).Trim();
                    continue;
                }

                if (line.StartsWith("version="))
                {
                    version = line.Substring("version=".Length).Trim();
                    continue;
                }

                if (line.StartsWith("patchFrom="))
                {
                    patchFrom = line.Substring("patchFrom=".Length).Trim();
                    continue;
                }

                if (line.StartsWith("patchUrl="))
                {
                    patchUrl = line.Substring("patchUrl=".Length).Trim();
                    continue;
                }

                if (line.StartsWith("bundle="))
                {
                    var name = line.Substring("bundle=".Length).Trim();
                    if (name.Length == 0 || files.ContainsKey(name))
                    {
                        return null;
                    }

                    current = new ResPackFile();
                    files.Add(name, current);
                    fileNames.Add(name);
                    continue;
                }

                if (line.StartsWith("md5="))
                {
                    if (current == null)
                    {
                        return null;
                    }

                    current.Md5 = line.Substring("md5=".Length).Trim();
                    continue;
                }

                if (line.StartsWith("url="))
                {
                    if (current == null)
                    {
                        return null;
                    }

                    current.Url = line.Substring("url=".Length).Trim();
                    continue;
                }

                if (current == null)
                {
                    return null;
                }

                assets[line] = fileNames[fileNames.Count - 1];
            }

            if (!sawLocation || assets.Count == 0)
            {
                return null;
            }

            return new ResPackManifest(location, encrypt, remoteUrl, version, patchFrom, patchUrl, assets, files, fileNames);
        }

        /// <summary>
        /// 一个包文件的校验和地址。
        /// </summary>
        private sealed class ResPackFile
        {
            /// <summary>
            /// MD5。可以空。
            /// </summary>
            public string Md5;

            /// <summary>
            /// 单独下载地址。可以空。
            /// </summary>
            public string Url;
        }
    }

    /// <summary>
    /// 一个打出来的包，以及它里面的资源路径。
    /// </summary>
    public sealed class ResPackBundle
    {
        /// <summary>
        /// 包文件名。
        /// </summary>
        public string FileName;

        /// <summary>
        /// MD5。加密之后计算。
        /// </summary>
        public string Md5;

        /// <summary>
        /// 远端地址。包体内为空。
        /// </summary>
        public string Url;

        /// <summary>
        /// 打进这个包的工程路径。
        /// </summary>
        public readonly List<string> Assets = new List<string>();
    }
}
