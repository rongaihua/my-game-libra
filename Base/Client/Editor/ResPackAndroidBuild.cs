//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 把 Res 打进包体后打出 Android APK
//---

#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 打 Android 安装包。资源包仍由 <see cref="ResPackBuilder"/> 放进 StreamingAssets，这里只负责切平台和出 APK。
    /// 菜单和触发文件都会先写触发，避免切平台重载后把这次打包丢掉。
    /// </summary>
    public static class ResPackAndroidBuild
    {
        /// <summary>
        /// 编辑器看到这个文件就继续打包。内容是 start 或 build。
        /// </summary>
        private const string TriggerPath = "Library/MyGameBuildAndroid.trigger";

        /// <summary>
        /// 这次打包的进度和结果。
        /// </summary>
        private const string LogPath = "Library/MyGameBuildAndroid.log";

        /// <summary>
        /// 安装包目录和文件名前缀。后面接工程里的 versionCode，避免每次都盖成同一个 1.0。
        /// </summary>
        private const string ApkDirectory = "Builds/Android";

        /// <summary>
        /// 安装包文件名前缀。
        /// </summary>
        private const string ApkPrefix = "see_who_pulls_faster_";

        /// <summary>
        /// 正在出包，避免重入再打一次。
        /// </summary>
        private static bool sBuilding;

        /// <summary>
        /// 等编译或退出播放的次数。
        /// </summary>
        private static int sWaits;

        /// <summary>
        /// 编辑器加载后，如果有人留下触发文件，就接着打。
        /// </summary>
        [InitializeOnLoadMethod]
        private static void OnLoad()
        {
            if (!File.Exists(TriggerPath))
            {
                return;
            }

            EditorApplication.delayCall += Continue;
        }

        /// <summary>
        /// 菜单。先留下触发，切到 Android 重载后还能接着打。
        /// </summary>
        [MenuItem("MyGame/打 Android 包")]
        public static void BuildFromMenu()
        {
            Directory.CreateDirectory("Library");
            File.WriteAllText(TriggerPath, "start");
            sWaits = 0;
            Continue();
        }

        /// <summary>
        /// 命令行入口。调用前要已经是 Android 平台，例如 -buildTarget Android。
        /// </summary>
        public static void BuildAndroidBatch()
        {
            BuildAndroid(true);
        }

        /// <summary>
        /// 等编辑器空闲。还不是 Android 就先切平台。
        /// </summary>
        private static void Continue()
        {
            if (sBuilding)
            {
                return;
            }

            if (!File.Exists(TriggerPath))
            {
                return;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlaying)
            {
                if (EditorApplication.isPlaying)
                {
                    EditorApplication.isPlaying = false;
                }

                sWaits++;
                if (sWaits > 600)
                {
                    Fail("编辑器一直在编译或播放，已取消打 Android 包。");
                    return;
                }

                EditorApplication.delayCall += Continue;
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                File.WriteAllText(TriggerPath, "build");
                Log("切换到 Android。");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                {
                    Fail("切换到 Android 失败。");
                    return;
                }

                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                {
                    return;
                }
            }

            File.Delete(TriggerPath);
            BuildAndroid(false);
        }

        /// <summary>
        /// 先把 Res 打进包体，再打 APK。
        /// </summary>
        /// <param name="quitWhenDone">命令行打完后退出编辑器。</param>
        private static void BuildAndroid(bool quitWhenDone)
        {
            sBuilding = true;
            var code = 1;
            try
            {
                Log("开始打 Android 包。");
                if (!ResPackBuilder.BuildIntoPackage())
                {
                    Fail("Res 目录没能打进包体。");
                    return;
                }

                var scenes = EnabledScenes();
                if (scenes.Length == 0)
                {
                    Fail("Build Settings 里没有启用的场景。");
                    return;
                }

                Directory.CreateDirectory(ApkDirectory);
                // 安装界面读的是 bundleVersion，以前写死 1.0，所以每次都显示版本 1.0。
                // 和 versionCode 用同一个数，文件名也带上它。
                var version = PlayerSettings.Android.bundleVersionCode;
                PlayerSettings.bundleVersion = version.ToString();
                var apkPath = ApkDirectory + "/" + ApkPrefix + version + ".apk";

                EditorUserBuildSettings.buildAppBundle = false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = apkPath,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android
                });
                if (report.summary.result != BuildResult.Succeeded)
                {
                    Fail(report.summary.result + " " + Errors(report));
                    return;
                }

                code = 0;
                Log("RESULT success " + Path.GetFullPath(apkPath));
            }
            finally
            {
                sBuilding = false;
                if (quitWhenDone)
                {
                    EditorApplication.Exit(code);
                }
            }
        }

        /// <summary>
        /// 启用的场景。
        /// </summary>
        /// <returns>场景路径。</returns>
        private static string[] EnabledScenes()
        {
            var scenes = EditorBuildSettings.scenes;
            var enabled = new List<string>();
            for (var i = 0; i < scenes.Length; i++)
            {
                if (scenes[i].enabled)
                {
                    enabled.Add(scenes[i].path);
                }
            }

            return enabled.ToArray();
        }

        /// <summary>
        /// 收集构建报告里的错误。
        /// </summary>
        /// <param name="report">构建报告。</param>
        /// <returns>错误文本。</returns>
        private static string Errors(BuildReport report)
        {
            var builder = new StringBuilder();
            var steps = report.steps;
            for (var i = 0; i < steps.Length; i++)
            {
                var messages = steps[i].messages;
                for (var messageIndex = 0; messageIndex < messages.Length; messageIndex++)
                {
                    var message = messages[messageIndex];
                    if (message.type != LogType.Error && message.type != LogType.Exception)
                    {
                        continue;
                    }

                    if (builder.Length > 0)
                    {
                        builder.Append('\n');
                    }

                    builder.Append(message.content);
                }
            }

            return builder.ToString();
        }

        /// <summary>
        /// 记失败并删掉触发，避免重载后又打一次。
        /// </summary>
        /// <param name="message">原因。</param>
        private static void Fail(string message)
        {
            if (File.Exists(TriggerPath))
            {
                File.Delete(TriggerPath);
            }

            Log("RESULT failed " + message);
            Debug.LogError("[ResPack] " + message);
        }

        /// <summary>
        /// 追加一行进度。
        /// </summary>
        /// <param name="message">内容。</param>
        private static void Log(string message)
        {
            Debug.Log("[ResPack] " + message);
            File.AppendAllText(LogPath, message + "\n");
        }
    }
}
#endif
