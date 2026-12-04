//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源打包配置：落点、加密和补丁
//---

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 打包配置。打哪些目录不在这里选，<see cref="ResPackBuilder"/> 收 Assets 下全部 Res 目录。
    /// 窗口打开时如果工程里还没有，就建一份。
    /// </summary>
    public sealed class ResPackSettings : ScriptableObject
    {
        /// <summary>
        /// 配置资产路径。
        /// </summary>
        public const string AssetPath = "Assets/Games/ResPackSettings.asset";

        /// <summary>
        /// 手动点打包时放哪。打玩家包固定进包体，不看这项。
        /// </summary>
        public EResPackLocation Location = EResPackLocation.InPackage;

        /// <summary>
        /// 远端根地址。没有 OSS 密钥时用它。可以空着。
        /// </summary>
        public string RemoteUrl = "";

        /// <summary>
        /// 加密方式。文件偏移和 ChatRoom 同一套算法。
        /// </summary>
        public EResEncryptMethod Encrypt = EResEncryptMethod.Offset;

        /// <summary>
        /// 有上一版快照时生成二进制补丁。
        /// </summary>
        public bool BuildPatch = true;

        /// <summary>
        /// 读取已有配置，没有就建一份。
        /// </summary>
        /// <returns>配置。</returns>
        public static ResPackSettings LoadOrCreate()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ResPackSettings>(AssetPath);
            if (settings != null)
            {
                return settings;
            }

            settings = CreateInstance<ResPackSettings>();
            AssetDatabase.CreateAsset(settings, AssetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }
    }
}
#endif
