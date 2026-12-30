//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-11
// Desc: 总入口：点按钮按场景名加载对应游戏。总入口始终竖屏，游戏按自己的方向锁，右下角显示版本号
//---

using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>
    /// 挂在总入口场景。进来锁竖屏，随机播一首，右上角可以给两个游戏选背景音乐，右下角写版本号。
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

        public const string TownScene = "entry_Town";

        public const string ZaoYuScene = "entry_ZaoYu";

        public const string DanMuScene = "entry_DanMu";

        public const string DouDiZhuScene = "entry_DouDiZhu";

        public const string MaJiangScene = "entry_MaJiang";

        public const string WanBuGuoScene = "entry_WanBuGuo";

        public const string LaoHuoGuoScene = "entry_LaoHuoGuo";

        private const int kPortraitWidth = 1080;

        private const int kPortraitHeight = 1920;

        private const int kLandscapeWidth = 1920;

        private const int kLandscapeHeight = 1080;

        private const string kEditorSizeName = "方向";

        private const int kSettleFrames = 4;

        /// <summary>红线距画布顶的距离。按钮只在这条线下面滚动。</summary>
        private const float kListTop = 1240f;

        /// <summary>列表底边留一点，避免最后一颗贴死屏幕底。</summary>
        private const float kListBottom = 24f;

        private const float kListGap = 12f;

        private const float kListPad = 20f;

        private static bool sHolding;

        private static int sSavedWidth;

        private static int sSavedHeight;

        private static FullScreenMode sSavedMode;

        private static ScreenOrientation sTarget = ScreenOrientation.Portrait;

        private static int sWidth;

        private static int sHeight;

        private static int sFramesLeft;

        private static OrientationKeep sKeep;

        private static System.Reflection.MethodInfo sEditorResolution;

        private static bool sEditorMissing;

        private static readonly object[] sEditorArgs = { (uint)0, (uint)0, kEditorSizeName };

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
        /// 竖屏游戏打开时锁成竖屏。编辑器和电脑上同时把窗口改成 1080×1920。
        /// </summary>
        public static void UsePortrait()
        {
            Begin(ScreenOrientation.Portrait, kPortraitWidth, kPortraitHeight);
        }

        /// <summary>
        /// 横屏游戏打开时锁成横屏。编辑器和电脑上同时把窗口改成 1920×1080。
        /// </summary>
        public static void UseLandscape()
        {
            Begin(ScreenOrientation.LandscapeLeft, kLandscapeWidth, kLandscapeHeight);
        }

        /// <summary>
        /// 同一帧只写死方向时，手机正横着会丢掉这次切换。先放开，后面几帧再锁，并改窗口。
        /// </summary>
        private static void Begin(ScreenOrientation orientation, int width, int height)
        {
            RememberWindow();
            sTarget = orientation;
            sWidth = width;
            sHeight = height;
            ApplyLockedFlags(orientation);
            ApplyWindow(width, height, sSavedMode);
            // 已经是目标方向就别先放开，否则会闪一下。还不是的话，同一帧写死会被丢掉，下一帧再锁。
            Screen.orientation = Screen.orientation == orientation
                ? orientation
                : ScreenOrientation.AutoRotation;
            sFramesLeft = kSettleFrames;
            Arm();
        }

        private static void Tick()
        {
            if (sFramesLeft <= 0)
            {
                return;
            }

            sFramesLeft--;
            ApplyLockedFlags(sTarget);
            Screen.orientation = sTarget;
            ApplyWindow(sWidth, sHeight, sSavedMode);
        }

        private static void RememberWindow()
        {
            if (sHolding || Application.isMobilePlatform)
            {
                return;
            }

            sSavedWidth = Mathf.Max(1, Screen.width);
            sSavedHeight = Mathf.Max(1, Screen.height);
            sSavedMode = Screen.fullScreenMode;
            sHolding = true;
        }

        private static void ApplyLockedFlags(ScreenOrientation orientation)
        {
            Screen.autorotateToPortrait = orientation == ScreenOrientation.Portrait;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = orientation == ScreenOrientation.LandscapeLeft;
            Screen.autorotateToLandscapeRight = false;
        }

        private static void ApplyWindow(int width, int height, FullScreenMode mode)
        {
            if (Application.isMobilePlatform || width < 1 || height < 1)
            {
                return;
            }

            if (Application.isEditor)
            {
                ApplyEditor(width, height);
                if (Screen.width != width || Screen.height != height)
                {
                    Screen.SetResolution(width, height, FullScreenMode.Windowed);
                }

                return;
            }

            if (Screen.width == width && Screen.height == height && Screen.fullScreenMode == mode)
            {
                return;
            }

            Screen.SetResolution(width, height, mode);
        }

        /// <summary>
        /// 总入口画布按竖屏 1080×1920。方向由 UsePortrait 锁住。
        /// </summary>
        private static void FitHubCanvas(UnityEngine.GameObject canvas)
        {
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler == null)
            {
                return;
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(kPortraitWidth, kPortraitHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        }

        private static void ApplyEditor(int width, int height)
        {
            if (sEditorMissing)
            {
                return;
            }

            if (sEditorResolution == null)
            {
                var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
                for (var i = 0; i < assemblies.Length; i++)
                {
                    var type = assemblies[i].GetType("UnityEditor.PlayModeWindow");
                    if (type == null)
                    {
                        continue;
                    }

                    sEditorResolution = type.GetMethod(
                        "SetCustomRenderingResolution",
                        System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    break;
                }

                if (sEditorResolution == null)
                {
                    sEditorMissing = true;
                    return;
                }
            }

            sEditorArgs[0] = (uint)width;
            sEditorArgs[1] = (uint)height;
            try
            {
                sEditorResolution.Invoke(null, sEditorArgs);
            }
            catch (System.Exception)
            {
                sEditorResolution = null;
                sEditorMissing = true;
            }
        }

        private static void Arm()
        {
            if (sKeep == null)
            {
                var go = new UnityEngine.GameObject("Orientation");
                go.hideFlags = HideFlags.HideInHierarchy;
                UnityEngine.Object.DontDestroyOnLoad(go);
                sKeep = go.AddComponent<OrientationKeep>();
            }

            sKeep.enabled = true;
        }

        /// <summary>
        /// 方向要隔一帧才锁得住。挂在不随场景拆掉的物体上，锁完就停。
        /// </summary>
        private sealed class OrientationKeep : MonoBehaviour
        {
            private void Update()
            {
                Tick();
                if (sFramesLeft <= 0)
                {
                    enabled = false;
                }
            }

            private void OnDestroy()
            {
                if (sKeep != this)
                {
                    return;
                }

                sKeep = null;
                if (!sHolding)
                {
                    return;
                }

                var width = sSavedWidth;
                var height = sSavedHeight;
                var mode = sSavedMode;
                sHolding = false;
                sFramesLeft = 0;
                ApplyWindow(width, height, mode);
            }
        }

        /// <summary>
        /// 进场景锁竖屏，按钮收进红线下面滚动，再随机播一首。声源挂在这个物体上，换场景时一起拆掉。
        /// </summary>
        private void Awake()
        {
            UsePortrait();
            if (!G.IsReady)
            {
                G.Init();
            }

            mSource = gameObject.AddComponent<AudioSource>();
            mSource.playOnAwake = false;
            mSource.loop = true;
            mSource.spatialBlend = 0f;
            mSceneClip = HubBgm.RandomClip();
            PlayClip(mSceneClip);

            var canvas = UnityEngine.GameObject.Find("EntryCanvas");
            if (canvas != null)
            {
                FitHubCanvas(canvas);
                FitGameList(canvas.transform);
                ShowVersion(canvas.transform);
                HubMusicBox.Create(this, canvas.transform);
            }
        }

        /// <summary>总入口也要推进资源缓存的空闲淘汰。</summary>
        private void Update()
        {
            if (G.IsReady)
            {
                G.App.Update(Mathf.RoundToInt(Time.deltaTime * 1000f));
            }
        }

        /// <summary>
        /// 去掉标题和「点一个开始」。场景里的游戏按钮收进红线以下的滚动区。
        /// 列表挂在入口画布上，换场景一起拆掉。音乐盒和版本号仍留在画布上，不进滚动。
        /// </summary>
        private static void FitGameList(Transform canvas)
        {
            var title = canvas.Find("Title");
            if (title != null)
            {
                title.gameObject.SetActive(false);
            }

            var subtitle = canvas.Find("Subtitle");
            if (subtitle != null)
            {
                subtitle.gameObject.SetActive(false);
            }

            if (canvas.Find("GameList") != null)
            {
                return;
            }

            var childCount = canvas.childCount;
            var count = 0;
            for (var i = 0; i < childCount; i++)
            {
                if (canvas.GetChild(i).GetComponent<Button>() != null)
                {
                    count++;
                }
            }

            if (count == 0)
            {
                return;
            }

            var buttons = new RectTransform[count];
            var index = 0;
            for (var i = 0; i < childCount; i++)
            {
                var child = canvas.GetChild(i);
                if (child.GetComponent<Button>() == null)
                {
                    continue;
                }

                buttons[index] = (RectTransform)child;
                index++;
            }

            var listGo = new UnityEngine.GameObject("GameList", typeof(RectTransform), typeof(ScrollRect));
            listGo.transform.SetParent(canvas, false);
            var list = (RectTransform)listGo.transform;
            list.anchorMin = Vector2.zero;
            list.anchorMax = Vector2.one;
            list.offsetMin = new Vector2(0f, kListBottom);
            list.offsetMax = new Vector2(0f, -kListTop);

            var viewGo = new UnityEngine.GameObject(
                "Viewport", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(RectMask2D));
            viewGo.transform.SetParent(list, false);
            var view = (RectTransform)viewGo.transform;
            view.anchorMin = Vector2.zero;
            view.anchorMax = Vector2.one;
            view.offsetMin = Vector2.zero;
            view.offsetMax = Vector2.zero;
            var viewImage = viewGo.GetComponent<Image>();
            viewImage.color = new Color(1f, 1f, 1f, 0f);
            viewImage.raycastTarget = true;

            var contentGo = new UnityEngine.GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(view, false);
            var content = (RectTransform)contentGo.transform;
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;

            var cursor = kListPad;
            for (var i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                var width = button.sizeDelta.x;
                var height = button.sizeDelta.y;
                button.SetParent(content, false);
                button.anchorMin = new Vector2(0.5f, 1f);
                button.anchorMax = new Vector2(0.5f, 1f);
                button.pivot = new Vector2(0.5f, 1f);
                button.sizeDelta = new Vector2(width, height);
                button.anchoredPosition = new Vector2(0f, -cursor);
                cursor += height + kListGap;
            }

            content.sizeDelta = new Vector2(0f, cursor - kListGap + kListPad);

            var scroll = listGo.GetComponent<ScrollRect>();
            scroll.viewport = view;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.scrollSensitivity = 40f;
            Canvas.ForceUpdateCanvases();
            scroll.verticalNormalizedPosition = 1f;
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
        /// 进入《经营》。
        /// </summary>
        public void OpenTown()
        {
            Open(TownScene);
        }

        /// <summary>
        /// 进入《遭遇》。
        /// </summary>
        public void OpenZaoYu()
        {
            Open(ZaoYuScene);
        }

        /// <summary>
        /// 进入《弹幕》。
        /// </summary>
        public void OpenDanMu()
        {
            Open(DanMuScene);
        }

        /// <summary>
        /// 进入《斗地主》。
        /// </summary>
        public void OpenDouDiZhu()
        {
            Open(DouDiZhuScene);
        }

        /// <summary>
        /// 进入《大众麻将》。
        /// </summary>
        public void OpenMaJiang()
        {
            Open(MaJiangScene);
        }

        /// <summary>
        /// 进入《玩不过你啊》。
        /// </summary>
        public void OpenWanBuGuo()
        {
            Open(WanBuGuoScene);
        }

        /// <summary>
        /// 进入《捞火锅啊》。
        /// </summary>
        public void OpenLaoHuoGuo()
        {
            Open(LaoHuoGuoScene);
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

            if (sceneName == HubScene)
            {
                UsePortrait();
            }
            else if (sceneName == LianLianKanScene
                || sceneName == LittleRogueScene
                || sceneName == PoolScene
                || sceneName == RaceScene
                || sceneName == TownScene
                || sceneName == ZaoYuScene
                || sceneName == DouDiZhuScene
                || sceneName == MaJiangScene)
            {
                UseLandscape();
            }
            else
            {
                UsePortrait();
            }

            SceneManager.LoadScene(sceneName, LoadSceneMode.Single);
        }
    }
}
