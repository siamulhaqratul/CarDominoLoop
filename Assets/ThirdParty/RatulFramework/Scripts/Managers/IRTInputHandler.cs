using UnityEngine;

public interface IRTInputHandler
{

    #region Events

    public virtual void OnTouchStart(Vector2 screenPosition) { Debug.LogError($"OnTouchStart: {screenPosition}"); }
    public virtual void OnTouchHold(Vector2 screenPosition) { Debug.LogError($"OnTouchHold: {screenPosition}"); }
    public virtual void OnDragStart(Vector2 screenPosition) { Debug.LogError($"OnDragStart: {screenPosition}"); }
    public virtual void OnDragging(Vector2 screenPosition) { Debug.LogError($"OnDragging: {screenPosition}"); }
    public virtual void OnTouchEnd(Vector2 screenPosition) { Debug.LogError($"OnTouchEnd: {screenPosition}"); }

    public virtual void OnSingleTap(Vector2 screenPosition) { Debug.LogError($"On Single Tap: {screenPosition}"); }

    public virtual void OnSwipeLeft() { Debug.LogError($"Swipe Left Detected"); }
    public virtual void OnSwipeRight() { Debug.LogError($"Swipe Right Detected"); }
    public virtual void OnSwipeUp() { Debug.LogError($"Swipe Up Detected"); }
    public virtual void OnSwipeDown() { Debug.LogError($"Swipe Down Detected"); }

    public virtual void OnZoomIn(float delta) { Debug.LogError($"OnZoomIn: {delta}"); }
    public virtual void OnZoomOut(float delta) { Debug.LogError($"OnZoomOut: {delta}"); }

    public virtual void OnRotateDrag(float delta) { Debug.LogError($"OnRotateDrag: {delta}"); }

    #endregion

}
