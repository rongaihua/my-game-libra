//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 音乐盒页签按钮上的选中/未选中两套节点
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 预制上的页签。Show 是选中态，Hide 是未选中态。
    /// 脚本 guid 跟 Hometown 的 ButtonEx 一致，预制字段才能对上。
    /// </summary>
    public sealed class ButtonEx : MonoBehaviour
    {
        public UnityEngine.GameObject Hide;
        public UnityEngine.GameObject Show;
        public Component Text;
        public UnityEngine.GameObject RedDot;
        public Component RedDotText;
    }
}
