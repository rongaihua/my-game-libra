//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 世界坐标位移。对照 ChatRoom 的 TweenMove
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>Transform 位移。</summary>
    public sealed class TweenActionMove : TweenAction<Transform, Vector3>
    {
        /// <summary>读世界坐标。</summary>
        protected override Vector3 GetValue()
        {
            return mTarget.position;
        }

        /// <summary>写世界坐标。</summary>
        protected override void SetValue(Vector3 value)
        {
            mTarget.position = value;
        }

        /// <summary>直线插值。</summary>
        protected override Vector3 LerpValue(Vector3 src, Vector3 dst, float t)
        {
            return Vector3.LerpUnclamped(src, dst, t);
        }
    }
}
