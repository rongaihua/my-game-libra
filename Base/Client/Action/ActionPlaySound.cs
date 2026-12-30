//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 行为 - 播放音效。对照 ChatRoom 的 ActionPlaySound
//---

namespace MyGame
{
    /// <summary>执行时播一条 2D 音效。</summary>
    public sealed class ActionPlaySound : ActionBase
    {
        private string mPath;
        private float mVolume = 1f;

        /// <summary>设置音效路径和音量。</summary>
        public void SetParams(string path, float volume = 1f)
        {
            mPath = path;
            mVolume = volume;
        }

        /// <summary>清掉路径。</summary>
        protected override void OnDestroy()
        {
            mPath = null;
            mVolume = 1f;
            base.OnDestroy();
        }

        /// <summary>交给 SoundMgr 播放。</summary>
        protected override EActionStatus OnExecute()
        {
            if (string.IsNullOrEmpty(mPath))
            {
                return EActionStatus.Failure;
            }

            var soundMgr = G.SoundMgr;
            if (soundMgr == null)
            {
                return EActionStatus.Failure;
            }

            soundMgr.Play2D(mPath, mVolume);
            return EActionStatus.Success;
        }
    }
}
