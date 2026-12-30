//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 特效管理器。对照 ChatRoom 的 EffectMgr，实例走预制池，播完归还
//---

using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    /// <summary>一条正在播的特效。</summary>
    internal sealed class EffectInstance
    {
        public long Id;
        public string Path;
        public UnityEngine.GameObject Instance;
        public float Remain;
        public bool Loop;
    }

    /// <summary>特效管理器。按资源路径取出实例，到时归还预制池。</summary>
    public sealed class EffectMgr : Module
    {
        private readonly Dictionary<long, EffectInstance> mEffects = new Dictionary<long, EffectInstance>();
        private readonly List<long> mPending = new List<long>();
        private long mNextId = 1;

        /// <summary>在父节点下播一条特效。</summary>
        /// <param name="path">预制路径。</param>
        /// <param name="parent">父节点。</param>
        /// <param name="duration">秒。小于等于 0 时按粒子时长，没有粒子就 1 秒。</param>
        /// <returns>编号。失败为 0。</returns>
        public long Play(string path, Transform parent = null, float duration = 0f)
        {
            return Play(path, parent, Vector3.zero, Quaternion.identity, Vector3.one, duration);
        }

        /// <summary>在世界坐标播一条特效。</summary>
        public long Play(string path, Vector3 position, float duration = 0f)
        {
            return Play(path, null, position, Quaternion.identity, Vector3.one, duration);
        }

        /// <summary>按位置、旋转、缩放播一条特效。</summary>
        public long Play(string path, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale,
            float duration = 0f)
        {
            var resMgr = App.Find<ResMgr>();
            if (resMgr == null || string.IsNullOrEmpty(path))
            {
                return 0;
            }

            var instance = resMgr.Pool.Create(resMgr, path, parent);
            if (instance == null)
            {
                return 0;
            }

            instance.transform.SetPositionAndRotation(position, rotation);
            instance.transform.localScale = scale;
            RestartParticles(instance);

            var effect = new EffectInstance
            {
                Id = mNextId++,
                Path = path,
                Instance = instance,
                Remain = duration > 0f ? duration : GuessDuration(instance),
                Loop = duration < 0f
            };
            mEffects.Add(effect.Id, effect);
            return effect.Id;
        }

        /// <summary>停下一条特效并归还。</summary>
        /// <param name="id">播放编号。</param>
        public void Stop(long id)
        {
            EffectInstance effect;
            if (!mEffects.TryGetValue(id, out effect))
            {
                return;
            }

            Release(effect);
            mEffects.Remove(id);
        }

        /// <summary>停下一条特效，并把编号清零。</summary>
        public void Stop(ref long id)
        {
            Stop(id);
            id = 0;
        }

        /// <summary>推进倒计时，到时归还。</summary>
        protected override void OnUpdate(int deltaMs)
        {
            if (mEffects.Count == 0 || deltaMs <= 0)
            {
                return;
            }

            var dt = deltaMs * 0.001f;
            foreach (var pair in mEffects)
            {
                var effect = pair.Value;
                if (effect.Loop)
                {
                    continue;
                }

                effect.Remain -= dt;
                if (effect.Remain <= 0f)
                {
                    mPending.Add(pair.Key);
                }
            }

            for (var i = 0; i < mPending.Count; i++)
            {
                Stop(mPending[i]);
            }

            mPending.Clear();
        }

        /// <summary>销毁时归还全部实例。</summary>
        protected override void OnDestroy()
        {
            foreach (var pair in mEffects)
            {
                Release(pair.Value);
            }

            mEffects.Clear();
            mPending.Clear();
            mNextId = 1;
        }

        private void Release(EffectInstance effect)
        {
            if (effect == null)
            {
                return;
            }

            var resMgr = App.Find<ResMgr>();
            if (resMgr != null && effect.Instance != null)
            {
                resMgr.Pool.Release(effect.Instance);
            }
            else if (effect.Instance != null)
            {
                UnityEngine.Object.Destroy(effect.Instance);
            }

            effect.Instance = null;
            effect.Path = null;
        }

        private static void RestartParticles(UnityEngine.GameObject instance)
        {
            var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            for (var i = 0; i < particles.Length; i++)
            {
                particles[i].Clear(true);
                particles[i].Play(true);
            }
        }

        private static float GuessDuration(UnityEngine.GameObject instance)
        {
            var particles = instance.GetComponentsInChildren<ParticleSystem>(true);
            var duration = 0f;
            for (var i = 0; i < particles.Length; i++)
            {
                var main = particles[i].main;
                var time = main.duration + main.startLifetime.constantMax;
                if (time > duration)
                {
                    duration = time;
                }
            }

            return duration > 0.05f ? duration : 1f;
        }
    }
}
