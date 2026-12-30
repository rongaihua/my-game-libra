//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 并行行为。子行为同时推进，全部结束才算完成
//---

namespace MyGame
{

    /// <summary>并行行为。</summary>
    public sealed class ActionSpawn : ActionComposite
    {

        /// <summary>停下全部子行为。</summary>
        protected override void OnStop()
        {
            for (var i = 0; i < mActions.Count; i++)
            {
                mActions[i].Stop();
            }
        }

        /// <summary>同时开始全部子行为。</summary>
        /// <returns>有子行为时继续跑。</returns>
        protected override EActionStatus OnExecute()
        {
            if (mActions.Count < 1)
            {
                return EActionStatus.Success;
            }

            for (var i = 0; i < mActions.Count; i++)
            {
                mActions[i].StartImmediate();
            }

            return EActionStatus.Running;
        }

        /// <summary>推进仍在跑的子行为。</summary>
        /// <param name="dt">秒。</param>
        /// <returns>还有子行为在跑时继续。</returns>
        protected override EActionStatus OnUpdate(float dt)
        {
            var status = EActionStatus.Success;
            for (var i = 0; i < mActions.Count; i++)
            {
                var act = mActions[i];
                if (act.Running)
                {
                    act.Update(dt);
                }

                if (act.RunningOrPaused)
                {
                    status = EActionStatus.Running;
                    continue;
                }

                if (act.Failure)
                {
                    status = EActionStatus.Failure;
                }
            }

            return status;
        }
    }
}
