//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 场景管理器。对照 ChatRoom 的 SceneMgr，本工程按场景名整场景替换
//---

using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyGame
{
    /// <summary>场景加载完成。</summary>
    public struct SceneLoaded
    {
        /// <summary>场景名。</summary>
        public string Name;
    }

    /// <summary>场景管理器。加载完成后记下主相机，并发 <see cref="SceneLoaded"/>。</summary>
    public sealed class SceneMgr : Module
    {
        /// <summary>当前场景名。</summary>
        public string CurrentName { get; private set; }

        /// <summary>当前场景的主相机。</summary>
        public Camera MainCamera { get; private set; }

        /// <summary>同步加载并替换当前场景。</summary>
        /// <param name="sceneName">场景名。</param>
        /// <returns>场景在 Build Settings 里时为 true。</returns>
        public bool Load(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Logger.Error("场景不在 Build Settings 里：" + sceneName);
                return false;
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
            return true;
        }

        /// <summary>异步加载并替换当前场景。</summary>
        /// <param name="sceneName">场景名。</param>
        /// <returns>异步操作。场景不在列表里时为空。</returns>
        public AsyncOperation LoadAsync(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || !Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Logger.Error("场景不在 Build Settings 里：" + sceneName);
                return null;
            }

            return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        /// <summary>挂上场景加载回调。</summary>
        protected override bool OnInit()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Capture(SceneManager.GetActiveScene());
            return true;
        }

        /// <summary>卸掉回调。</summary>
        protected override void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            CurrentName = null;
            MainCamera = null;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Capture(scene);
            if (App.Events != null)
            {
                App.Events.Emit(new SceneLoaded { Name = CurrentName });
            }
        }

        private void Capture(Scene scene)
        {
            CurrentName = scene.IsValid() ? scene.name : null;
            MainCamera = Camera.main;
            var cameraMgr = App.Find<CameraMgr>();
            if (cameraMgr != null && MainCamera != null)
            {
                cameraMgr.SetSceneCamera(MainCamera);
            }
        }
    }
}
