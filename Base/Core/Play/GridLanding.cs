//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-08
// Desc: 网格落点：一列里最近的空格，以及一排槽里第一个空位
//---

namespace MyGame
{

    /// <summary>
    /// 落点查询。格子和槽位数组都由游戏持有，这里只读，不另存一份盘面。
    /// </summary>
    public static class GridLanding
    {

        /// <summary>
        /// 这一列里能站人、并且离目标最近的空格。
        /// 空格是格子值小于 0。road 非空时，非 0 的格子不能站。
        /// 距离相同留行号更小的那一格。没有空格返回 -1。
        /// </summary>
        /// <param name="x">列。</param>
        /// <param name="height">行数。</param>
        /// <param name="width">列数。下标是 y * width + x。</param>
        /// <param name="cells">盘面，调用方持有。</param>
        /// <param name="distance">每格距离，和 cells 等长。</param>
        /// <param name="road">路面。null 表示整列都能站；非 0 不能站。</param>
        /// <returns>行号，没有返回 -1。</returns>
        public static int ClosestEmpty(int x, int height, int width, int[] cells, int[] distance, int[] road)
        {
            var bestY = -1;
            var bestDist = int.MaxValue;
            for (var y = 0; y < height; y++)
            {
                var index = y * width + x;
                if (road != null && road[index] != 0)
                {
                    continue;
                }

                if (cells[index] >= 0)
                {
                    continue;
                }

                var dist = distance[index];
                if (dist < bestDist || (dist == bestDist && y < bestY))
                {
                    bestDist = dist;
                    bestY = y;
                }
            }

            return bestY;
        }

        /// <summary>
        /// 第一个空引用。没有返回 -1。
        /// </summary>
        /// <typeparam name="T">槽上的物体。</typeparam>
        /// <param name="slots">槽位，调用方持有。</param>
        /// <param name="count">有效长度。</param>
        /// <returns>下标，没有返回 -1。</returns>
        public static int FirstNull<T>(T[] slots, int count) where T : class
        {
            for (var i = 0; i < count; i++)
            {
                if (slots[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 第一个已打开并且是空引用的槽。没有返回 -1。
        /// </summary>
        /// <typeparam name="T">槽上的物体。</typeparam>
        /// <param name="slots">槽位。</param>
        /// <param name="open">这一格是否已经解锁。</param>
        /// <param name="count">有效长度。</param>
        /// <returns>下标，没有返回 -1。</returns>
        public static int FirstOpenNull<T>(T[] slots, bool[] open, int count) where T : class
        {
            for (var i = 0; i < count; i++)
            {
                if (open[i] && slots[i] == null)
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>
        /// 已打开的空槽数量。
        /// </summary>
        /// <typeparam name="T">槽上的物体。</typeparam>
        /// <param name="slots">槽位。</param>
        /// <param name="open">这一格是否已经解锁。</param>
        /// <param name="count">有效长度。</param>
        /// <returns>空槽数。</returns>
        public static int CountOpenNull<T>(T[] slots, bool[] open, int count) where T : class
        {
            var empty = 0;
            for (var i = 0; i < count; i++)
            {
                if (open[i] && slots[i] == null)
                {
                    empty++;
                }
            }

            return empty;
        }

        /// <summary>
        /// 第一个等于哨兵的格子。候车区的空位用 -1。没有返回 -1。
        /// </summary>
        /// <param name="values">调用方的数组。</param>
        /// <param name="count">有效长度。</param>
        /// <param name="sentinel">空位的值。</param>
        /// <returns>下标，没有返回 -1。</returns>
        public static int FirstEqual(int[] values, int count, int sentinel)
        {
            for (var i = 0; i < count; i++)
            {
                if (values[i] == sentinel)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
