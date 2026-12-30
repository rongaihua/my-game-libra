//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 串行行为。前一条结束后再执行下一条
//---

namespace MyGame
{

    /// <summary>串行行为。</summary>
    public sealed class ActionSequence : ActionComposite
    {

        private int mCurActionIndex = -1;

        /// <summary>停下当前子行为。</summary>
        protected override void OnStop()
        {
            if (mCurActionIndex >= 0 && mCurActionIndex < mActions.Count)
            {
                mActions[mCurActionIndex].Stop();
            }

            mCurActionIndex = -1;
        }

        /// <summary>从第一条开始。</summary>
        /// <returns>当前条还在跑时继续。</returns>
        protected override EActionStatus OnExecute()
        {
            if (mActions.Count < 1)
            {
                return EActionStatus.Success;
            }

            mCurActionIndex = 0;
            return RunCurrentAction();
        }

        /// <summary>推进当前条，结束后接下一条。</summary>
        /// <param name="dt">秒。</param>
        /// <returns>还有未完成的子行为时继续。</returns>
        protected override EActionStatus OnUpdate(float dt)
        {
            if (mCurActionIndex < 0 || mCurActionIndex >= mActions.Count)
            {
                return EActionStatus.Failure;
            }

            var act = mActions[mCurActionIndex];
            if (act.Running)
            {
                act.Update(ref dt);
            }

            if (act.RunningOrPaused)
            {
                return EActionStatus.Running;
            }

            if (act.Failure)
            {
                return act.Status;
            }

            mCurActionIndex++;
            if (mCurActionIndex >= mActions.Count)
            {
                return EActionStatus.Success;
            }

            while (true)
            {
                var status = RunCurrentAction();
                if (status != EActionStatus.Running)
                {
                    return status;
                }

                var next = mActions[mCurActionIndex];
                next.Update(ref dt);
                if (next.RunningOrPaused)
                {
                    return EActionStatus.Running;
                }

                mCurActionIndex++;
                if (mCurActionIndex >= mActions.Count)
                {
                    return EActionStatus.Success;
                }
            }
        }

        private EActionStatus RunCurrentAction()
        {
            if (mCurActionIndex < 0 || mCurActionIndex >= mActions.Count)
            {
                return EActionStatus.Failure;
            }

            while (mCurActionIndex < mActions.Count)
            {
                var act = mActions[mCurActionIndex];
                act.StartImmediate();
                if (act.RunningOrPaused)
                {
                    return EActionStatus.Running;
                }

                if (act.Failure)
                {
                    return EActionStatus.Failure;
                }

                mCurActionIndex++;
            }

            return EActionStatus.Success;
        }
    }
}
