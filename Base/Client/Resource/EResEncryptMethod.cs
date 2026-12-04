//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 资源包加密方式
//---

namespace MyGame
{
    /// <summary>
    /// 资源包加密方式。文件偏移和 ChatRoom 的打包一致。
    /// </summary>
    public enum EResEncryptMethod
    {
        /// <summary>
        /// 不加密。
        /// </summary>
        None = 0,

        /// <summary>
        /// 在包文件头补一段偏移，读取时跳过同样的长度。
        /// </summary>
        Offset = 1
    }
}
