//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-29
// Desc: 按缓动类型把 0 到 1 的进度换成插值系数
//---

using UnityEngine;

namespace MyGame
{

    /// <summary>缓动计算。</summary>
    public static class EaseHelper
    {

        /// <summary>把进度夹到 0 到 1，再按类型换算。</summary>
        /// <param name="easeType">缓动类型。</param>
        /// <param name="t">原始进度。</param>
        /// <returns>插值系数。</returns>
        public static float Evaluate(EEaseType easeType, float t)
        {
            t = Mathf.Clamp01(t);
            switch (easeType)
            {
                case EEaseType.Linear:
                    return t;
                case EEaseType.InQuad:
                    return t * t;
                case EEaseType.OutQuad:
                    return -t * (t - 2f);
                case EEaseType.InOutQuad:
                    t *= 2f;
                    if (t < 1f)
                    {
                        return 0.5f * t * t;
                    }

                    t -= 1f;
                    return -0.5f * (t * (t - 2f) - 1f);
                case EEaseType.InCubic:
                    return t * t * t;
                case EEaseType.OutCubic:
                    t -= 1f;
                    return t * t * t + 1f;
                case EEaseType.Smooth:
                    return t * t * (3f - 2f * t);
                default:
                    return t;
            }
        }
    }
}
