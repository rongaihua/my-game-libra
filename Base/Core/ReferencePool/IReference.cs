//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 引用池对象接口。对照 ChatRoom 的 IReference
//---

namespace MyGame
{
    /// <summary>可放进引用池的临时对象。取出和归还时由池回调。</summary>
    public interface IReference
    {
        /// <summary>从池里取出时调用。</summary>
        /// <param name="pool">所属引用池。</param>
        void OnCreateReference(ReferencePool pool);

        /// <summary>归还到池里时调用，这里清掉自己的字段。</summary>
        /// <param name="pool">所属引用池。</param>
        void OnReleaseReference(ReferencePool pool);
    }
}
