//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 本地存储。对照 ChatRoom 的 LocalStorage，键值走 PlayerPrefs
//---

using UnityEngine;

namespace MyGame
{
    /// <summary>本地键值。写入后标脏，自动保存打开时立刻落盘。</summary>
    public sealed class LocalStorage : Module
    {
        private bool mAutoSave = true;
        private bool mDirty;

        /// <summary>开关自动保存。</summary>
        /// <param name="autoSave">为 true 时每次写入都 Save。</param>
        public void EnableAutoSave(bool autoSave)
        {
            mAutoSave = autoSave;
            if (mAutoSave)
            {
                Save();
            }
        }

        /// <summary>写布尔。</summary>
        public void SetBool(string key, bool value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            PlayerPrefs.SetInt(key, value ? 1 : 0);
            SetDirty();
        }

        /// <summary>写整数。</summary>
        public void SetInt(string key, int value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            PlayerPrefs.SetInt(key, value);
            SetDirty();
        }

        /// <summary>写长整数。</summary>
        public void SetLong(string key, long value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            PlayerPrefs.SetString(key, value.ToString());
            SetDirty();
        }

        /// <summary>写浮点。</summary>
        public void SetFloat(string key, float value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            PlayerPrefs.SetFloat(key, value);
            SetDirty();
        }

        /// <summary>写字符串。</summary>
        public void SetString(string key, string value)
        {
            if (string.IsNullOrEmpty(key))
            {
                return;
            }

            PlayerPrefs.SetString(key, value ?? string.Empty);
            SetDirty();
        }

        /// <summary>读布尔。</summary>
        public bool GetBool(string key, bool defaultValue = false)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            return PlayerPrefs.GetInt(key, defaultValue ? 1 : 0) != 0;
        }

        /// <summary>读整数。</summary>
        public int GetInt(string key, int defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            return PlayerPrefs.GetInt(key, defaultValue);
        }

        /// <summary>读长整数。</summary>
        public long GetLong(string key, long defaultValue = 0)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            var text = PlayerPrefs.GetString(key, defaultValue.ToString());
            long value;
            if (!long.TryParse(text, out value))
            {
                Logger.Error("long.TryParse failed: " + text);
                return defaultValue;
            }

            return value;
        }

        /// <summary>读浮点。</summary>
        public float GetFloat(string key, float defaultValue = 0f)
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            return PlayerPrefs.GetFloat(key, defaultValue);
        }

        /// <summary>读字符串。</summary>
        public string GetString(string key, string defaultValue = "")
        {
            if (string.IsNullOrEmpty(key))
            {
                return defaultValue;
            }

            return PlayerPrefs.GetString(key, defaultValue);
        }

        /// <summary>是否已有这个键。</summary>
        public bool Contains(string key)
        {
            return !string.IsNullOrEmpty(key) && PlayerPrefs.HasKey(key);
        }

        /// <summary>删掉一个键。</summary>
        public void Delete(string key)
        {
            if (string.IsNullOrEmpty(key) || !PlayerPrefs.HasKey(key))
            {
                return;
            }

            PlayerPrefs.DeleteKey(key);
            SetDirty();
        }

        /// <summary>立刻落盘。</summary>
        public void Save()
        {
            if (!mDirty)
            {
                return;
            }

            PlayerPrefs.Save();
            mDirty = false;
        }

        /// <summary>销毁前把未保存的写下去。</summary>
        protected override void OnDestroy()
        {
            Save();
            mAutoSave = true;
        }

        private void SetDirty()
        {
            mDirty = true;
            if (mAutoSave)
            {
                Save();
            }
        }
    }
}
