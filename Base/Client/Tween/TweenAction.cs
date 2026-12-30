//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 按时长把目标从起点插到终点
//---

using UnityEngine;

namespace MyGame
{

    /// <summary>插值行为。</summary>
    /// <typeparam name="TTarget">目标类型。</typeparam>
    /// <typeparam name="TValue">插值类型。</typeparam>
    public abstract class TweenAction<TTarget, TValue> : ActionBase where TTarget : class
    {

        /// <summary>目标。</summary>
        protected TTarget mTarget;

        /// <summary>缓动。</summary>
        protected EEaseType mEaseType;

        /// <summary>起点。</summary>
        protected TValue mSrcValue;

        /// <summary>终点。</summary>
        protected TValue mDstValue;

        private bool mIsFrom;
        private bool mGetValueOnStart;

        /// <summary>设置目标。</summary>
        /// <param name="target">目标。</param>
        public void SetTarget(TTarget target)
        {
            mTarget = target;
        }

        /// <summary>从当前值插到终点。</summary>
        /// <param name="dstValue">终点。</param>
        /// <param name="easeType">缓动。</param>
        /// <param name="duration">秒。</param>
        public void To(TValue dstValue, EEaseType easeType, float duration)
        {
            mSrcValue = GetValue();
            mDstValue = dstValue;
            mEaseType = easeType;
            mDuration = duration;
            mIsFrom = false;
            mGetValueOnStart = true;
        }

        /// <summary>从指定起点插到指定终点。</summary>
        /// <param name="srcValue">起点。</param>
        /// <param name="dstValue">终点。</param>
        /// <param name="easeType">缓动。</param>
        /// <param name="duration">秒。</param>
        public void FromTo(TValue srcValue, TValue dstValue, EEaseType easeType, float duration)
        {
            mSrcValue = srcValue;
            mDstValue = dstValue;
            mEaseType = easeType;
            mDuration = duration;
            mGetValueOnStart = false;
        }

        /// <summary>目标无效时失败。</summary>
        /// <returns>目标还在时为 true。</returns>
        protected override bool OnCheckValid()
        {
            return CheckTarget();
        }

        /// <summary>开始时落到起点。</summary>
        /// <returns>目标和时长都有效时为 true。</returns>
        protected override bool OnStart()
        {
            if (!CheckTarget())
            {
                return false;
            }

            if (mDuration < 0.0001f)
            {
                Logger.Error("Tween duration is " + mDuration);
                return false;
            }

            if (mGetValueOnStart)
            {
                if (mIsFrom)
                {
                    mDstValue = GetValue();
                }
                else
                {
                    mSrcValue = GetValue();
                }

                mGetValueOnStart = false;
            }

            SetValue(mSrcValue);
            return true;
        }

        /// <summary>时长走完时落到终点。</summary>
        protected override void OnTimeUp()
        {
            LerpValue(1f);
        }

        /// <summary>按已过时间插值。</summary>
        /// <param name="dt">秒。</param>
        /// <returns>继续跑。</returns>
        protected override EActionStatus OnUpdate(float dt)
        {
            if (mTarget == null)
            {
                return EActionStatus.Failure;
            }

            LerpValue(mElapsedTime * mInvDuration);
            return EActionStatus.Running;
        }

        /// <summary>读当前值。</summary>
        /// <returns>当前值。</returns>
        protected abstract TValue GetValue();

        /// <summary>写当前值。</summary>
        /// <param name="value">值。</param>
        protected abstract void SetValue(TValue value);

        /// <summary>在起点和终点之间插值。</summary>
        /// <param name="src">起点。</param>
        /// <param name="dst">终点。</param>
        /// <param name="t">系数。</param>
        /// <returns>插值结果。</returns>
        protected abstract TValue LerpValue(TValue src, TValue dst, float t);

        /// <summary>清空目标和插值。</summary>
        protected override void OnDestroy()
        {
            mTarget = null;
            mEaseType = EEaseType.Linear;
            mSrcValue = default;
            mDstValue = default;
            mIsFrom = false;
            mGetValueOnStart = false;
            base.OnDestroy();
        }

        private bool CheckTarget()
        {
            if (mTarget == null)
            {
                Logger.Error("Tween target is null");
                return false;
            }

            if (mTarget is Object obj && !obj)
            {
                Logger.Error("Tween target is destroyed");
                return false;
            }

            return true;
        }

        private void LerpValue(float t)
        {
            t = EaseHelper.Evaluate(mEaseType, t);
            SetValue(LerpValue(mSrcValue, mDstValue, t));
        }
    }
}
