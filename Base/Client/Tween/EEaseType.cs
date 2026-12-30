//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 缓动类型
//---

namespace MyGame
{

    /// <summary>插值用的缓动。</summary>
    public enum EEaseType
    {
        /// <summary>匀速。</summary>
        Linear,
        /// <summary>先慢后快。</summary>
        InQuad,
        /// <summary>先快后慢。</summary>
        OutQuad,
        /// <summary>两头慢，中间快。</summary>
        InOutQuad,
        /// <summary>三次方，先慢后快。</summary>
        InCubic,
        /// <summary>三次方，先快后慢。</summary>
        OutCubic,
        /// <summary>平滑起步和收尾。</summary>
        Smooth
    }
}
