//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 打玩家包前把 Res 目录打进包体
//---

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 从 Build 窗口打玩家包之前，先让 <see cref="ResPackBuilder"/> 把 Res 放进 StreamingAssets。
    /// 不能放在打包回调里，那时 Unity 已经占着构建，资源包打不出来。
    /// 安装包打成功后的路径由 <see cref="ResPackBuildFinished"/> 写到控制台。
    /// 清单仍由打包写入 Resources，运行时由资源管理器创建后端，在 OnDestroy 里卸掉。
    /// </summary>
    [InitializeOnLoad]
    public static class ResPackPlayerBuild
    {
        /// <summary>
        /// 接上 Build 窗口。编辑器加载时做一次。
        /// </summary>
        static ResPackPlayerBuild()
        {
            BuildPlayerWindow.RegisterBuildPlayerHandler(Build);
        }

        /// <summary>
        /// 先固定进包体，成功后再打玩家包。
        /// </summary>
        /// <param name="options">Build 窗口传来的玩家包参数。</param>
        private static void Build(BuildPlayerOptions options)
        {
            if (!ResPackBuilder.BuildIntoPackage())
            {
                Debug.LogError("[ResPack] Res 目录没能打进包体，已取消打玩家包。");
                return;
            }

            BuildPlayerWindow.DefaultBuildMethods.BuildPlayer(options);
        }
    }
}
#endif
