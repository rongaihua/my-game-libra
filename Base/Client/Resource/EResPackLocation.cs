//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源打包落点：包体内或远端
//---

namespace MyGame
{
    /// <summary>
    /// 资源打完之后放哪。包体内随玩家包一起发，远端只把清单留在包里。
    /// </summary>
    public enum EResPackLocation
    {
        /// <summary>
        /// 打进玩家包，运行时从 StreamingAssets 读。
        /// </summary>
        InPackage = 0,

        /// <summary>
        /// 上传到远端。地址可以空着，空着就不传。
        /// </summary>
        Remote = 1
    }
}
