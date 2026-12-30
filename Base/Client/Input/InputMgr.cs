//---
// Copyright (c) WithMe8 2023-2030
// Author: rongaihua
// Date: 2026-12-30
// Desc: 输入管理器。对照 ChatRoom 的 InputMgr，收点击、拖动、缩放和返回键
//---

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MyGame
{
    /// <summary>点了一下。</summary>
    public struct InputClick
    {
        /// <summary>屏幕坐标。</summary>
        public Vector2 Position;
    }

    /// <summary>开始拖。</summary>
    public struct InputDragBegin
    {
        /// <summary>屏幕坐标。</summary>
        public Vector2 Position;
    }

    /// <summary>拖动中。</summary>
    public struct InputDrag
    {
        /// <summary>屏幕坐标。</summary>
        public Vector2 Position;

        /// <summary>相对上一帧的位移。</summary>
        public Vector2 Delta;
    }

    /// <summary>拖动结束。</summary>
    public struct InputDragEnd
    {
        /// <summary>屏幕坐标。</summary>
        public Vector2 Position;
    }

    /// <summary>双指缩放或滚轮。</summary>
    public struct InputZoom
    {
        /// <summary>距离变化。滚轮向上为正。</summary>
        public float Delta;
    }

    /// <summary>按下返回键。</summary>
    public struct InputEscape
    {
    }

    /// <summary>
    /// 输入管理器。点在 UI 上的按下不记成场景点击。拖过阈值才算拖。
    /// </summary>
    public sealed class InputMgr : Module
    {
        private enum TouchState
        {
            None,
            Touched,
            Dragging,
            Zooming
        }

        private static readonly float Dpi = Screen.dpi > 1.0e-6f ? Screen.dpi : 326f;
        private static readonly float ClickPixelThreshold = Dpi / 160f * 10f;
        private static readonly float SqrClickPixelThreshold = ClickPixelThreshold * ClickPixelThreshold;

        private TouchState mState;
        private Vector2 mBeganPosition;
        private Vector2 mCurrentPosition;
        private float mBeganTime;
        private float mPreZoomDistance;
        private bool mEnableLongPress;
        private PointerEventData mPointerEventData;
        private readonly List<RaycastResult> mRaycastResults = new List<RaycastResult>();
        private readonly List<Touch> mTouches = new List<Touch>(4);

        /// <summary>开关长按。打开后按住超过 0.5 秒且没拖开，仍发点击。</summary>
        public void EnableLongPress(bool enable)
        {
            mEnableLongPress = enable;
        }

        /// <summary>销毁时清输入状态。</summary>
        protected override void OnDestroy()
        {
            ClearTouch();
            mPointerEventData = null;
            mRaycastResults.Clear();
            mEnableLongPress = false;
        }

        /// <summary>每帧收触摸、鼠标、滚轮和返回键。</summary>
        protected override void OnUpdate(int deltaMs)
        {
            CollectTouches();
            if (mTouches.Count >= 2)
            {
                UpdateZoom();
            }
            else
            {
                switch (mState)
                {
                    case TouchState.None:
                        CheckBegan();
                        break;
                    case TouchState.Touched:
                        CheckDragBegan();
                        break;
                    case TouchState.Dragging:
                        UpdateDragging();
                        break;
                    case TouchState.Zooming:
                        mState = TouchState.None;
                        break;
                }
            }

            if (Input.GetKeyDown(KeyCode.Escape) && App.Events != null)
            {
                App.Events.Emit(new InputEscape());
            }

#if UNITY_EDITOR || UNITY_STANDALONE
            var axis = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(axis) > 1.0e-6f && App.Events != null)
            {
                App.Events.Emit(new InputZoom { Delta = axis });
            }
#endif
        }

        private void CollectTouches()
        {
            mTouches.Clear();
            if (Input.touchCount > 0)
            {
                for (var i = 0; i < Input.touchCount; i++)
                {
                    mTouches.Add(Input.GetTouch(i));
                }

                return;
            }

            Touch mouse;
            if (GetMouseTouch(out mouse))
            {
                mTouches.Add(mouse);
            }
        }

        private bool GetMouseTouch(out Touch touch)
        {
            touch = new Touch();
            touch.fingerId = 0;
            touch.position = Input.mousePosition;
            if (mState == TouchState.None && Input.GetMouseButtonDown(0))
            {
                touch.phase = TouchPhase.Began;
                return true;
            }

            if ((mState == TouchState.Touched || mState == TouchState.Dragging) && !Input.GetMouseButton(0))
            {
                touch.phase = TouchPhase.Ended;
                return true;
            }

            if ((mState == TouchState.Touched || mState == TouchState.Dragging) && Input.GetMouseButton(0))
            {
                var delta = (Vector2)Input.mousePosition - mCurrentPosition;
                touch.phase = delta.sqrMagnitude < 1f ? TouchPhase.Stationary : TouchPhase.Moved;
                touch.deltaPosition = delta;
                return true;
            }

            return false;
        }

        private void CheckBegan()
        {
            if (mTouches.Count == 0)
            {
                return;
            }

            var touch = mTouches[0];
            if (touch.phase != TouchPhase.Began)
            {
                return;
            }

            if (IsOverUI(touch.position))
            {
                return;
            }

            mBeganPosition = touch.position;
            mCurrentPosition = touch.position;
            mBeganTime = Time.unscaledTime;
            mState = TouchState.Touched;
        }

        private void CheckDragBegan()
        {
            if (mTouches.Count == 0)
            {
                FinishTouch(mCurrentPosition);
                return;
            }

            var touch = mTouches[0];
            mCurrentPosition = touch.position;
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                FinishTouch(touch.position);
                return;
            }

            if ((touch.position - mBeganPosition).sqrMagnitude >= SqrClickPixelThreshold)
            {
                mState = TouchState.Dragging;
                Fire(new InputDragBegin { Position = mBeganPosition });
                Fire(new InputDrag { Position = touch.position, Delta = touch.position - mBeganPosition });
            }
        }

        private void UpdateDragging()
        {
            if (mTouches.Count == 0)
            {
                Fire(new InputDragEnd { Position = mCurrentPosition });
                ClearTouch();
                return;
            }

            var touch = mTouches[0];
            var delta = touch.position - mCurrentPosition;
            mCurrentPosition = touch.position;
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                Fire(new InputDragEnd { Position = touch.position });
                ClearTouch();
                return;
            }

            Fire(new InputDrag { Position = touch.position, Delta = delta });
        }

        private void UpdateZoom()
        {
            var a = mTouches[0].position;
            var b = mTouches[1].position;
            var distance = Vector2.Distance(a, b);
            if (mState != TouchState.Zooming)
            {
                if (mState == TouchState.Dragging)
                {
                    Fire(new InputDragEnd { Position = mCurrentPosition });
                }

                mState = TouchState.Zooming;
                mPreZoomDistance = distance;
                return;
            }

            var delta = distance - mPreZoomDistance;
            mPreZoomDistance = distance;
            if (Mathf.Abs(delta) > 0.01f)
            {
                Fire(new InputZoom { Delta = delta });
            }
        }

        private void FinishTouch(Vector2 position)
        {
            var elapsed = Time.unscaledTime - mBeganTime;
            var dragged = (position - mBeganPosition).sqrMagnitude >= SqrClickPixelThreshold;
            if (!dragged && (mEnableLongPress || elapsed <= 0.3f))
            {
                Fire(new InputClick { Position = position });
            }

            ClearTouch();
        }

        private bool IsOverUI(Vector2 position)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null)
            {
                return false;
            }

            if (mPointerEventData == null)
            {
                mPointerEventData = new PointerEventData(eventSystem);
            }

            mPointerEventData.Reset();
            mPointerEventData.position = position;
            mRaycastResults.Clear();
            eventSystem.RaycastAll(mPointerEventData, mRaycastResults);
            return mRaycastResults.Count > 0;
        }

        private void Fire<T>(T message)
        {
            if (App.Events != null)
            {
                App.Events.Emit(message);
            }
        }

        private void ClearTouch()
        {
            mState = TouchState.None;
            mBeganPosition = Vector2.zero;
            mCurrentPosition = Vector2.zero;
            mBeganTime = 0f;
            mPreZoomDistance = 0f;
            mTouches.Clear();
        }
    }
}
