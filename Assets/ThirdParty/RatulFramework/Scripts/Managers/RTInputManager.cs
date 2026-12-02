using System;
using System.Collections.Generic;
using UnityEngine;

public class RTInputManager : MonoBehaviour
{
    #region Events

    public Action<Vector2> OnTouchStart;
    public Action<Vector2> OnTouchHold;
    public Action<Vector2> OnDragStart;
    public Action<Vector2> OnDragging;
    public Action<Vector2> OnTouchEnd;

    public Action<Vector2> OnSingleTap;

    public Action OnSwipeLeft;
    public Action OnSwipeRight;
    public Action OnSwipeUp;
    public Action OnSwipeDown;

    public Action<float> OnZoomIn;
    public Action<float> OnZoomOut;

    public Action<float> OnRotateDrag;

    #endregion

    [Header("Tap")]
    [SerializeField] float tapTime = 0.25f;
    [SerializeField] float doubleTapDelay = 0.35f;

    [Header("Drag")]
    [SerializeField] float dragThreshold = 10f;

    [Header("Swipe")]
    [SerializeField] float swipeThreshold = 80f;

    private bool dragging;
    private Vector2 startPos;
    private Vector2 lastPos;
    private float startTime;

    private int tapCount;
    private float lastTapTime;

    private float lastPinchDistance;
    private float lastRotationAngle;

    List<IRTInputHandler> inputHandlers = new List<IRTInputHandler>();

    public void RegisterInputHandler(IRTInputHandler handler)
    {
        if (!inputHandlers.Contains(handler))
        {
            inputHandlers.Add(handler);
            OnTouchStart += handler.OnTouchStart;
            OnTouchHold += handler.OnTouchHold;
            OnDragStart += handler.OnDragStart;
            OnDragging += handler.OnDragging;
            OnTouchEnd += handler.OnTouchEnd;
            OnSingleTap += handler.OnSingleTap;
            OnSwipeLeft += handler.OnSwipeLeft;
            OnSwipeRight += handler.OnSwipeRight;
            OnSwipeUp += handler.OnSwipeUp;
            OnSwipeDown += handler.OnSwipeDown;
            OnZoomIn += handler.OnZoomIn;
            OnZoomOut += handler.OnZoomOut;
            OnRotateDrag += handler.OnRotateDrag;
        }
    }

    public void UnregisterInputHandler(IRTInputHandler handler)
    {
        if (inputHandlers.Contains(handler))
        {
            inputHandlers.Remove(handler);
            OnTouchStart -= handler.OnTouchStart;
            OnTouchHold -= handler.OnTouchHold;
            OnDragStart -= handler.OnDragStart;
            OnDragging -= handler.OnDragging;
            OnTouchEnd -= handler.OnTouchEnd;
            OnSingleTap -= handler.OnSingleTap;
            OnSwipeLeft -= handler.OnSwipeLeft;
            OnSwipeRight -= handler.OnSwipeRight;
            OnSwipeUp -= handler.OnSwipeUp;
            OnSwipeDown -= handler.OnSwipeDown;
            OnZoomIn -= handler.OnZoomIn;
            OnZoomOut -= handler.OnZoomOut;
            OnRotateDrag -= handler.OnRotateDrag;
        }
    }

    private void OnDisable()
    {
        foreach (var handler in inputHandlers)
        {
            UnregisterInputHandler(handler);
        }
    }

    void Update()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        HandleMouse();
#endif

        HandleTouch();

        ProcessTapTimeout();
    }

    #region Mouse

    void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0))
        {
            BeginPointer(Input.mousePosition);
        }

        if (Input.GetMouseButton(0))
        {
            MovePointer(Input.mousePosition);
        }

        if (Input.GetMouseButtonUp(0))
        {
            EndPointer(Input.mousePosition);
        }
    }

    #endregion

    #region Touch

    void HandleTouch()
    {
        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            switch (touch.phase)
            {
                case TouchPhase.Began:
                    BeginPointer(touch.position);
                    break;

                case TouchPhase.Moved:
                case TouchPhase.Stationary:
                    MovePointer(touch.position);
                    break;

                case TouchPhase.Ended:
                case TouchPhase.Canceled:
                    EndPointer(touch.position);
                    break;
            }
        }

        if (Input.touchCount == 2)
        {
            HandlePinchAndRotate();
        }
    }

    #endregion

    #region Pointer

    void BeginPointer(Vector2 position)
    {
        startPos = position;
        lastPos = position;
        startTime = Time.time;
        dragging = false;
        OnTouchStart?.Invoke(position);
    }

    void MovePointer(Vector2 position)
    {
        Vector2 delta = position - lastPos;

        if (!dragging)
        {
            if (delta.magnitude > dragThreshold)
            {
                dragging = true;
                OnDragStart?.Invoke(position);
            }
        }

        if (dragging)
        {
            OnDragging?.Invoke(delta);
        }
        else
        {
            OnTouchHold?.Invoke(position);
        }

        lastPos = position;
    }

    void EndPointer(Vector2 position)
    {
        if (dragging)
        {
            OnTouchEnd?.Invoke(position);
            DetectSwipe(position);
        }
        else
        {
            DetectTap();
        }

        dragging = false;
    }

    #endregion

    #region Tap

    void DetectTap()
    {
        if (Time.time - startTime > tapTime)
            return;

        tapCount++;
        lastTapTime = Time.time;
    }

    void ProcessTapTimeout()
    {
        if (tapCount == 0)
            return;

        if (Time.time - lastTapTime < doubleTapDelay)
            return;

        switch (tapCount)
        {
            case 1:
                OnSingleTap?.Invoke(Input.mousePosition);
                break;
        }

        tapCount = 0;
    }

    #endregion

    #region Swipe

    void DetectSwipe(Vector2 endPos)
    {
        Vector2 delta = endPos - startPos;

        if (delta.magnitude < swipeThreshold)
            return;

        if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
        {
            if (delta.x > 0)
                OnSwipeRight?.Invoke();
            else
                OnSwipeLeft?.Invoke();
        }
        else
        {
            if (delta.y > 0)
                OnSwipeUp?.Invoke();
            else
                OnSwipeDown?.Invoke();
        }
    }

    #endregion

    #region Pinch

    void HandlePinchAndRotate()
    {
        Touch t0 = Input.GetTouch(0);
        Touch t1 = Input.GetTouch(1);

        Vector2 p0 = t0.position;
        Vector2 p1 = t1.position;

        float currentDistance = Vector2.Distance(p0, p1);

        if (lastPinchDistance != 0)
        {
            float delta = currentDistance - lastPinchDistance;

            if (delta > 0)
                OnZoomIn?.Invoke(delta);

            else if (delta < 0)
                OnZoomOut?.Invoke(-delta);
        }

        lastPinchDistance = currentDistance;

        float angle = Mathf.Atan2(
            p1.y - p0.y,
            p1.x - p0.x) * Mathf.Rad2Deg;

        if (lastRotationAngle != 0)
        {
            float deltaAngle = Mathf.DeltaAngle(lastRotationAngle, angle);
            OnRotateDrag?.Invoke(deltaAngle);
        }

        lastRotationAngle = angle;

        if (t0.phase == TouchPhase.Ended ||
            t1.phase == TouchPhase.Ended ||
            t0.phase == TouchPhase.Canceled ||
            t1.phase == TouchPhase.Canceled)
        {
            lastPinchDistance = 0;
            lastRotationAngle = 0;
        }
    }

    #endregion
}