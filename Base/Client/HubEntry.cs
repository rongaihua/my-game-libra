//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-08
// Desc: 总入口：点按钮按场景名加载对应游戏，右下角显示版本号
//---

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>
    /// 挂在总入口场景。进来随机播一首，右上角可以给两个游戏选背景音乐，右下角写版本号。
    /// 游戏自己的入口在 Awake 里初始化，在 OnDestroy 里销毁。
    /// </summary>
    public sealed class HubEntry : MonoBehaviour
    {
        public const string HubScene = "entry";

        public const string SeeWhoScene = "entry_SeeWho";

        public const string TiaoZhanXiaoChuScene = "entry_TiaoZhanXiaoChu";

        public const string BusJamScene = "entry_BusJam";

        public const string LianLianKanScene = "entry_LianLianKan";

        public const string LittleRogueScene = "entry_LittleRogue";

        public const string WallKickScene = "entry_WallKick";

        public const string ShouTaScene = "entry_ShouTa";

        public const string PuttScene = "entry_Putt";

        public const string PoolScene = "entry_Pool";

        public const string RaceScene = "entry_Race";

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
        /// 横屏游戏打开时锁住。回到总入口再放开。
        /// </summary>
        public static void UseLandscape()
        {
            Screen.autorotateToPortrait = false;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeRight = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.orientation = ScreenOrientation.LandscapeLeft;
        }

        /// <summary>
        /// 总入口恢复工程默认的自动旋转。
        /// </summary>
        public static void UseAuto()
        {
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = true;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        /// <summary>
        /// 进场景随机播一首。声源挂在这个物体上，换场景时一起拆掉。
        /// </summary>
        private void Awake()
        {
            UseAuto();
            mSource = gameObject.AddComponent<AudioSource>();
            mSource.playOnAwake = false;
            mSource.loop = true;
            mSource.spatialBlend = 0f;
            mSceneClip = HubBgm.RandomClip();
            PlayClip(mSceneClip);

            var canvas = UnityEngine.GameObject.Find("EntryCanvas");
            if (canvas != null)
            {
                ShowVersion(canvas.transform);
                HubMusicBox.Create(this, canvas.transform);
            }
        }

        /// <summary>
        /// 右下角写 Player Settings 里的版本号。字挂在入口画布上，换场景一起拆掉。
        /// </summary>
        private static void ShowVersion(Transform canvas)
        {
            if (canvas.Find("Version") != null)
            {
                return;
            }

            var sample = canvas.GetComponentInChildren<Text>();
            var label = new UnityEngine.GameObject("Version", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text), typeof(Shadow));
            label.transform.SetParent(canvas, false);

            var rect = (RectTransform)label.transform;
            rect.anchorMin = new Vector2(1f, 0f);
            rect.anchorMax = new Vector2(1f, 0f);
            rect.pivot = new Vector2(1f, 0f);
            rect.anchoredPosition = new Vector2(-40f, 40f);
            rect.sizeDelta = new Vector2(420f, 56f);

            var shadow = label.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.16f, 0.28f, 0.85f);
            shadow.effectDistance = new Vector2(2f, -2f);

            var text = label.GetComponent<Text>();
            text.font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 32;
            text.alignment = TextAnchor.LowerRight;
            text.color = new Color(1f, 1f, 1f, 0.92f);
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = Application.version;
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
        /// 进入《疯狂捡快递》。
        /// </summary>
        public void OpenBusJam()
        {
            Open(BusJamScene);
        }

        /// <summary>
        /// 进入《连连看》。
        /// </summary>
        public void OpenLianLianKan()
        {
            Open(LianLianKanScene);
        }

        /// <summary>
        /// 进入《小地牢》。
        /// </summary>
        public void OpenLittleRogue()
        {
            Open(LittleRogueScene);
        }

        /// <summary>
        /// 进入《蹬墙》。
        /// </summary>
        public void OpenWallKick()
        {
            Open(WallKickScene);
        }

        /// <summary>
        /// 进入《守塔》。
        /// </summary>
        public void OpenShouTa()
        {
            Open(ShouTaScene);
        }

        /// <summary>
        /// 进入《推杆》。
        /// </summary>
        public void OpenPutt()
        {
            Open(PuttScene);
        }

        /// <summary>
        /// 进入《台球》。
        /// </summary>
        public void OpenPool()
        {
            Open(PoolScene);
        }

        /// <summary>
        /// 进入《竞速》。
        /// </summary>
        public void OpenRace()
        {
            Open(RaceScene);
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
