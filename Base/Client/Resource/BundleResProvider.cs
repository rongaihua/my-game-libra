//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 按打包清单读资源包。包体内走 StreamingAssets，远端走缓存
//---

using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 打包资源后端。清单在初始化时读一次，包文件按资源路径打开，销毁时由资源管理器归还。
    /// </summary>
    public sealed class BundleResProvider : IResProvider
    {
        /// <summary>
        /// 已打开的包，键是包文件名。
        /// </summary>
        private readonly Dictionary<string, AssetBundle> mBundles = new Dictionary<string, AssetBundle>();

        /// <summary>
        /// 清单。
        /// </summary>
        private readonly ResPackManifest mManifest;

        /// <summary>
        /// 构造。
        /// </summary>
        /// <param name="manifest">已经解析好的清单。</param>
        private BundleResProvider(ResPackManifest manifest)
        {
            mManifest = manifest;
        }

        /// <summary>
        /// 后端名字。
        /// </summary>
        public string Name => mManifest.Location == EResPackLocation.Remote ? "RemotePack" : "Package";

        /// <summary>
        /// 有清单就用这份后端，没有就让调用方改走 Resources。
        /// </summary>
        /// <returns>后端。没有清单或清单损坏时为空。</returns>
        public static BundleResProvider TryCreate()
        {
            var text = Resources.Load<TextAsset>(ResPackPaths.ManifestResource);
            if (text == null || string.IsNullOrEmpty(text.text))
            {
                return null;
            }

            var manifest = ResPackManifest.Parse(text.text);
            Resources.UnloadAsset(text);
            if (manifest == null)
            {
                Logger.Error("[ResPack] 清单解析失败。");
                return null;
            }

            Logger.Info("[ResPack] 清单：" + manifest.Location + "，加密 " + manifest.Encrypt + "，资源 " + manifest.AssetCount);
            var provider = new BundleResProvider(manifest);
            ResPackUpdate.Prepare(manifest);
            return provider;
        }

        /// <summary>
        /// 资源是否在清单里。
        /// </summary>
        /// <param name="resName">资源路径。</param>
        /// <returns>在清单里时为 true。</returns>
        public bool Exists(string resName)
        {
            return mManifest.TryGetBundle(resName, out _);
        }

        /// <summary>
        /// 按清单打开包再取出资源。
        /// </summary>
        /// <param name="resName">资源路径。</param>
        /// <returns>资源。不在清单里或包打不开时为空。</returns>
        public Object LoadAsset(string resName)
        {
            if (!mManifest.TryGetBundle(resName, out var fileName))
            {
                return null;
            }

            var bundle = OpenBundle(fileName);
            if (bundle == null)
            {
                return null;
            }

            return bundle.LoadAsset(resName);
        }

        /// <summary>
        /// 单个资源不单独卸载，包还被同包的其它资源用着。整包在 <see cref="Shutdown"/> 归还。
        /// </summary>
        /// <param name="asset">资源。</param>
        public void UnloadAsset(Object asset)
        {
        }

        /// <summary>
        /// 按文件名加载。这里的名字是磁盘文件名，不是资源路径。
        /// </summary>
        /// <param name="bundleName">包文件名。</param>
        /// <returns>已经打开的包。打不开时为空。</returns>
        public AssetBundle LoadBundle(string bundleName)
        {
            return OpenBundle(bundleName);
        }

        /// <summary>
        /// 卸掉指定的包。
        /// </summary>
        /// <param name="bundle">资源包。</param>
        /// <param name="unloadAllObjects">是否连带卸载包内对象。</param>
        public void UnloadBundle(AssetBundle bundle, bool unloadAllObjects)
        {
            if (!bundle)
            {
                return;
            }

            string found = null;
            foreach (var pair in mBundles)
            {
                if (pair.Value == bundle)
                {
                    found = pair.Key;
                    break;
                }
            }

            if (found != null)
            {
                mBundles.Remove(found);
            }

            bundle.Unload(unloadAllObjects);
        }

        /// <summary>
        /// 卸掉全部已打开的包。
        /// </summary>
        public void Shutdown()
        {
            foreach (var pair in mBundles)
            {
                if (pair.Value)
                {
                    pair.Value.Unload(true);
                }
            }

            mBundles.Clear();
        }

        /// <summary>
        /// 打开包。包体内直接读安装包，远端先看缓存，没有再按清单地址下载。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <returns>包。打不开时为空。</returns>
        private AssetBundle OpenBundle(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                return null;
            }

            if (mBundles.TryGetValue(fileName, out var cached) && cached)
            {
                return cached;
            }

            var path = ResolvePath(fileName);
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var offset = mManifest.Encrypt == EResEncryptMethod.Offset ? (ulong)ResPackEncrypt.Offset(fileName) : 0UL;
            var bundle = offset > 0 ? AssetBundle.LoadFromFile(path, 0, offset) : AssetBundle.LoadFromFile(path);
            if (!bundle)
            {
                Logger.Error("[ResPack] 打不开包：" + path);
                return null;
            }

            mBundles[fileName] = bundle;
            return bundle;
        }

        /// <summary>
        /// 解析包文件的实际路径。远端地址为空时不下载。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <returns>可 LoadFromFile 的路径。还没有文件时为空。</returns>
        private string ResolvePath(string fileName)
        {
            if (mManifest.Location == EResPackLocation.InPackage)
            {
                return ResPackPaths.StreamingFile(fileName);
            }

            var cache = ResPackPaths.CacheFile(fileName);
            mManifest.TryGetBundleFile(fileName, out var md5, out _);
            if (ResPackRemote.Download(mManifest.RemoteFileUrl(fileName), cache, md5))
            {
                ResPackUpdate.NoteIfComplete(mManifest);
                return cache;
            }

            return null;
        }
    }
}
