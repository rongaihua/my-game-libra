//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-08
// Desc: 死局判定：没通关且一步都走不了
//---

namespace MyGame
{

    /// <summary>
    /// 三个游戏共用的终局判定。局面仍由各游戏持有，这里只回答「是不是死局」。
    /// 通关优先：已经赢了就不是死局。
    /// </summary>
    public static class Deadlock
    {

        /// <summary>
        /// 没通关，并且当前一步都走不了。
        /// </summary>
        /// <param name="won">这一局是不是已经通关。</param>
        /// <param name="hasMove">当前还有没有合法动作。</param>
        /// <returns>死局为 true。</returns>
        public static bool IsStuck(bool won, bool hasMove)
        {
            return !won && !hasMove;
        }
    }
}
