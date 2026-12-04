//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 打包窗口：打资源包，或走整包构建出 Android 安装包
//---

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 打包窗口。落点写在 <see cref="ResPackSettings"/> 里。目录不用选，Assets 下的 Res 都会打。
    /// 打包资源只打资源包。打整包交给 <see cref="ResPackAndroidBuild.BuildFromMenu"/>。
    /// </summary>
    public sealed class ResPackWindow : EditorWindow
    {
        /// <summary>
        /// 位置选项。
        /// </summary>
        private static readonly string[] LocationLabels = { "包体内", "远端" };

        /// <summary>
        /// 加密选项，下标和 <see cref="EResEncryptMethod"/> 一致。
        /// </summary>
        private static readonly string[] EncryptLabels = { "不加密", "文件偏移" };

        /// <summary>
        /// 当前配置。
        /// </summary>
        private ResPackSettings mSettings;

        /// <summary>
        /// 打开窗口。
        /// </summary>
        [MenuItem("MyGame/打包资源...")]
        private static void Open()
        {
            GetWindow<ResPackWindow>("打包");
        }

        /// <summary>
        /// 读配置。
        /// </summary>
        private void OnEnable()
        {
            mSettings = ResPackSettings.LoadOrCreate();
        }

        /// <summary>
        /// 画落点和上传地址。目录不用画，打包时自己收 Res。
        /// </summary>
        private void OnGUI()
        {
            if (mSettings == null)
            {
                mSettings = ResPackSettings.LoadOrCreate();
            }

            var index = mSettings.Location == EResPackLocation.Remote ? 1 : 0;
            var next = EditorGUILayout.Popup("位置", index, LocationLabels);
            mSettings.Location = next == 1 ? EResPackLocation.Remote : EResPackLocation.InPackage;
            var encrypt = (int)mSettings.Encrypt;
            if (encrypt < 0 || encrypt >= EncryptLabels.Length)
            {
                encrypt = 0;
            }

            mSettings.Encrypt = (EResEncryptMethod)EditorGUILayout.Popup("加密", encrypt, EncryptLabels);
            mSettings.BuildPatch = EditorGUILayout.Toggle("生成补丁", mSettings.BuildPatch);

            using (new EditorGUI.DisabledScope(mSettings.Location != EResPackLocation.Remote))
            {
                mSettings.RemoteUrl = EditorGUILayout.TextField("上传地址", mSettings.RemoteUrl ?? string.Empty);
            }

            EditorGUILayout.HelpBox(
                mSettings.Location == EResPackLocation.InPackage
                    ? "打包资源：Assets 下每个名为 Res 的目录都会打进 StreamingAssets。真机按同一个偏移打开。勾了生成补丁时，和上一版快照做差分，补丁留在 Library。打整包会先做这一步，再出 Android 安装包。"
                    : "打包资源才按远端上传。打整包时 Res 目录仍然进包体，然后出 Android 安装包。有环境变量 OSS_UNITY_ACCESS_KEY_ID 和 OSS_UNITY_ACCESS_KEY_SECRET 时，上传到 OSS 桶 res-inframe，目录 yin-fu-dao/unity_assets，文件名用 MD5，远端已有则跳过。没有密钥就用上传地址，地址空着则跳过。",
                MessageType.Info);

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("打包资源"))
                {
                    SaveSettings();
                    ResPackBuilder.Build(mSettings);
                }

                if (GUILayout.Button("打整包"))
                {
                    SaveSettings();
                    ResPackAndroidBuild.BuildFromMenu();
                }
            }

            if (GUI.changed)
            {
                EditorUtility.SetDirty(mSettings);
            }
        }

        /// <summary>
        /// 把窗口上的加密和落点写进配置资产。打整包会重载编辑器，不存就会丢掉。
        /// </summary>
        private void SaveSettings()
        {
            EditorUtility.SetDirty(mSettings);
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
