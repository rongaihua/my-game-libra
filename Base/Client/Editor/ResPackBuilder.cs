//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 把 Assets 下的 Res 目录和 Libra 包里的 Res 打成资源包，加密后放进包体或上传，并按上一版生成补丁
//---

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 资源打包。先打到 Library，再加密、做补丁、上传或拷进包体，最后才写清单和快照。
    /// </summary>
    public static class ResPackBuilder
    {
        /// <summary>
        /// 临时输出目录，不进玩家包。
        /// </summary>
        private const string OutputDir = "Library/MyGameResPack";

        /// <summary>
        /// 按配置打包。目录固定是 Assets 下的 Res，不看配置里的列表。
        /// </summary>
        /// <param name="settings">加密、补丁和手动打包时的落点。</param>
        /// <param name="locationOverride">不为空时改落点。打玩家包用来固定进包体。</param>
        /// <returns>成功时为 true。没有 Res 目录也算成功。</returns>
        public static bool Build(ResPackSettings settings, EResPackLocation? locationOverride = null)
        {
            if (settings == null)
            {
                Debug.LogError("[ResPack] 没有打包配置。");
                return false;
            }

            var location = locationOverride ?? settings.Location;
            var folders = FindResFolders();
            if (folders.Count == 0)
            {
                ClearPackageOutput();
                Debug.Log("[ResPack] 没有 Res 目录，已清掉包体里的旧资源包。");
                return true;
            }

            var bundles = Collect(folders);
            if (bundles == null || bundles.Count == 0)
            {
                Debug.LogError("[ResPack] Res 目录里没有可打包的资源。");
                return false;
            }

            ResPackOss oss = null;
            var ossResult = ResPackOss.OpenResult.NoKeys;
            if (location == EResPackLocation.Remote)
            {
                ossResult = ResPackOss.TryOpen(out oss);
            }

            if (ossResult == ResPackOss.OpenResult.Failed)
            {
                return false;
            }

            try
            {
                using (oss)
                {
                    EditorUtility.DisplayProgressBar("打包资源", "生成资源包", 0.2f);
                    if (!BuildBundles(bundles) || !Encrypt(settings, bundles))
                    {
                        return false;
                    }

                    var version = ResPackHash.VersionOf(bundles);
                    var platform = PlatformName();
                    var patchFrom = string.Empty;
                    var patchUrl = string.Empty;
                    if (settings.BuildPatch)
                    {
                        EditorUtility.DisplayProgressBar("打包资源", "生成补丁", 0.55f);
                        if (!ResPackPatchBuild.TryBuild(OutputDir, out var zip, out patchFrom))
                        {
                            return false;
                        }

                        if (!string.IsNullOrEmpty(zip) && location == EResPackLocation.Remote)
                        {
                            if (!Upload(ossResult, oss, settings.RemoteUrl, platform, zip, "patches", out patchUrl))
                            {
                                return false;
                            }
                        }
                        else if (!string.IsNullOrEmpty(zip))
                        {
                            Debug.Log("[ResPack] 补丁文件：" + zip);
                        }

                        if (string.IsNullOrEmpty(patchUrl))
                        {
                            patchFrom = string.Empty;
                        }
                    }

                    EditorUtility.DisplayProgressBar("打包资源", "放置资源包", 0.75f);
                    if (!PlaceBundles(settings, location, bundles, ossResult, oss, platform))
                    {
                        return false;
                    }

                    EditorUtility.DisplayProgressBar("打包资源", "写入清单", 0.9f);
                    var text = ResPackManifest.Build(
                        location,
                        settings.Encrypt,
                        settings.RemoteUrl,
                        version,
                        patchFrom,
                        patchUrl,
                        bundles);
                    if (!WriteManifest(text) || !ResPackPatchBuild.SaveSnapshot(OutputDir, version))
                    {
                        return false;
                    }

                    AssetDatabase.Refresh();
                    Debug.Log("[ResPack] 打包完成：" + PlacedDirectory(location, bundles) + "，" + location + "，加密 " + settings.Encrypt + "，" + folders.Count + " 个 Res 目录，" + bundles.Count + " 个包，补丁 " + (string.IsNullOrEmpty(patchUrl) ? "无" : patchUrl) + "，目标 " + EditorUserBuildSettings.activeBuildTarget);
                    return true;
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        /// <summary>
        /// 把 Res 打进包体。没有配置资产时用默认加密，打完即丢，不写进工程。
        /// </summary>
        /// <returns>成功时为 true。</returns>
        public static bool BuildIntoPackage()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ResPackSettings>(ResPackSettings.AssetPath);
            var temporary = false;
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<ResPackSettings>();
                temporary = true;
            }

            try
            {
                return Build(settings, EResPackLocation.InPackage);
            }
            finally
            {
                if (temporary)
                {
                    UnityEngine.Object.DestroyImmediate(settings);
                }
            }
        }

        /// <summary>
        /// 按配置给包文件补偏移，并记下加密后的 MD5。
        /// </summary>
        /// <param name="settings">配置。</param>
        /// <param name="bundles">打出来的包。</param>
        /// <returns>全部成功时为 true。</returns>
        private static bool Encrypt(ResPackSettings settings, List<ResPackBundle> bundles)
        {
            for (var i = 0; i < bundles.Count; i++)
            {
                var path = Path.Combine(OutputDir, bundles[i].FileName);
                if (!File.Exists(path))
                {
                    Debug.LogError("[ResPack] 找不到打出来的包：" + path);
                    return false;
                }

                if (settings.Encrypt == EResEncryptMethod.Offset && !ResPackEncrypt.Prefix(path))
                {
                    return false;
                }

                bundles[i].Md5 = ResPackHash.FileMd5(path);
                if (string.IsNullOrEmpty(bundles[i].Md5))
                {
                    Debug.LogError("[ResPack] 计算 MD5 失败：" + path);
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Assets 下每个名为 Res 的目录，再加上 Libra 包自己的 Res。编辑器目录和 StreamingAssets 不算。
        /// </summary>
        /// <returns>工程路径，父目录排在子目录前面。</returns>
        private static List<string> FindResFolders()
        {
            var folders = new List<string>();
            var guids = AssetDatabase.FindAssets("t:Folder", new[] { "Assets" });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                if (!IsResFolder(path))
                {
                    continue;
                }

                folders.Add(path);
            }

            var packageRes = ResMgr.PackageRoot + "Res";
            if (AssetDatabase.IsValidFolder(packageRes))
            {
                folders.Add(packageRes);
            }

            folders.Sort(StringComparer.Ordinal);
            return folders;
        }

        /// <summary>
        /// 是不是要打进包的 Res 目录。只收 Assets 下的，框架包里的场景不进资源包。
        /// </summary>
        /// <param name="path">工程路径。</param>
        /// <returns>要收进包时为 true。</returns>
        private static bool IsResFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (!string.Equals(Path.GetFileName(path), "Res", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (path.StartsWith("Assets/StreamingAssets", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return path.IndexOf("/Editor/", StringComparison.OrdinalIgnoreCase) < 0;
        }

        /// <summary>
        /// 每个目录打成一个包。同一个资源只进第一次出现的目录。
        /// </summary>
        /// <param name="folders">工程目录。</param>
        /// <returns>要打的包。没有资源时为空列表。</returns>
        private static List<ResPackBundle> Collect(List<string> folders)
        {
            var bundles = new List<ResPackBundle>();
            var usedNames = new HashSet<string>();
            var usedAssets = new HashSet<string>();
            if (folders == null)
            {
                return bundles;
            }

            for (var i = 0; i < folders.Count; i++)
            {
                var folder = folders[i];
                if (string.IsNullOrEmpty(folder) || !AssetDatabase.IsValidFolder(folder))
                {
                    Debug.LogWarning("[ResPack] 跳过无效目录：" + folder);
                    continue;
                }

                var bundle = new ResPackBundle();
                bundle.FileName = FileName(folder, usedNames);
                var guids = AssetDatabase.FindAssets(string.Empty, new[] { folder });
                for (var guidIndex = 0; guidIndex < guids.Length; guidIndex++)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[guidIndex]);
                    if (!Include(path) || !usedAssets.Add(path))
                    {
                        continue;
                    }

                    bundle.Assets.Add(path);
                }

                if (bundle.Assets.Count == 0)
                {
                    Debug.LogWarning("[ResPack] 目录里没有资源：" + folder);
                    continue;
                }

                bundles.Add(bundle);
            }

            return bundles;
        }

        /// <summary>
        /// 调用 Unity 打包。失败时清单和包体都不改。
        /// </summary>
        /// <param name="bundles">要打的包。</param>
        /// <returns>成功时为 true。</returns>
        private static bool BuildBundles(List<ResPackBundle> bundles)
        {
            if (Directory.Exists(OutputDir))
            {
                Directory.Delete(OutputDir, true);
            }

            Directory.CreateDirectory(OutputDir);
            var builds = new AssetBundleBuild[bundles.Count];
            for (var i = 0; i < bundles.Count; i++)
            {
                var bundle = bundles[i];
                builds[i] = new AssetBundleBuild
                {
                    assetBundleName = bundle.FileName,
                    assetNames = bundle.Assets.ToArray()
                };
            }

            var manifest = BuildPipeline.BuildAssetBundles(
                OutputDir,
                builds,
                BuildAssetBundleOptions.ChunkBasedCompression | BuildAssetBundleOptions.StrictMode,
                EditorUserBuildSettings.activeBuildTarget);
            if (manifest == null)
            {
                Debug.LogError("[ResPack] 生成资源包失败。");
                return false;
            }

            return true;
        }

        /// <summary>
        /// 清单写到 Resources，真机不用去 jar 里读文本。
        /// </summary>
        /// <param name="text">清单正文。</param>
        /// <returns>写成功时为 true。</returns>
        private static bool WriteManifest(string text)
        {
            var directory = Path.GetDirectoryName(ResPackPaths.ManifestAsset);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(ResPackPaths.ManifestAsset, text);
            return true;
        }

        /// <summary>
        /// 这次包文件落在哪。包体内是 StreamingAssets 目录，远端是上传地址所在目录，没传上去就用临时目录。
        /// </summary>
        /// <param name="location">这一次的落点。</param>
        /// <param name="bundles">已经放过的包。远端地址写在 <see cref="ResPackBundle.Url"/>。</param>
        /// <returns>目录的绝对路径或远端目录。</returns>
        private static string PlacedDirectory(EResPackLocation location, List<ResPackBundle> bundles)
        {
            if (location == EResPackLocation.InPackage)
            {
                return Path.GetFullPath(ResPackPaths.StreamingAssetDir);
            }

            for (var i = 0; i < bundles.Count; i++)
            {
                var url = bundles[i].Url;
                if (string.IsNullOrEmpty(url))
                {
                    continue;
                }

                var slash = url.LastIndexOf('/');
                return slash > 0 ? url.Substring(0, slash) : url;
            }

            return Path.GetFullPath(OutputDir);
        }

        /// <summary>
        /// 包体内把包文件拷进 StreamingAssets。远端先上传，成功后再清掉包里的旧文件。
        /// </summary>
        /// <param name="settings">配置。远端地址从这里读。</param>
        /// <param name="location">这一次的落点。</param>
        /// <param name="bundles">打出来的包。</param>
        /// <param name="ossResult">OSS 是否可用。</param>
        /// <param name="oss">OSS 会话。没有密钥时为空。</param>
        /// <param name="platform">平台名。</param>
        /// <returns>成功时为 true。</returns>
        private static bool PlaceBundles(ResPackSettings settings, EResPackLocation location, List<ResPackBundle> bundles, ResPackOss.OpenResult ossResult, ResPackOss oss, string platform)
        {
            if (location == EResPackLocation.Remote)
            {
                for (var i = 0; i < bundles.Count; i++)
                {
                    var source = Path.Combine(OutputDir, bundles[i].FileName);
                    if (!Upload(ossResult, oss, settings.RemoteUrl, platform, source, "bundles", out var url))
                    {
                        return false;
                    }

                    bundles[i].Url = url;
                }
            }

            Directory.CreateDirectory(ResPackPaths.StreamingAssetDir);
            ClearCopiedBundles();
            if (location != EResPackLocation.InPackage)
            {
                return true;
            }

            for (var i = 0; i < bundles.Count; i++)
            {
                var fileName = bundles[i].FileName;
                var source = Path.Combine(OutputDir, fileName);
                if (!File.Exists(source))
                {
                    Debug.LogError("[ResPack] 找不到打出来的包：" + source);
                    return false;
                }

                File.Copy(source, Path.Combine(ResPackPaths.StreamingAssetDir, fileName), true);
            }

            return true;
        }

        /// <summary>
        /// 没有 Res 目录时清掉上次留在包体和清单里的文件，避免旧包还进安装包。
        /// </summary>
        private static void ClearPackageOutput()
        {
            ClearCopiedBundles();
            if (File.Exists(ResPackPaths.ManifestAsset))
            {
                File.Delete(ResPackPaths.ManifestAsset);
                var meta = ResPackPaths.ManifestAsset + ".meta";
                if (File.Exists(meta))
                {
                    File.Delete(meta);
                }
            }

            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 删掉上次拷进包体的包文件，避免换成远端后旧包还留在安装包里。
        /// </summary>
        private static void ClearCopiedBundles()
        {
            if (!Directory.Exists(ResPackPaths.StreamingAssetDir))
            {
                return;
            }

            var files = Directory.GetFiles(ResPackPaths.StreamingAssetDir, "*.ab");
            for (var i = 0; i < files.Length; i++)
            {
                File.Delete(files[i]);
                var meta = files[i] + ".meta";
                if (File.Exists(meta))
                {
                    File.Delete(meta);
                }
            }
        }

        /// <summary>
        /// 远端上传。有 OSS 会话就走 OSS，否则 PUT 到上传地址。
        /// </summary>
        /// <param name="ossResult">OSS 是否可用。</param>
        /// <param name="oss">OSS 会话。</param>
        /// <param name="remoteUrl">没有 OSS 时用的根地址。</param>
        /// <param name="platform">平台名。</param>
        /// <param name="path">本地文件。</param>
        /// <param name="remoteDir">OSS 子目录。</param>
        /// <param name="url">下载地址。</param>
        /// <returns>上传成功或地址为空因而跳过时为 true。</returns>
        private static bool Upload(ResPackOss.OpenResult ossResult, ResPackOss oss, string remoteUrl, string platform, string path, string remoteDir, out string url)
        {
            if (ossResult == ResPackOss.OpenResult.Ready)
            {
                return oss.Upload(path, remoteDir, platform, out url);
            }

            url = JoinRemote(remoteUrl, Path.GetFileName(path));
            return ResPackRemote.Upload(path, url);
        }

        /// <summary>
        /// 当前打包平台在 OSS 路径里的名字，和 ChatRoom 的平台目录一致。
        /// </summary>
        /// <returns>平台目录名。</returns>
        private static string PlatformName()
        {
            switch (EditorUserBuildSettings.activeBuildTarget)
            {
                case BuildTarget.Android:
                    return "android";
                case BuildTarget.iOS:
                    return "ios";
                case BuildTarget.StandaloneOSX:
                    return "osx";
                case BuildTarget.WebGL:
                    return "webgl";
                case BuildTarget.StandaloneWindows:
                case BuildTarget.StandaloneWindows64:
                    return "windows";
                default:
                    return EditorUserBuildSettings.activeBuildTarget.ToString().ToLowerInvariant();
            }
        }

        /// <summary>
        /// 拼一个包的上传地址。根地址为空时返回空，上传逻辑会跳过。
        /// </summary>
        /// <param name="remoteUrl">根地址。</param>
        /// <param name="fileName">包文件名。</param>
        /// <returns>完整地址。</returns>
        private static string JoinRemote(string remoteUrl, string fileName)
        {
            if (string.IsNullOrWhiteSpace(remoteUrl))
            {
                return string.Empty;
            }

            var url = remoteUrl.Trim();
            if (url.EndsWith("/"))
            {
                return url + fileName;
            }

            return url + "/" + fileName;
        }

        /// <summary>
        /// 目录名转成包文件名，重名时加序号。
        /// </summary>
        /// <param name="folder">工程目录。</param>
        /// <param name="used">已经用过的文件名。</param>
        /// <returns>包文件名。</returns>
        private static string FileName(string folder, HashSet<string> used)
        {
            var trimmed = folder.TrimEnd('/', '\\');
            var name = Path.GetFileName(trimmed);
            if (string.Equals(name, "Res", StringComparison.OrdinalIgnoreCase))
            {
                var parent = Path.GetFileName(Path.GetDirectoryName(trimmed));
                if (!string.IsNullOrEmpty(parent))
                {
                    name = parent;
                }
            }

            var builder = new StringBuilder(name.Length);
            for (var i = 0; i < name.Length; i++)
            {
                var c = char.ToLowerInvariant(name[i]);
                builder.Append(char.IsLetterOrDigit(c) ? c : '_');
            }

            if (builder.Length == 0)
            {
                builder.Append("pack");
            }

            var baseName = builder.ToString();
            var fileName = baseName + ".ab";
            var index = 2;
            while (!used.Add(fileName))
            {
                fileName = baseName + "_" + index + ".ab";
                index++;
            }

            return fileName;
        }

        /// <summary>
        /// 脚本、场景和编辑器目录不打进资源包。场景由 Build Settings 进玩家包，不能和普通资源放进同一个包。
        /// </summary>
        /// <param name="path">工程路径。</param>
        /// <returns>要打进包时为 true。</returns>
        private static bool Include(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path))
            {
                return false;
            }

            if (path.IndexOf("/Editor/", StringComparison.Ordinal) >= 0)
            {
                return false;
            }

            var extension = Path.GetExtension(path);
            return !extension.Equals(".cs", StringComparison.OrdinalIgnoreCase)
                   && !extension.Equals(".unity", StringComparison.OrdinalIgnoreCase)
                   && !extension.Equals(".dll", StringComparison.OrdinalIgnoreCase)
                   && !extension.Equals(".asmdef", StringComparison.OrdinalIgnoreCase)
                   && !extension.Equals(".asmref", StringComparison.OrdinalIgnoreCase)
                   && !extension.Equals(".rsp", StringComparison.OrdinalIgnoreCase);
        }
    }
}
#endif
