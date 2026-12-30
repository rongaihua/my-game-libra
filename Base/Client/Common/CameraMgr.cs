//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 相机管理器。对照 ChatRoom 的 CameraMgr，本工程没有 URP 叠相机，只登记场景相机和 UI 相机
//---

using System.Collections.Generic;
using UnityEngine;

namespace MyGame
{
    /// <summary>
    /// 相机管理器。场景相机和 UI 相机由入口登记，业务从这里取，不反复 <c>Camera.main</c>。
    /// </summary>
    public sealed class CameraMgr : Module
    {
        private readonly List<Camera> mUICameras = new List<Camera>();

        /// <summary>场景主相机。</summary>
        public Camera SceneCamera { get; private set; }

        /// <summary>登记场景相机。</summary>
        /// <param name="camera">场景相机。</param>
        public void SetSceneCamera(Camera camera)
        {
            SceneCamera = camera;
        }

        /// <summary>登记一台 UI 相机。</summary>
        /// <param name="camera">UI 相机。</param>
        public void AddUICamera(Camera camera)
        {
            if (camera == null || mUICameras.Contains(camera))
            {
                return;
            }

            mUICameras.Add(camera);
        }

        /// <summary>去掉一台 UI 相机。</summary>
        /// <param name="camera">UI 相机。</param>
        public void RemoveUICamera(Camera camera)
        {
            mUICameras.Remove(camera);
        }

        /// <summary>已登记的 UI 相机数量。</summary>
        public int UICameraCount => mUICameras.Count;

        /// <summary>按下标取 UI 相机。</summary>
        public Camera GetUICamera(int index)
        {
            if (index < 0 || index >= mUICameras.Count)
            {
                return null;
            }

            return mUICameras[index];
        }

        /// <summary>优先返回登记过的场景相机，没有再取 <c>Camera.main</c>。</summary>
        public Camera MainCamera
        {
            get
            {
                if (SceneCamera != null)
                {
                    return SceneCamera;
                }

                return Camera.main;
            }
        }

        /// <summary>初始化时若还没登记，就记下当前主相机。</summary>
        protected override bool OnInit()
        {
            if (SceneCamera == null)
            {
                SceneCamera = Camera.main;
            }

            return true;
        }

        /// <summary>清掉登记。</summary>
        protected override void OnDestroy()
        {
            SceneCamera = null;
            mUICameras.Clear();
        }
    }
}
