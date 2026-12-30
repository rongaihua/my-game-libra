//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: CanvasGroup 透明度。对照 ChatRoom 的 TweenActionUICanvasGroupAlpha
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>CanvasGroup 透明度。</summary>
    public sealed class TweenActionUICanvasGroupAlpha : TweenAction<CanvasGroup, float>
    {
        /// <summary>读 alpha。</summary>
        protected override float GetValue()
        {
            return mTarget.alpha;
        }

        /// <summary>写 alpha。</summary>
        protected override void SetValue(float value)
        {
            mTarget.alpha = value;
        }

        /// <summary>直线插值。</summary>
        protected override float LerpValue(float src, float dst, float t)
        {
            return Mathf.LerpUnclamped(src, dst, t);
        }
    }
}
