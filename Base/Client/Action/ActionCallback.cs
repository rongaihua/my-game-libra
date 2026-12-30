//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 行为 - 回调。对照 ChatRoom 的 ActionCallback
//---

using System;

namespace MyGame
{
    /// <summary>执行时调一次回调。</summary>
    public sealed class ActionCallback : ActionBase
    {
        private Action mTarget;

        /// <summary>设置回调。</summary>
        public void SetTarget(Action target)
        {
            mTarget = target;
        }

        /// <summary>清掉回调。</summary>
        protected override void OnDestroy()
        {
            mTarget = null;
            base.OnDestroy();
        }

        /// <summary>立刻执行。</summary>
        protected override EActionStatus OnExecute()
        {
            mTarget?.Invoke();
            return EActionStatus.Success;
        }
    }

    /// <summary>带一个参数的回调。</summary>
    public sealed class ActionCallback<T> : ActionBase
    {
        private Action<T> mTarget;

        /// <summary>回调参数。</summary>
        public T Arg;

        /// <summary>设置回调。</summary>
        public void SetTarget(Action<T> target)
        {
            mTarget = target;
        }

        /// <summary>清掉回调和参数。</summary>
        protected override void OnDestroy()
        {
            mTarget = null;
            Arg = default;
            base.OnDestroy();
        }

        /// <summary>立刻执行。</summary>
        protected override EActionStatus OnExecute()
        {
            mTarget?.Invoke(Arg);
            return EActionStatus.Success;
        }
    }
}
