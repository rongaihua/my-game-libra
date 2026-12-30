//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: UI 位移。改 anchoredPosition
//---

using UnityEngine;

namespace MyGame
{

    /// <summary>UI 位移。</summary>
    public sealed class TweenActionUIMove : TweenAction<RectTransform, Vector2>
    {

        /// <summary>读锚点位置。</summary>
        /// <returns>锚点位置。</returns>
        protected override Vector2 GetValue()
        {
            return mTarget.anchoredPosition;
        }

        /// <summary>写锚点位置。</summary>
        /// <param name="value">锚点位置。</param>
        protected override void SetValue(Vector2 value)
        {
            mTarget.anchoredPosition = value;
        }

        /// <summary>直线插值。</summary>
        /// <param name="src">起点。</param>
        /// <param name="dst">终点。</param>
        /// <param name="t">系数。</param>
        /// <returns>插值位置。</returns>
        protected override Vector2 LerpValue(Vector2 src, Vector2 dst, float t)
        {
            return Vector2.LerpUnclamped(src, dst, t);
        }
    }
}
