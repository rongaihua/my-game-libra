//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 编辑器点播放也从总入口场景开始
//---

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MyGame.Editor
{
    /// <summary>
    /// 播放从总入口进。游戏场景仍在 Build Settings 里，由按钮加载。
    /// </summary>
    [InitializeOnLoad]
    public static class HubPlayMode
    {
        private const string ScenePath = "Packages/com.rongaihua.my-game-libra/Res/Hub/Scenes/entry.unity";

        static HubPlayMode()
        {
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene != null)
            {
                EditorSceneManager.playModeStartScene = scene;
            }
        }
    }
}
