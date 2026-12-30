//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 引用池。对照 ChatRoom 的 ReferencePool，给临时对象复用
//---

using System;
using System.Collections.Generic;

namespace MyGame
{
    /// <summary>
    /// 引用池。取出 <see cref="Create{T}"/>，用完 <see cref="Release{T}(T)"/>。
    /// 和应用对象池不同，这里管的是不走 <see cref="GameObject"/> 生命周期的临时对象。
    /// </summary>
    public sealed class ReferencePool
    {
        private readonly Dictionary<Type, ReferenceCollection> mCollections = new Dictionary<Type, ReferenceCollection>();

        /// <summary>取出一个引用。池里没有就新建。</summary>
        /// <typeparam name="T">引用类型。</typeparam>
        /// <returns>可用对象。</returns>
        public T Create<T>() where T : class, IReference, new()
        {
            return GetCollection(typeof(T)).Create<T>();
        }

        /// <summary>一次取出多个。</summary>
        /// <typeparam name="T">引用类型。</typeparam>
        /// <param name="list">接收列表。</param>
        /// <param name="count">个数。</param>
        public void CreateBatch<T>(List<T> list, int count) where T : class, IReference, new()
        {
            if (list == null || count <= 0)
            {
                return;
            }

            var collection = GetCollection(typeof(T));
            for (var i = 0; i < count; i++)
            {
                list.Add(collection.Create<T>());
            }
        }

        /// <summary>归还一个引用。</summary>
        /// <typeparam name="T">引用类型。</typeparam>
        /// <param name="reference">要归还的对象。</param>
        public void Release<T>(T reference) where T : class, IReference
        {
            if (reference == null)
            {
                return;
            }

            GetCollection(reference.GetType()).Release(reference);
        }

        /// <summary>归还并把引用清空。</summary>
        /// <typeparam name="T">引用类型。</typeparam>
        /// <param name="reference">要归还的对象。</param>
        public void Release<T>(ref T reference) where T : class, IReference
        {
            Release(reference);
            reference = null;
        }

        /// <summary>归还列表里的全部引用并清空列表。</summary>
        /// <typeparam name="T">引用类型。</typeparam>
        /// <param name="list">引用列表。</param>
        public void Release<T>(List<T> list) where T : class, IReference
        {
            if (list == null)
            {
                return;
            }

            for (var i = 0; i < list.Count; i++)
            {
                Release(list[i]);
            }

            list.Clear();
        }

        /// <summary>清掉全部空闲引用。</summary>
        public void Clear()
        {
            foreach (var pair in mCollections)
            {
                pair.Value.Clear();
            }

            mCollections.Clear();
        }

        private ReferenceCollection GetCollection(Type type)
        {
            ReferenceCollection collection;
            if (!mCollections.TryGetValue(type, out collection))
            {
                collection = new ReferenceCollection(this, type);
                mCollections.Add(type, collection);
            }

            return collection;
        }
    }
}
