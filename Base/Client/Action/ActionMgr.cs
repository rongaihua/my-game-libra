//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 行为管理器。创建、排队、每帧推进、完成后归还对象池
//---

using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{

    /// <summary>行为管理器。入口每帧推进 <see cref="App"/> 时更新。</summary>
    public sealed class ActionMgr : Module
    {

        private readonly Dictionary<int, ActionBase> mActions = new Dictionary<int, ActionBase>();
        private readonly List<ActionBase> mRunning = new List<ActionBase>();
        private readonly Queue<ActionBase> mPending = new Queue<ActionBase>();
        private readonly Queue<ActionBase> mComplete = new Queue<ActionBase>();
        private bool mDestroying;

        /// <summary>创建一条行为。对象从池里取。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="autoDestroy">完成后自动销毁。</param>
        /// <returns>可配置后执行的行为。</returns>
        public T CreateAction<T>(bool autoDestroy = false) where T : ActionBase, new()
        {
            return CreateAction<T>("Unknown", autoDestroy);
        }

        /// <summary>创建一条带标签的行为。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="tag">标签。</param>
        /// <param name="autoDestroy">完成后自动销毁。</param>
        /// <returns>可配置后执行的行为。</returns>
        public T CreateAction<T>(string tag, bool autoDestroy = false) where T : ActionBase, new()
        {
            var act = App.Objects.Create<T>();
            act.Init(this, tag, autoDestroy);
            mActions.Add(act.InstanceId, act);
            return act;
        }

        /// <summary>销毁一条行为，并把引用清空。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="act">行为。销毁后为空。</param>
        public void DestroyAction<T>(ref T act) where T : ActionBase
        {
            DestroyAction(act);
            act = null;
        }

        /// <summary>销毁一条行为。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="act">行为。</param>
        public void DestroyAction<T>(T act) where T : ActionBase
        {
            if (act == null || act.InstanceId == 0)
            {
                return;
            }

            if (act.Status == EActionStatus.None && !mDestroying)
            {
                mActions.Remove(act.InstanceId);
                App.Objects.Release(act);
                return;
            }

            act.SetDestroyed();
        }

        /// <summary>立刻从字典里拿掉并归还。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="act">行为。</param>
        internal void DestroyActionImmediate<T>(T act) where T : ActionBase
        {
            if (act == null || act.InstanceId == 0)
            {
                return;
            }

            if (mDestroying)
            {
                act.SetDestroyed();
                return;
            }

            mActions.Remove(act.InstanceId);
            App.Objects.Release(act);
        }

        /// <summary>销毁列表里的行为并清空列表。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="actions">行为列表。</param>
        public void DestroyActions<T>(List<T> actions) where T : ActionBase
        {
            for (var i = 0; i < actions.Count; i++)
            {
                DestroyAction(actions[i]);
            }

            actions.Clear();
        }

        /// <summary>立刻销毁列表里的行为并清空列表。</summary>
        /// <typeparam name="T">行为类型。</typeparam>
        /// <param name="actions">行为列表。</param>
        internal void DestroyActionsImmediate<T>(List<T> actions) where T : ActionBase
        {
            for (var i = 0; i < actions.Count; i++)
            {
                DestroyActionImmediate(actions[i]);
            }

            actions.Clear();
        }

        /// <summary>把行为放进本帧待执行队列。</summary>
        /// <param name="act">行为。</param>
        internal void RunAction(ActionBase act)
        {
            if (act == null)
            {
                Logger.Error("StartAction: Null action");
                return;
            }

            if (act.InstanceId == 0)
            {
                Logger.Error("Action has destroyed");
                return;
            }

            if (act.Status != EActionStatus.None)
            {
                Logger.Error("Action status is " + act.Status);
                return;
            }

            act.SetPending();
            mPending.Enqueue(act);
        }

        /// <summary>按添加顺序推进。时间用毫秒。</summary>
        /// <param name="deltaMs">距上一帧的毫秒数。</param>
        protected override void OnUpdate(int deltaMs)
        {
            var dt = Mathf.Max(0.001f, deltaMs * 0.001f);
            RunPendingActions();
            UpdateRunning(dt);
            DestroyCompletedActions();
        }

        /// <summary>停掉并归还全部行为。</summary>
        protected override void OnDestroy()
        {
            mDestroying = true;
            mRunning.Clear();
            mPending.Clear();
            mComplete.Clear();
            foreach (var pair in mActions)
            {
                App.Objects.Release(pair.Value);
            }

            mActions.Clear();
            mDestroying = false;
        }

        private void RunPendingActions()
        {
            while (mPending.Count > 0)
            {
                var act = mPending.Dequeue();
                if (act.Complete)
                {
                    mComplete.Enqueue(act);
                    continue;
                }

                act.StartImmediate();
                mRunning.Add(act);
            }
        }

        private void UpdateRunning(float dt)
        {
            for (var i = 0; i < mRunning.Count; i++)
            {
                var act = mRunning[i];
                if (act.Running)
                {
                    act.Update(dt);
                }

                if (act.RunningOrPaused)
                {
                    continue;
                }

                mRunning.RemoveAt(i--);
                mComplete.Enqueue(act);
            }
        }

        private void DestroyCompletedActions()
        {
            while (mComplete.Count > 0)
            {
                var act = mComplete.Dequeue();
                if (!act.Destroyed)
                {
                    act.Reset();
                    continue;
                }

                mActions.Remove(act.InstanceId);
                App.Objects.Release(act);
            }
        }
    }
}
