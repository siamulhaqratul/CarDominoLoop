using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class BottomBannerView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float SHEEN_CYCLE_SECONDS = 4.2f;
        private const float SHEEN_START_SECONDS = 2.6f;
        private const float SHEEN_SWEEP_SECONDS = 1.6f;
        private const float MIN_SHEEN_SPAN = 750f;
        private const float SHEEN_SPAN_OF_WIDTH = 0.65f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private RectTransform _sheen;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private RectTransform _rectTransform;
        private float _sheenTimer;

        // =========================== PROPERTIES ==========================

        public RectTransform RectTransform => _rectTransform != null ? _rectTransform : _rectTransform = (RectTransform)transform;
        public TextMeshProUGUI Text => _text;

        // ======================= UNITY CALLBACKS =========================

        private void Update()
        {
            _sheenTimer = (_sheenTimer + Time.unscaledDeltaTime) % SHEEN_CYCLE_SECONDS;
            float normalized = Mathf.Clamp01((_sheenTimer - SHEEN_START_SECONDS) / SHEEN_SWEEP_SECONDS);
            float span = Mathf.Max(MIN_SHEEN_SPAN, RectTransform.rect.width * SHEEN_SPAN_OF_WIDTH);
            _sheen.anchoredPosition = new Vector2(Mathf.Lerp(-span, span, normalized), 0f);
        }

        // ========================= PUBLIC METHODS ========================

        public void SetTitle(string formattedTitle)
        {
            _text.text = formattedTitle;
        }
    }
}
