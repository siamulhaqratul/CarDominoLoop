using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class PopupView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float SHOW_FADE_DURATION = 0.18f;
        private const float SHOW_SCALE_DURATION = 0.32f;
        private const float SHOW_START_SCALE = 0.85f;
        private const float HIDE_DURATION = 0.14f;
        private const float HIDE_END_SCALE = 0.92f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Popup Frame")]
        [Tooltip("Card root; scaled to fit small screens.")]
        [SerializeField] private RectTransform _card;
        [Tooltip("Title text on the ribbon header.")]
        [SerializeField] private TextMeshProUGUI _titleText;
        [Tooltip("Optional close (X) button.")]
        [SerializeField] private Button _closeButton;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CanvasGroup _canvasGroup;
        private Sequence _sequence;
        private float _fitScale = 1f;
        private bool _isOpen;

        // =========================== PROPERTIES ==========================

        public bool IsOpen => _isOpen;
        public RectTransform Card => _card;

        // ============================ EVENTS =============================

        public event Action OnCloseClicked;

        // ======================= UNITY CALLBACKS =========================

        protected virtual void Awake()
        {
            EnsureCanvasGroup();
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(HandleCloseClicked);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public virtual void Show()
        {
            _isOpen = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            EnsureCanvasGroup();

            _sequence?.Kill();
            _canvasGroup.alpha = 0f;
            _canvasGroup.blocksRaycasts = true;
            _card.localScale = Vector3.one * (_fitScale * SHOW_START_SCALE);
            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Join(DOTween.To(() => _canvasGroup.alpha, value => _canvasGroup.alpha = value, 1f, SHOW_FADE_DURATION))
                .Join(_card.DOScale(_fitScale, SHOW_SCALE_DURATION).SetEase(Ease.OutBack));
            OnShown();
        }

        public virtual void Hide()
        {
            if (!_isOpen)
            {
                return;
            }

            _isOpen = false;
            if (!gameObject.activeInHierarchy)
            {
                HideImmediate();
                return;
            }

            EnsureCanvasGroup();
            _sequence?.Kill();
            _canvasGroup.blocksRaycasts = false;
            _sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject)
                .Join(DOTween.To(() => _canvasGroup.alpha, value => _canvasGroup.alpha = value, 0f, HIDE_DURATION))
                .Join(_card.DOScale(_fitScale * HIDE_END_SCALE, HIDE_DURATION).SetEase(Ease.InQuad))
                .OnComplete(HideImmediate);
        }

        public void HideImmediate()
        {
            _sequence?.Kill();
            _isOpen = false;
            if (_canvasGroup != null)
            {
                _canvasGroup.alpha = 1f;
                _canvasGroup.blocksRaycasts = true;
            }

            _card.localScale = Vector3.one * _fitScale;
            gameObject.SetActive(false);
        }

        public void SetTitle(string title)
        {
            _titleText.text = title;
        }

        public void FitCard(float maxWidth, float maxHeight, float minScale)
        {
            Vector2 size = _card.sizeDelta;
            float scale = Mathf.Min(maxWidth / Mathf.Max(1f, size.x), maxHeight / Mathf.Max(1f, size.y));
            _fitScale = Mathf.Clamp(scale, minScale, 1f);
            _card.localScale = Vector3.one * _fitScale;
        }

        // ========================= PRIVATE METHODS =======================

        protected virtual void OnShown()
        {
        }

        private void EnsureCanvasGroup()
        {
            if (_canvasGroup == null)
            {
                _canvasGroup = GetComponent<CanvasGroup>();
                if (_canvasGroup == null)
                {
                    _canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }
        }

        private void HandleCloseClicked()
        {
            Hide();
            OnCloseClicked?.Invoke();
        }
    }
}
