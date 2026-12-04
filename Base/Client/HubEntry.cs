//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 总入口：点按钮按场景名加载对应游戏
//---

using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyGame
{
    /// <summary>
    /// 挂在总入口场景。进来随机播一首，右上角可以给两个游戏选背景音乐。
    /// 游戏自己的入口在 Awake 里初始化，在 OnDestroy 里销毁。
    /// </summary>
    public sealed class HubEntry : MonoBehaviour
    {
        public const string HubScene = "entry";

        public const string SeeWhoScene = "entry_SeeWho";

        public const string TiaoZhanXiaoChuScene = "entry_TiaoZhanXiaoChu";

        /// <summary>
        /// 回到总入口。游戏场景整段卸掉，清理由各入口的 OnDestroy 做。
        /// </summary>
        public static void OpenHub()
        {
            if (!Application.isPlaying)
            {
                return;
            }

            Open(HubScene);
        }

        private AudioSource mSource;
        private AudioClip mSceneClip;

        /// <summary>
        /// 进场景随机播一首。声源挂在这个物体上，换场景时一起拆掉。
        /// </summary>
        private void Awake()
        {
            mSource = gameObject.AddComponent<AudioSource>();
            mSource.playOnAwake = false;
            mSource.loop = true;
            mSource.spatialBlend = 0f;
            mSceneClip = HubBgm.RandomClip();
            PlayClip(mSceneClip);

            var canvas = UnityEngine.GameObject.Find("EntryCanvas");
            if (canvas != null)
            {
                HubMusicBox.Create(this, canvas.transform);
            }
        }

        /// <summary>
        /// 音乐盒试听。同一首正在播就不重开。
        /// </summary>
        public void PlayClip(AudioClip clip)
        {
            if (mSource == null || clip == null)
            {
                return;
            }

            if (mSource.clip == clip && mSource.isPlaying)
            {
                return;
            }

            mSource.clip = clip;
            mSource.loop = true;
            mSource.Play();
        }

        /// <summary>
        /// 关掉试听，回到进这个场景时的那一首。
        /// </summary>
        public void RestoreScene()
        {
            PlayClip(mSceneClip);
        }

        /// <summary>
        /// 进入《看谁先上车》。
        /// </summary>
        public void OpenSeeWho()
        {
            Open(SeeWhoScene);
        }

        /// <summary>
        /// 进入《挑战消除》。
        /// </summary>
        public void OpenTiaoZhanXiaoChu()
        {
            Open(TiaoZhanXiaoChuScene);
        }

        /// <summary>
        /// 整场景替换。总入口跟着卸掉，不留第二份状态。
        /// </summary>
        private static void Open(string sceneName)
        {
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("游戏场景不在 Build Settings 里：" + sceneName);
                return;
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
