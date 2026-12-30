//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-04
// Desc: 总入口底纹：读 PatternScroll 材质的速度和角度，每次进场景随机一张图案
//---

using UnityEngine;
using UnityEngine.UI;

namespace MyGame
{
    /// <summary>
    /// 挂在总入口的 Pattern 上。运行时材质由本组件克隆，OnDestroy 销毁。
    /// 速度和角度读共享的 PatternScroll 材质。图案贴图是 Resources，不销毁。
    /// </summary>
    public sealed class HubPatternScroller : MonoBehaviour
    {
        private static readonly int SpeedId = Shader.PropertyToID("_ScrollSpeed");
        private static readonly int AngleId = Shader.PropertyToID("_ScrollAngle");
        private static readonly int TimeId = Shader.PropertyToID("_UnscaledTime");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");

        private static readonly string[] PatternPaths =
        {
            "Tzxc/Art/pattern_tile_repeat",
            "Tzxc/Art/pattern_coconut",
            "Tzxc/Art/pattern_flower",
            "Tzxc/Art/pattern_ant",
            "Tzxc/Art/pattern_car",
            "Tzxc/Art/pattern_bear",
            "Tzxc/Art/pattern_rabbit",
            "Tzxc/Art/pattern_bird",
        };

        private static Texture[] sPatterns;
        private static int sPatternCount;

        private RawImage mTarget;
        private Material mShared;
        private Material mRuntime;
        private Texture mTexture;
        private Vector2 mLastSize;
        private float mAppliedSpeed = float.NaN;
        private float mAppliedAngle = float.NaN;

        /// <summary>
        /// 进场景抽一张图案，并克隆材质，避免改到资源本身。
        /// </summary>
        private void Awake()
        {
            mTarget = GetComponent<RawImage>();
            if (mTarget == null)
            {
                return;
            }

            mShared = Resources.Load<Material>("Tzxc/Materials/PatternScroll");
            var texture = Application.isPlaying ? PickPattern() : mTarget.texture;
            if (texture == null)
            {
                texture = DefaultPattern();
            }

            if (texture != null)
            {
                texture.wrapMode = TextureWrapMode.Repeat;
                mTarget.texture = texture;
                mTexture = texture;
            }

            mTarget.raycastTarget = false;
            if (Application.isPlaying && mShared != null)
            {
                mRuntime = new Material(mShared) { name = "PatternScroll (Runtime)" };
                if (texture != null)
                {
                    mRuntime.SetTexture(MainTexId, texture);
                }

                mTarget.material = mRuntime;
            }

            ApplyTiling();
        }

        /// <summary>
        /// 把材质上的速度、角度抄过来，并写入未缩放时间。尺寸变了就重算平铺。
        /// </summary>
        private void Update()
        {
            if (mTarget == null || mTexture == null || mRuntime == null || mShared == null)
            {
                return;
            }

            ApplyTiling();
            var speed = mShared.GetFloat(SpeedId);
            var angle = mShared.GetFloat(AngleId);
            if (speed != mAppliedSpeed)
            {
                mAppliedSpeed = speed;
                mRuntime.SetFloat(SpeedId, speed);
            }

            if (angle != mAppliedAngle)
            {
                mAppliedAngle = angle;
                mRuntime.SetFloat(AngleId, angle);
            }

            mRuntime.SetFloat(TimeId, Time.unscaledTime);
        }

        /// <summary>
        /// 按控件尺寸除贴图尺寸算出重复次数。尺寸没变就跳过。
        /// </summary>
        private void ApplyTiling()
        {
            if (mTarget == null || mTexture == null)
            {
                return;
            }

            var size = mTarget.rectTransform.rect.size;
            if (size.x <= 0f || size.y <= 0f || size == mLastSize)
            {
                return;
            }

            mLastSize = size;
            mTarget.uvRect = new Rect(0f, 0f, size.x / mTexture.width, size.y / mTexture.height);
        }

        /// <summary>
        /// 缺图时用第一张能读到的底纹。
        /// </summary>
        private static Texture DefaultPattern()
        {
            return LoadPatternAt(0);
        }

        /// <summary>
        /// 这次打开总入口抽一张。只读抽中的那一张，不把八张一次拉进来。
        /// </summary>
        private static Texture PickPattern()
        {
            EnsureCache();
            var start = Random.Range(0, PatternPaths.Length);
            for (var n = 0; n < PatternPaths.Length; n++)
            {
                var texture = LoadPatternAt((start + n) % PatternPaths.Length);
                if (texture != null)
                {
                    return texture;
                }
            }

            return null;
        }

        private static void EnsureCache()
        {
            if (sPatterns != null)
            {
                return;
            }

            sPatterns = new Texture[PatternPaths.Length];
        }

        private static Texture LoadPatternAt(int index)
        {
            EnsureCache();
            if (index < 0 || index >= PatternPaths.Length)
            {
                return null;
            }

            if (sPatterns[index] != null)
            {
                return sPatterns[index];
            }

            var texture = LoadPattern(PatternPaths[index]);
            if (texture == null)
            {
                return null;
            }

            texture.wrapMode = TextureWrapMode.Repeat;
            sPatterns[index] = texture;
            sPatternCount++;
            return texture;
        }

        /// <summary>
        /// 先当 Sprite 读，没有再当 Texture。
        /// </summary>
        private static Texture LoadPattern(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite != null)
            {
                return sprite.texture;
            }

            return Resources.Load<Texture2D>(path);
        }

        /// <summary>
        /// 只销毁运行时克隆的材质。
        /// </summary>
        private void OnDestroy()
        {
            if (mRuntime == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(mRuntime);
            }
            else
            {
                DestroyImmediate(mRuntime);
            }

            mRuntime = null;
        }
    }
}
