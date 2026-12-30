//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 缩放。改 localScale
//---

using UnityEngine;

namespace MyGame
{

    /// <summary>缩放。</summary>
    public sealed class TweenActionScale : TweenAction<Transform, Vector3>
    {

        /// <summary>读本地缩放。</summary>
        /// <returns>本地缩放。</returns>
        protected override Vector3 GetValue()
        {
            return mTarget.localScale;
        }

        /// <summary>写本地缩放。</summary>
        /// <param name="value">本地缩放。</param>
        protected override void SetValue(Vector3 value)
        {
            mTarget.localScale = value;
        }

        /// <summary>缩放插值。</summary>
        /// <param name="src">起点。</param>
        /// <param name="dst">终点。</param>
        /// <param name="t">系数。</param>
        /// <returns>插值缩放。</returns>
        protected override Vector3 LerpValue(Vector3 src, Vector3 dst, float t)
        {
            return Vector3.LerpUnclamped(src, dst, t);
        }
    }
}
