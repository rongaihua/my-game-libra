//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-08
// Desc: 原地 Fisher-Yates。随机数由调用方提供，序列不在这里另起一份
//---

using System;
using System.Collections.Generic;

namespace MyGame
{

    /// <summary>
    /// 洗牌用的下标源。<see cref="NextIndex"/> 必须返回 [0, exclusiveUpper)。
    /// </summary>
    public interface IIndexRng
    {

        /// <summary>
        /// 下一个下标，范围是 [0, exclusiveUpper)。
        /// </summary>
        /// <param name="exclusiveUpper">开区间上界，调用方保证大于 0。</param>
        /// <returns>下标。</returns>
        int NextIndex(int exclusiveUpper);
    }

    /// <summary>
    /// 用 <see cref="System.Random"/> 出下标。结构体，洗牌时不额外分配。
    /// </summary>
    public readonly struct RandomIndexRng : IIndexRng
    {

        /// <summary>
        /// 调用方已经持有的随机数。
        /// </summary>
        private readonly Random mRandom;

        /// <summary>
        /// 包一层现成的随机数。
        /// </summary>
        /// <param name="random">调用方的随机数。</param>
        public RandomIndexRng(Random random)
        {
            mRandom = random;
        }

        /// <summary>
        /// [0, exclusiveUpper)。
        /// </summary>
        public int NextIndex(int exclusiveUpper)
        {
            return mRandom.Next(exclusiveUpper);
        }
    }

    /// <summary>
    /// 原地洗牌。不复制列表，不更换调用方的随机数对象。
    /// </summary>
    public static class Shuffle
    {

        /// <summary>
        /// 从后往前交换。一次循环只向随机数要一个下标。
        /// </summary>
        /// <typeparam name="T">元素。</typeparam>
        /// <typeparam name="TRng">下标源。结构体不会装箱。</typeparam>
        /// <param name="items">调用方的列表。</param>
        /// <param name="rng">下标源。</param>
        public static void FisherYates<T, TRng>(IList<T> items, TRng rng) where TRng : IIndexRng
        {
            FisherYates(items, items.Count, rng);
        }

        /// <summary>
        /// 只打乱前 count 个。后面的格子不参与，也不读。
        /// </summary>
        /// <typeparam name="T">元素。</typeparam>
        /// <typeparam name="TRng">下标源。</typeparam>
        /// <param name="items">调用方的列表。</param>
        /// <param name="count">有效长度。</param>
        /// <param name="rng">下标源。</param>
        public static void FisherYates<T, TRng>(IList<T> items, int count, TRng rng) where TRng : IIndexRng
        {
            for (var i = count - 1; i > 0; i--)
            {
                var j = rng.NextIndex(i + 1);
                var temp = items[i];
                items[i] = items[j];
                items[j] = temp;
            }
        }

        /// <summary>
        /// 两条并行数组用同一串下标交换。挑战消除的颜色和容量必须一起走。
        /// </summary>
        /// <typeparam name="T">第一条。</typeparam>
        /// <typeparam name="U">第二条。</typeparam>
        /// <typeparam name="TRng">下标源。</typeparam>
        /// <param name="first">第一条，调用方持有。</param>
        /// <param name="second">第二条，和 first 等长。</param>
        /// <param name="count">有效长度。</param>
        /// <param name="rng">下标源。</param>
        public static void FisherYates<T, U, TRng>(T[] first, U[] second, int count, TRng rng) where TRng : IIndexRng
        {
            for (var i = count - 1; i > 0; i--)
            {
                var j = rng.NextIndex(i + 1);
                var a = first[i];
                first[i] = first[j];
                first[j] = a;
                var b = second[i];
                second[i] = second[j];
                second[j] = b;
            }
        }
    }
}
