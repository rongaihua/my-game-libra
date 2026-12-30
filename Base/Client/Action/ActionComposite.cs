//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 组合行为。子行为由这一条持有，销毁时一起归还
//---

using System.Collections.Generic;

namespace MyGame
{

    /// <summary>组合行为。</summary>
    public abstract class ActionComposite : ActionBase
    {

        /// <summary>子行为。</summary>
        protected readonly List<ActionBase> mActions = new List<ActionBase>();

        /// <summary>子行为数量。</summary>
        public int ActionCount => mActions.Count;

        /// <summary>加入一条子行为。子行为完成后不自己销毁。</summary>
        /// <param name="act">子行为。</param>
        public void AddAction(ActionBase act)
        {
            mActions.Add(act);
            act.SetAutoDestroy(false);
        }

        /// <summary>销毁时归还全部子行为。</summary>
        protected override void OnDestroy()
        {
            if (G.ActionMgr != null)
            {
                G.ActionMgr.DestroyActionsImmediate(mActions);
            }
            else
            {
                mActions.Clear();
            }

            base.OnDestroy();
        }
    }
}
