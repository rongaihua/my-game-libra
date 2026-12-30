//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 行为 - 激活对象。对照 ChatRoom 的 ActionSetActive
//---

namespace MyGame
{
    /// <summary>执行时开关一个物体。</summary>
    public sealed class ActionSetActive : ActionBase
    {
        private UnityEngine.GameObject mTarget;
        private bool mActive;

        /// <summary>设置目标。</summary>
        public void SetTarget(UnityEngine.GameObject target)
        {
            mTarget = target;
        }

        /// <summary>设置是否激活。</summary>
        public void SetParams(bool active)
        {
            mActive = active;
        }

        /// <summary>清掉目标。</summary>
        protected override void OnDestroy()
        {
            mTarget = null;
            mActive = false;
            base.OnDestroy();
        }

        /// <summary>目标还在就开关。</summary>
        protected override EActionStatus OnExecute()
        {
            if (mTarget == null)
            {
                return EActionStatus.Failure;
            }

            mTarget.SetActive(mActive);
            return EActionStatus.Success;
        }
    }
}
