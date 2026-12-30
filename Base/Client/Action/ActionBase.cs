//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 行为基类。创建、执行、每帧推进、结束回调由管理器按同一拍走
//---

using System;

namespace MyGame
{

    /// <summary>一条可执行的行为。由 <see cref="ActionMgr"/> 创建和销毁。</summary>
    public abstract class ActionBase : GameObject
    {

        private static int sNextId = 1;
        private ActionMgr mActionMgr;
        private bool mAutoDestroy;
        private float mDelay;
        private bool mWaiting;
        private float mInitElapsedTime;

        /// <summary>结束时回调。成功、失败、打断都会走到。</summary>
        public event Action OnComplete;

        /// <summary>当前状态。</summary>
        public EActionStatus Status { get; private set; }

        /// <summary>还在排队或执行。</summary>
        public bool Running => Status == EActionStatus.Pending || Status == EActionStatus.Running;

        /// <summary>排队、执行或暂停。</summary>
        public bool RunningOrPaused => Running || Status == EActionStatus.Pause;

        /// <summary>已经结束。</summary>
        public bool Complete => Status == EActionStatus.Success || Status == EActionStatus.Failure
            || Status == EActionStatus.Interrupt || Status == EActionStatus.Destroyed;

        /// <summary>失败。</summary>
        public bool Failure => Status == EActionStatus.Failure;

        /// <summary>已标记销毁。</summary>
        public bool Destroyed => Status == EActionStatus.Destroyed;

        /// <summary>本条行为的编号。销毁后为 0。</summary>
        public int InstanceId { get; private set; }

        /// <summary>标签，方便查是谁创建的。</summary>
        public string Tag { get; private set; }

        /// <summary>持续时间，秒。0 表示不按时长结束。</summary>
        protected float mDuration;

        /// <summary>持续时间的倒数。</summary>
        protected float mInvDuration;

        /// <summary>已经过的时间，秒。</summary>
        protected float mElapsedTime;

        /// <summary>持续时间是否有效。</summary>
        protected bool DurationValid => mDuration > 0.001f;

        /// <summary>设置持续时间，秒。</summary>
        /// <param name="duration">秒。</param>
        public void SetDuration(float duration)
        {
            mDuration = duration;
        }

        /// <summary>设置延迟，秒。</summary>
        /// <param name="delay">秒。</param>
        public void SetDelay(float delay)
        {
            mDelay = delay;
        }

        /// <summary>完成后是否由管理器自动销毁。</summary>
        /// <param name="autoDestroy">自动销毁时为 true。</param>
        internal void SetAutoDestroy(bool autoDestroy)
        {
            mAutoDestroy = autoDestroy;
        }

        /// <summary>挂到管理器上。从池里取出后要再调一次。</summary>
        /// <param name="mgr">行为管理器。</param>
        /// <param name="tag">标签。</param>
        /// <param name="autoDestroy">完成后自动销毁。</param>
        public void Init(ActionMgr mgr, string tag, bool autoDestroy)
        {
            mActionMgr = mgr;
            Tag = tag;
            mAutoDestroy = autoDestroy;
            InstanceId = sNextId++;
            Status = EActionStatus.None;
            OnInit();
        }

        /// <summary>排队执行。状态不是未开始时直接返回。</summary>
        public void Run()
        {
            if (Status != EActionStatus.None)
            {
                return;
            }

            if (!CheckValid())
            {
                return;
            }

            mActionMgr.RunAction(this);
        }

        /// <summary>停止并记为打断。</summary>
        public void Stop()
        {
            if (!Running && Status != EActionStatus.Pause)
            {
                return;
            }

            Status = EActionStatus.Interrupt;
            OnStop();
        }

        /// <summary>清掉结束回调。</summary>
        public void ClearOnComplete()
        {
            OnComplete = null;
        }

        /// <summary>标成等待执行。</summary>
        internal void SetPending()
        {
            Status = EActionStatus.Pending;
        }

        /// <summary>标成已销毁。</summary>
        internal virtual void SetDestroyed()
        {
            Status = EActionStatus.Destroyed;
        }

