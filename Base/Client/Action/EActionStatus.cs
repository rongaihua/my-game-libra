//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 行为状态
//---

namespace MyGame
{

    /// <summary>一条行为现在停在哪一拍。</summary>
    public enum EActionStatus
    {
        /// <summary>还没执行。</summary>
        None,
        /// <summary>已排队，等这一帧真正开始。</summary>
        Pending,
        /// <summary>执行中。</summary>
        Running,
        /// <summary>暂停。</summary>
        Pause,
        /// <summary>成功结束。</summary>
        Success,
        /// <summary>失败结束。</summary>
        Failure,
        /// <summary>被打断。</summary>
        Interrupt,
        /// <summary>已销毁。</summary>
        Destroyed
    }
}
