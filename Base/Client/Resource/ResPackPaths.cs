//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包在包内和缓存里的相对路径
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 资源包路径。清单放 Resources，包体文件放 StreamingAssets，远端缓存放持久目录。
    /// </summary>
    public static class ResPackPaths
    {
        /// <summary>
        /// 清单在 Resources 下的名字，不带扩展名。
        /// </summary>
        public const string ManifestResource = "MyGame/respack";

        /// <summary>
        /// 包体和缓存里的子目录。
        /// </summary>
        public const string Folder = "mygame/res";

        /// <summary>
        /// 工程里的清单文件。
        /// </summary>
        public const string ManifestAsset = "Assets/Resources/MyGame/respack.txt";

        /// <summary>
        /// 工程里的包体目录。
        /// </summary>
        public const string StreamingAssetDir = "Assets/StreamingAssets/mygame/res";

        /// <summary>
        /// 包体内某个包文件的地址。用斜杠拼，避免 Android 的 jar 路径被改掉。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <returns>StreamingAssets 地址。</returns>
        public static string StreamingFile(string fileName)
        {
            return Application.streamingAssetsPath + "/" + Folder + "/" + fileName;
        }

        /// <summary>
        /// 远端包和补丁版本号所在的目录。
        /// </summary>
        public static string CacheDir => Application.persistentDataPath + "/" + Folder;

        /// <summary>
        /// 当前缓存对应的版本号。没有打过补丁、也没下齐整包时，这个文件不存在。
        /// </summary>
        public static string VersionFile => CacheDir + "/version.txt";

        /// <summary>
        /// 远端包下载后的本地文件。
        /// </summary>
        /// <param name="fileName">包文件名。</param>
        /// <returns>持久目录里的文件。</returns>
        public static string CacheFile(string fileName)
        {
            return CacheDir + "/" + fileName;
        }
    }
}
