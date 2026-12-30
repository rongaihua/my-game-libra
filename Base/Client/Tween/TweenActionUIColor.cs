//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: UI 颜色。对照 ChatRoom 的 TweenActionUIColor，只插 RGB，保留原来的 alpha
//---

using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>UI 颜色。</summary>
    public sealed class TweenActionUIColor : TweenAction<Graphic, Color>
    {
        /// <summary>读颜色。</summary>
        protected override Color GetValue()
        {
            return mTarget.color;
        }

        /// <summary>写 RGB，alpha 不动。</summary>
        protected override void SetValue(Color value)
        {
            var color = mTarget.color;
            mTarget.color = new Color(value.r, value.g, value.b, color.a);
        }

        /// <summary>颜色插值。</summary>
        protected override Color LerpValue(Color src, Color dst, float t)
        {
            return Color.LerpUnclamped(src, dst, t);
        }
    }
}
