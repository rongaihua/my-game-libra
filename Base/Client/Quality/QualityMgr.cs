//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 画质管理器。对照 ChatRoom 的 QualityMgr，本工程走 QualitySettings
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>画质档变了。</summary>
    public struct QualityLevelChanged
    {
        /// <summary>新档位。</summary>
        public int Level;
    }

    /// <summary>画质管理器。档位写进 <see cref="QualitySettings"/>，并记下目标帧率。</summary>
    public sealed class QualityMgr : Module
    {
        /// <summary>当前画质档。</summary>
        public int QualityLevel { get; private set; }

        /// <summary>画质档数量。</summary>
        public int QualityLevelCount => QualitySettings.names.Length;

        /// <summary>目标帧率。小于等于 0 表示不改。</summary>
        public int TargetFrameRate { get; private set; }

        /// <summary>读当前档位。</summary>
        protected override bool OnInit()
        {
            QualityLevel = QualitySettings.GetQualityLevel();
            TargetFrameRate = Application.targetFrameRate;
            return true;
        }

        /// <summary>切换画质档。</summary>
        /// <param name="level">档位下标。</param>
        public void SetQualityLevel(int level)
        {
            if (level < 0 || level >= QualityLevelCount)
            {
                Logger.Error("画质档越界：" + level);
                return;
            }

            if (QualityLevel == level)
            {
                return;
            }

            QualitySettings.SetQualityLevel(level, true);
            QualityLevel = QualitySettings.GetQualityLevel();
            if (App.Events != null)
            {
                App.Events.Emit(new QualityLevelChanged { Level = QualityLevel });
            }
        }

        /// <summary>设置目标帧率。</summary>
        /// <param name="frameRate">帧率。小于等于 0 时交给平台默认。</param>
        public void SetTargetFrameRate(int frameRate)
        {
            TargetFrameRate = frameRate;
            Application.targetFrameRate = frameRate;
        }

        /// <summary>销毁时只清本地记录，不改回系统画质。</summary>
        protected override void OnDestroy()
        {
            QualityLevel = 0;
            TargetFrameRate = 0;
        }
    }
}
