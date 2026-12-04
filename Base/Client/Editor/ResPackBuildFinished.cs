//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 玩家包打成功后输出安装包所在路径
//---

#if UNITY_EDITOR
using System.IO;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 每次玩家包构建结束时由 Unity 调用。成功才打出安装包的绝对路径。
    /// 菜单打 Android 和 Build 窗口都会打到这里，所以只在这一拍输出。
    /// </summary>
    public sealed class ResPackBuildFinished : IPostprocessBuildWithReport
    {
        /// <summary>
        /// 排在其它构建回调后面，路径是控制台里最后一行。
        /// </summary>
        public int callbackOrder => 1000;

        /// <summary>
        /// 构建结束。失败不打路径。
        /// </summary>
        /// <param name="report">这次构建的报告。</param>
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.result != BuildResult.Succeeded)
            {
                return;
            }

            var output = report.summary.outputPath;
            if (string.IsNullOrEmpty(output))
            {
                return;
            }

            Debug.Log("[ResPack] 包路径：" + Path.GetFullPath(output));
        }
    }
}
#endif
