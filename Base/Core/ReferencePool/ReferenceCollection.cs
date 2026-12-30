//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 一种类型的引用集合
//---

using System;
using System.Collections.Generic;

namespace MyGame
{
    /// <summary>一种引用类型的空闲栈。</summary>
    internal sealed class ReferenceCollection
    {
        private readonly ReferencePool mPool;
        private readonly Type mReferenceType;
        private readonly Stack<IReference> mReferences = new Stack<IReference>();

        internal ReferenceCollection(ReferencePool pool, Type type)
        {
            mPool = pool;
            mReferenceType = type;
        }

        internal int Count => mReferences.Count;

        internal T Create<T>() where T : class, IReference, new()
        {
            if (typeof(T) != mReferenceType)
            {
                throw new Exception("Type is invalid.");
            }

            IReference reference;
            if (mReferences.Count > 0)
            {
                reference = mReferences.Pop();
            }
            else
            {
                reference = new T();
            }

            reference.OnCreateReference(mPool);
            return reference as T;
        }

        internal void Release(IReference reference)
        {
            if (reference == null)
            {
                return;
            }

            reference.OnReleaseReference(mPool);
            mReferences.Push(reference);
        }

        internal void Clear()
        {
            mReferences.Clear();
        }
    }
}
