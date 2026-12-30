//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 红点管理器。对照 ChatRoom 的 RedDotMgr，父子红点向上汇总
//---

using System.Collections.Generic;

namespace MyGame
{
    /// <summary>红点显示状态变了。</summary>
    public struct RedDotRefresh
    {
    }

    /// <summary>一个红点节点。</summary>
    public sealed class RedDotData
    {
        /// <summary>编号。</summary>
        public int Id { get; private set; }

        private int mCount;
        private RedDotData mParent;
        private bool mShow;

        /// <summary>自己或子节点亮着。</summary>
        public bool ShowRedDot => mCount > 0;

        internal RedDotData(int id)
        {
            Id = id;
        }

        internal RedDotData(int id, RedDotData parent)
        {
            Id = id;
            mParent = parent;
        }

        internal void SetValue(bool value)
        {
            if (mShow == value)
            {
                return;
            }

            mShow = value;
            mCount = mShow ? 1 : 0;
            if (mParent != null)
            {
                mParent.ChangeCount(value);
            }
        }

        internal void ChangeCount(bool value)
        {
            if (value)
            {
                mCount++;
            }
            else
            {
                mCount--;
                if (mCount < 0)
                {
                    mCount = 0;
                }
            }

            if (mParent != null)
            {
                mParent.ChangeCount(value);
            }
        }
    }

    /// <summary>红点管理器。先登记父子，再 Set 叶子，父节点按子节点亮灭汇总。</summary>
    public sealed class RedDotMgr : Module
    {
        private readonly Dictionary<int, RedDotData> mDict = new Dictionary<int, RedDotData>();

        /// <summary>登记一个子红点。父节点没有就先建。</summary>
        public bool AddRedDot(int parentId, int id)
        {
            RedDotData parent;
            if (!mDict.TryGetValue(parentId, out parent))
            {
                parent = new RedDotData(parentId);
                mDict.Add(parentId, parent);
            }

            return CreateRedDot(id, parent);
        }

        /// <summary>一次登记多个子红点。</summary>
        public bool AddRedDot(int parentId, List<int> children)
        {
            if (children == null)
            {
                return false;
            }

            RedDotData parent;
            if (!mDict.TryGetValue(parentId, out parent))
            {
                parent = new RedDotData(parentId);
                mDict.Add(parentId, parent);
            }

            for (var i = 0; i < children.Count; i++)
            {
                CreateRedDot(children[i], parent);
            }

            return true;
        }

        /// <summary>设置一个红点亮灭。</summary>
        public void SetRedDot(int id, bool value)
        {
            RedDotData redDot;
            if (!mDict.TryGetValue(id, out redDot))
            {
                Logger.Error("尚未注册红点：" + id);
                return;
            }

            redDot.SetValue(value);
            if (App.Events != null)
            {
                App.Events.Emit(new RedDotRefresh());
            }
        }

        /// <summary>这个红点现在是否显示。</summary>
        public bool GetRedDot(int id)
        {
            RedDotData redDot;
            if (!mDict.TryGetValue(id, out redDot))
            {
                return false;
            }

            return redDot.ShowRedDot;
        }

        /// <summary>清掉全部红点。</summary>
        protected override void OnDestroy()
        {
            mDict.Clear();
        }

        private bool CreateRedDot(int id, RedDotData parent)
        {
            if (mDict.ContainsKey(id))
            {
                Logger.Error("已经创建过红点：" + id);
                return false;
            }

            mDict.Add(id, new RedDotData(id, parent));
            return true;
        }
    }
}
