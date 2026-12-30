//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: UI 跳跃位移。直线插值上再叠一段弧
//---

using UnityEngine;

namespace MyGame
{

    /// <summary>UI 跳跃位移。</summary>
    public sealed class TweenActionUIJump : TweenAction<RectTransform, Vector2>
    {

        private float mJumpHeight;

        /// <summary>设置弧高。</summary>
        /// <param name="jumpHeight">弧顶相对直线抬起的高度。</param>
        public void SetJump(float jumpHeight)
        {
            mJumpHeight = jumpHeight;
        }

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

        /// <summary>直线插值后再按进度抬起。</summary>
        /// <param name="src">起点。</param>
        /// <param name="dst">终点。</param>
        /// <param name="t">系数。</param>
        /// <returns>带弧的位置。</returns>
        protected override Vector2 LerpValue(Vector2 src, Vector2 dst, float t)
        {
            var pos = Vector2.LerpUnclamped(src, dst, t);
            pos.y += mJumpHeight * Mathf.Sin(t * Mathf.PI);
            return pos;
        }

        /// <summary>清掉弧高。</summary>
        protected override void OnDestroy()
        {
            mJumpHeight = 0f;
            base.OnDestroy();
        }
    }
}
