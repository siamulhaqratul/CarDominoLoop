using UnityEngine;

namespace CarDominoLoop
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        // =================== PRIVATE/PROTECTED FIELDS ====================

        private RectTransform _rectTransform;
        private Rect _lastSafeArea;
        private Vector2Int _lastScreenSize;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _rectTransform = (RectTransform)transform;
            Apply();
        }

        private void Update()
        {
            bool screenChanged = Screen.width != _lastScreenSize.x || Screen.height != _lastScreenSize.y;
            if (screenChanged || Screen.safeArea != _lastSafeArea)
            {
                Apply();
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void Apply()
        {
            _lastSafeArea = Screen.safeArea;
            _lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0 || _lastSafeArea.width <= 0f || _lastSafeArea.height <= 0f)
            {
                _rectTransform.anchorMin = Vector2.zero;
                _rectTransform.anchorMax = Vector2.one;
                return;
            }

            _rectTransform.anchorMin = new Vector2(_lastSafeArea.xMin / Screen.width, _lastSafeArea.yMin / Screen.height);
            _rectTransform.anchorMax = new Vector2(_lastSafeArea.xMax / Screen.width, _lastSafeArea.yMax / Screen.height);
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
