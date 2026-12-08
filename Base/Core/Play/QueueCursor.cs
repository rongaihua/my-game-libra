//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-08
// Desc: 队列游标：队头下标由游戏持有，这里只前进和取队头
//---

using System.Collections.Generic;

namespace MyGame
{

    /// <summary>
    /// 一条只从队头取元素的队列。元素存在调用方的数组或列表里，游标是调用方的一个 int。
    /// </summary>
    public static class QueueCursor
    {

        /// <summary>
        /// 队头还在数组里面。
        /// </summary>
        /// <param name="head">下一个要取的下标。</param>
        /// <param name="length">数组长度。</param>
        /// <returns>还能取为 true。</returns>
        public static bool HasFront(int head, int length)
        {
            return head < length;
        }

        /// <summary>
        /// 还没取走的个数。
        /// </summary>
        /// <param name="head">下一个要取的下标。</param>
        /// <param name="length">数组长度。</param>
        /// <returns>剩余个数。</returns>
        public static int Remaining(int head, int length)
        {
            return length - head;
        }

        /// <summary>
        /// 取走队头：返回当前下标，然后把游标加一。调用方保证还有元素。
        /// </summary>
        /// <param name="head">游戏持有的游标。</param>
        /// <returns>这一次取到的下标。</returns>
        public static int Advance(ref int head)
        {
            var index = head;
            head++;
            return index;
        }

        /// <summary>
        /// 列表的第 0 个。空列表返回 null。不移除。
        /// </summary>
        /// <typeparam name="T">元素。</typeparam>
        /// <param name="lane">一列队列，调用方持有。</param>
        /// <returns>队头，没有返回 null。</returns>
        public static T Front<T>(IList<T> lane) where T : class
        {
            return lane != null && lane.Count > 0 ? lane[0] : null;
        }
    }
}