        /// <summary>完成后若未销毁，清回未开始，方便同一条再执行。</summary>
        internal void Reset()
        {
            mWaiting = false;
            mElapsedTime = 0f;
            mInitElapsedTime = 0f;
            Status = EActionStatus.None;
        }

        /// <summary>立刻开始。由管理器在取出排队项时调用。</summary>
        internal void StartImmediate()
        {
            mInvDuration = DurationValid ? 1f / mDuration : 0f;
            mElapsedTime = mInitElapsedTime;
            mInitElapsedTime = 0f;
            mWaiting = mDelay > 0f;
            if (!CheckValid() || !OnStart())
            {
                Status = EActionStatus.Failure;
                return;
            }

            if (mWaiting)
            {
                Status = EActionStatus.Running;
                return;
            }

            Status = OnExecute();
            if (Status != EActionStatus.Running)
            {
                InvokeOnComplete();
            }
        }

        /// <summary>推进一帧。</summary>
        /// <param name="dt">秒。</param>
        internal void Update(float dt)
        {
            Update(ref dt);
        }

        /// <summary>推进一帧，并把多出来的时间写回，给串行的下一条用。</summary>
        /// <param name="dt">秒。返回时是本条用剩的时间。</param>
        internal void Update(ref float dt)
        {
            if (Status != EActionStatus.Running)
            {
                return;
            }

            if (!CheckValid())
            {
                Status = EActionStatus.Failure;
                InvokeOnComplete();
                return;
            }

            mElapsedTime += dt;
            if (mWaiting)
            {
                if (mElapsedTime < mDelay)
                {
                    return;
                }

                mElapsedTime -= mDelay;
                mWaiting = false;
                dt = mElapsedTime;
                Status = OnExecute();
            }

            if (Status == EActionStatus.Running)
            {
                if (DurationValid)
                {
                    if (mElapsedTime >= mDuration)
                    {
                        OnTimeUp();
                        Status = EActionStatus.Success;
                        dt = mElapsedTime - mDuration;
                    }
                }

                if (Status == EActionStatus.Running)
                {
                    Status = OnUpdate(dt);
                }
            }

            if (Status != EActionStatus.Running)
            {
                InvokeOnComplete();
            }
        }

        /// <summary>子类初始化。</summary>
        protected virtual void OnInit()
        {
        }

        /// <summary>目标是否还有效。</summary>
        /// <returns>有效时为 true。</returns>
        protected virtual bool OnCheckValid()
        {
            return true;
        }

        /// <summary>开始。失败时返回 false。</summary>
        /// <returns>可以继续时为 true。</returns>
        protected virtual bool OnStart()
        {
            return true;
        }

        /// <summary>开始后立刻执行一拍。</summary>
        /// <returns>执行后的状态。</returns>
        protected virtual EActionStatus OnExecute()
        {
            return DurationValid ? EActionStatus.Running : EActionStatus.Success;
        }

        /// <summary>每帧推进。</summary>
        /// <param name="dt">秒。</param>
        /// <returns>推进后的状态。</returns>
        protected virtual EActionStatus OnUpdate(float dt)
        {
            return DurationValid ? EActionStatus.Running : EActionStatus.Success;
        }

        /// <summary>时长走完。</summary>
        protected virtual void OnTimeUp()
        {
        }

        /// <summary>停止或结束时。</summary>
        protected virtual void OnStop()
        {
        }

        /// <summary>销毁时清空字段。</summary>
        protected override void OnDestroy()
        {
            Stop();
            mDelay = 0f;
            mWaiting = false;
            mElapsedTime = 0f;
            mInitElapsedTime = 0f;
            mDuration = 0f;
            mInvDuration = 0f;
            mAutoDestroy = false;
            mActionMgr = null;
            ClearOnComplete();
            Tag = null;
            InstanceId = 0;
            Status = EActionStatus.None;
        }

        private bool CheckValid()
        {
            return OnCheckValid();
        }

        private void InvokeOnComplete()
        {
            OnStop();
            OnComplete?.Invoke();
            if (mAutoDestroy)
            {
                SetDestroyed();
            }
        }
    }
}
