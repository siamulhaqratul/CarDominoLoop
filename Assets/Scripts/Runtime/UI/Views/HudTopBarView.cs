using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class HudTopBarView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float PROGRESS_LERP_SPEED = 10f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Level Pill")]
        [Tooltip("Level pill; tapping it opens the testing level picker.")]
        [SerializeField] private Button _levelButton;
        [SerializeField] private TextMeshProUGUI _levelText;

        [Header("Actions")]
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _settingsButton;

        [Header("Progress")]
        [Tooltip("Fill rect whose anchorMax.x is driven by level progress.")]
        [SerializeField] private RectTransform _progressFill;
        [Tooltip("Parked / total cars label drawn on the progress bar.")]
        [SerializeField] private TextMeshProUGUI _progressLabel;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private float _targetProgress;
        private float _currentProgress;

        // ============================ EVENTS =============================

        public event Action OnLevelClicked;
        public event Action OnRestartClicked;
        public event Action OnSettingsClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _levelButton.onClick.AddListener(() => OnLevelClicked?.Invoke());
            _restartButton.onClick.AddListener(() => OnRestartClicked?.Invoke());
            _settingsButton.onClick.AddListener(() => OnSettingsClicked?.Invoke());
        }

        private void Update()
        {
            if (Mathf.Approximately(_currentProgress, _targetProgress))
            {
                return;
            }

            _currentProgress = Mathf.Lerp(_currentProgress, _targetProgress, Time.unscaledDeltaTime * PROGRESS_LERP_SPEED);
            ApplyProgress();
        }

        // ========================= PUBLIC METHODS ========================

        public void SetLevel(int levelNumber)
        {
            _levelText.text = $"Level {levelNumber}";
        }

        public void SetProgress(float normalized, bool immediate)
        {
            _targetProgress = Mathf.Clamp01(normalized);
            if (immediate)
            {
                _currentProgress = _targetProgress;
                ApplyProgress();
            }
        }

        public void SetProgressCounts(int parked, int total)
        {
            _progressLabel.text = $"{parked} / {total}";
        }

        // ========================= PRIVATE METHODS =======================

        private void ApplyProgress()
        {
            _progressFill.anchorMax = new Vector2(_currentProgress, 1f);
            _progressFill.gameObject.SetActive(_currentProgress > 0.01f);
        }
    }
}
