//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 总入口右上角打开 Hometown 的音乐盒预制，给两个游戏选背景音乐
//---

using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>
    /// 窗口是 Hometown 的 ui_music_box。曲目列表用它的 ui_item_music_box。
    /// 预览走总入口的声源，关掉窗口时回到进场景时那一首。
    /// </summary>
    public sealed class HubMusicBox : MonoBehaviour
    {
        private static PropertyInfo sLabelText;

        private static void SetLabel(Component label, string value)
        {
            if (label == null)
            {
                return;
            }

            if (sLabelText == null)
            {
                sLabelText = label.GetType().GetProperty("text");
            }

            sLabelText.SetValue(label, value);
        }

        private static Component Label(Transform node)
        {
            var behaviours = node.GetComponents<MonoBehaviour>();
            for (var i = 0; i < behaviours.Length; i++)
            {
                var behaviour = behaviours[i];
                if (behaviour != null && behaviour.GetType().Name == "TextMeshProUGUI")
                {
                    return behaviour;
                }
            }

            return null;
        }

        private HubEntry mEntry;
        private UnityEngine.GameObject mWindow;
        private RectTransform mContent;
        private RawImage mAlbum;
        private ButtonEx[] mTabs;
        private Row[] mRows;
        private int mTab;
        private int mPlaying;

        /// <summary>
        /// 右上角按钮和音乐盒都挂在这次进的总入口上，换场景一起拆掉。
        /// </summary>
        public static void Create(HubEntry entry, Transform canvas)
        {
            var host = new UnityEngine.GameObject("HubMusicBox");
            host.transform.SetParent(entry.transform, false);
            var box = host.AddComponent<HubMusicBox>();
            box.mEntry = entry;
            box.Build(canvas);
        }

        private static UnityEngine.GameObject LoadPrefab(string path)
        {
            if (!G.IsReady && !G.Init())
            {
                return null;
            }

            if (G.ResMgr == null)
            {
                return null;
            }

            var handle = G.ResMgr.Load(path);
            var prefab = handle == null ? null : handle.Asset as UnityEngine.GameObject;
            G.ResMgr.Release(handle);
            return prefab;
        }

        private void Build(Transform canvas)
        {
            var windowPrefab = LoadPrefab(ResMgr.PackageRoot + "Res/Hub/ui_music_box.prefab");
            var itemPrefab = LoadPrefab(ResMgr.PackageRoot + "Res/Hub/ui_item_music_box.prefab");
            if (windowPrefab == null || itemPrefab == null)
            {
                Debug.LogError("音乐盒预制没读到");
                return;
            }

            mWindow = Instantiate(windowPrefab, transform);
            var windowCanvas = mWindow.GetComponent<Canvas>();
            if (windowCanvas != null)
            {
                windowCanvas.sortingOrder = 100;
            }

            var scaler = mWindow.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var rule = Find(mWindow.transform, "btn_rule");
            if (rule != null)
            {
                rule.gameObject.SetActive(false);
            }

            HideNamed(mWindow.transform, "img_red_dot");

            mAlbum = Find(mWindow.transform, "img_album").GetComponent<RawImage>();
            mAlbum.gameObject.SetActive(false);

            mContent = (RectTransform)Find(mWindow.transform, "Content");
            var fitter = mContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            Find(mWindow.transform, "btn_close").GetComponent<Button>().onClick.AddListener(Close);

            mTabs = new ButtonEx[2];
            mTabs[0] = Find(mWindow.transform, "btn_island").GetComponent<ButtonEx>();
            mTabs[1] = Find(mWindow.transform, "btn_hot_spring").GetComponent<ButtonEx>();
            for (var i = 0; i < mTabs.Length; i++)
            {
                var click = mTabs[i].gameObject.AddComponent<HubMusicClick>();
                click.Box = this;
                click.Tab = i;
                mTabs[i].GetComponent<Button>().onClick.AddListener(click.Click);
            }

            mRows = new Row[HubBgm.Count];
            for (var i = 0; i < mRows.Length; i++)
            {
                var song = HubBgm.Get(i);
                var item = Instantiate(itemPrefab, mContent);
                item.name = song.Name;
                var row = new Row();
                row.Id = song.Id;
                var play = Find(item.transform, "btn_play");
                var set = Find(item.transform, "btn_set_bgm");
                row.Green = Find(item.transform, "img_bg_green").gameObject;
                row.Play = Find(item.transform, "img_play").gameObject;
                row.Playing = Find(item.transform, "img_playing").gameObject;
                row.SetButton = set.GetComponent<Button>();
                row.SetLabel = Label(Find(item.transform, "txt_set_bgm"));
                SetLabel(Label(Find(item.transform, "txt_name")), song.Name);
                SetLabel(Label(Find(item.transform, "txt_duration")), HubBgm.Duration);
                var cover = Find(item.transform, "img_album").GetComponent<RawImage>();
                row.Cover = cover;

                var playClick = play.gameObject.AddComponent<HubMusicClick>();
                playClick.Box = this;
                playClick.SongId = song.Id;
                play.GetComponent<Button>().onClick.AddListener(playClick.Click);

                var setClick = set.gameObject.AddComponent<HubMusicClick>();
                setClick.Box = this;
                setClick.SongId = song.Id;
                setClick.SetBgm = true;
                row.SetButton.onClick.AddListener(setClick.Click);
                mRows[i] = row;
            }

            var title = Find(mWindow.transform, "img_title").GetComponent<Image>();
            CreateButton(canvas, title.sprite);
            ApplyTabs();
            RefreshRows();
            mWindow.SetActive(false);
        }

        private void CreateButton(Transform canvas, Sprite sprite)
        {
            var go = new UnityEngine.GameObject("MusicBox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(canvas, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-28f, -28f);
            rect.sizeDelta = new Vector2(150f, 150f);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            go.GetComponent<Button>().onClick.AddListener(Open);
        }

        private void Open()
        {
            if (mWindow == null)
            {
                return;
            }

            mWindow.SetActive(true);
            ApplyTabs();
            RefreshRows();
            LayoutRebuilder.ForceRebuildLayoutImmediate(mContent);
        }

        internal void Close()
        {
            if (mPlaying != 0)
            {
                mPlaying = 0;
                mEntry.RestoreScene();
                RefreshAlbum();
                RefreshRows();
            }

            if (mWindow != null)
            {
                mWindow.SetActive(false);
            }
        }

        internal void SelectTab(int index)
        {
            if (mTab == index)
            {
                return;
            }

            mTab = index;
            if (mPlaying != 0)
            {
                mPlaying = 0;
                mEntry.RestoreScene();
                RefreshAlbum();
            }

            ApplyTabs();
            RefreshRows();
        }

        internal void OnPlay(int id)
        {
            if (mPlaying == id)
            {
                mPlaying = 0;
                mEntry.RestoreScene();
            }
            else
            {
                mPlaying = id;
                mEntry.PlayClip(HubBgm.Load(id));
            }

            RefreshAlbum();
            RefreshRows();
        }

        internal void OnSet(int id)
        {
            var game = mTab == 0 ? HubBgm.Game.SeeWho : HubBgm.Game.TiaoZhan;
            HubBgm.Save(game, id);
            if (mPlaying != id)
            {
                mPlaying = id;
                mEntry.PlayClip(HubBgm.Load(id));
                RefreshAlbum();
            }

            RefreshRows();
        }

        private void ApplyTabs()
        {
            for (var i = 0; i < mTabs.Length; i++)
            {
                var on = i == mTab;
                var tab = mTabs[i];
                if (tab.Show != null)
                {
                    tab.Show.SetActive(on);
                }

                if (tab.Hide != null)
                {
                    tab.Hide.SetActive(!on);
                }
            }
        }

        private void RefreshRows()
        {
            var game = mTab == 0 ? HubBgm.Game.SeeWho : HubBgm.Game.TiaoZhan;
            var selected = HubBgm.Selected(game);
            for (var i = 0; i < mRows.Length; i++)
            {
                var row = mRows[i];
                var playing = row.Id == mPlaying;
                var chosen = row.Id == selected;
                row.Green.SetActive(playing);
                row.Play.SetActive(!playing);
                row.Playing.SetActive(playing);
                SetLabel(row.SetLabel, chosen ? "已设为BGM" : "设为BGM");
                row.SetButton.interactable = !chosen;
                if (mWindow != null && mWindow.activeSelf && row.Cover != null && row.Cover.texture == null)
                {
                    row.Cover.texture = HubBgm.Cover(row.Id);
                }
            }
        }

        private void RefreshAlbum()
        {
            var playing = mPlaying > 0;
            mAlbum.gameObject.SetActive(playing);
            if (playing)
            {
                mAlbum.texture = HubBgm.Cover(mPlaying);
            }
        }

        private static void HideNamed(Transform root, string name)
        {
            if (root.name == name)
            {
                root.gameObject.SetActive(false);
            }

            for (var i = 0; i < root.childCount; i++)
            {
                HideNamed(root.GetChild(i), name);
            }
        }

        private static Transform Find(Transform root, string name)
        {
            if (root.name == name)
            {
                return root;
            }

            for (var i = 0; i < root.childCount; i++)
            {
                var found = Find(root.GetChild(i), name);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private sealed class Row
        {
            public int Id;
            public UnityEngine.GameObject Green;
            public UnityEngine.GameObject Play;
            public UnityEngine.GameObject Playing;
            public Component SetLabel;
            public Button SetButton;
            public RawImage Cover;
        }
    }

    /// <summary>
    /// 列表和页签的点击。挂在按钮上，避免循环里闭包抓错下标。
    /// </summary>
    public sealed class HubMusicClick : MonoBehaviour
    {
        public HubMusicBox Box;
        public int SongId;
        public int Tab = -1;
        public bool SetBgm;

        public void Click()
        {
            if (Tab >= 0)
            {
                Box.SelectTab(Tab);
                return;
            }

            if (SetBgm)
            {
                Box.OnSet(SongId);
            }
            else
            {
                Box.OnPlay(SongId);
            }
        }
    }
}
