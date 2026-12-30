//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: UI 透明度。对照 ChatRoom 的 TweenActionUIAlpha
//---

using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>UI 透明度。</summary>
    public sealed class TweenActionUIAlpha : TweenAction<Graphic, float>
    {
        /// <summary>读颜色 alpha。</summary>
        protected override float GetValue()
        {
            return mTarget.color.a;
        }

        /// <summary>写颜色 alpha。</summary>
        protected override void SetValue(float value)
        {
            var color = mTarget.color;
            color.a = value;
            mTarget.color = color;
        }

        /// <summary>直线插值。</summary>
        protected override float LerpValue(float src, float dst, float t)
        {
            return Mathf.LerpUnclamped(src, dst, t);
        }
    }
}
