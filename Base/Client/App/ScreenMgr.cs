//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 屏幕管理器。对照 ChatRoom 的 ScreenMgr，记下宽高、横竖和安全区
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>屏幕尺寸或安全区变了。</summary>
    public struct ScreenChanged
    {
        /// <summary>宽。</summary>
        public int Width;

        /// <summary>高。</summary>
        public int Height;

        /// <summary>当前是否竖屏。</summary>
        public bool Portrait;

        /// <summary>安全区，屏幕像素。</summary>
        public Rect SafeArea;
    }

    /// <summary>屏幕管理器。每帧看宽高和安全区，变了就发 <see cref="ScreenChanged"/>。</summary>
    public sealed class ScreenMgr : Module
    {
        /// <summary>屏幕宽度。</summary>
        public int ScreenWidth { get; private set; }

        /// <summary>屏幕高度。</summary>
        public int ScreenHeight { get; private set; }

        /// <summary>当前是否竖屏。按实际宽高算。</summary>
        public bool ScreenPortrait { get; private set; }

        /// <summary>安全区。</summary>
        public Rect SafeArea { get; private set; }

        /// <summary>记下当前屏幕。</summary>
        protected override bool OnInit()
        {
            Capture();
            return true;
        }

        /// <summary>宽高或安全区变了就更新并发事件。</summary>
        protected override void OnUpdate(int deltaMs)
        {
            var width = Screen.width;
            var height = Screen.height;
            var safe = Screen.safeArea;
            if (width == ScreenWidth && height == ScreenHeight && safe == SafeArea)
            {
                return;
            }

            Capture();
            if (App.Events != null)
            {
                App.Events.Emit(new ScreenChanged
                {
                    Width = ScreenWidth,
                    Height = ScreenHeight,
                    Portrait = ScreenPortrait,
                    SafeArea = SafeArea
                });
            }
        }

        /// <summary>清掉记下的尺寸。</summary>
        protected override void OnDestroy()
        {
            ScreenWidth = 0;
            ScreenHeight = 0;
            ScreenPortrait = false;
            SafeArea = default;
        }

        private void Capture()
        {
            ScreenWidth = Screen.width;
            ScreenHeight = Screen.height;
            ScreenPortrait = ScreenWidth > 0 && ScreenHeight > 0 && ScreenWidth < ScreenHeight;
            SafeArea = Screen.safeArea;
        }
    }
}
