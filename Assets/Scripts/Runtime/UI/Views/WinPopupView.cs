using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class WinPopupView : PopupView
    {
        // =========================== CONSTANTS ===========================

        private const float STAR_FIRST_DELAY = 0.22f;
        private const float STAR_STEP_DELAY = 0.16f;
        private const float STAR_POP_DURATION = 0.38f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Win Content")]
        [SerializeField] private Image[] _stars;
        [SerializeField] private TextMeshProUGUI _subtitleText;
        [SerializeField] private Button _nextButton;
        [SerializeField] private TextMeshProUGUI _nextLabel;
        [SerializeField] private Button _replayButton;

        // =========================== PROPERTIES ==========================

        public Image[] Stars => _stars;

        // ============================ EVENTS =============================

        public event Action OnNextClicked;
        public event Action OnReplayClicked;

        // ======================= UNITY CALLBACKS =========================

        protected override void Awake()
        {
            base.Awake();
            _nextButton.onClick.AddListener(() => OnNextClicked?.Invoke());
            _replayButton.onClick.AddListener(() => OnReplayClicked?.Invoke());
        }

        // ========================= PUBLIC METHODS ========================

        public void Setup(int levelNumber, int totalLevels)
        {
            bool isLast = levelNumber >= totalLevels;
            SetTitle(isLast ? $"ALL {totalLevels} CLEARED!" : "LEVEL CLEAR!");
            _subtitleText.text = isLast
                ? "You mastered every domino loop puzzle!"
                : $"Level {levelNumber} complete - ready for the next?";
            _nextLabel.text = isLast ? "PLAY AGAIN" : "NEXT LEVEL";
        }

        // ========================= PRIVATE METHODS =======================

        protected override void OnShown()
        {
            for (int i = 0; i < _stars.Length; i++)
            {
                Transform star = _stars[i].transform;
                star.DOKill();
                star.localScale = Vector3.zero;
                star.DOScale(1f, STAR_POP_DURATION)
                    .SetDelay(STAR_FIRST_DELAY + i * STAR_STEP_DELAY)
                    .SetEase(Ease.OutBack)
                    .SetUpdate(true)
                    .SetLink(star.gameObject);
            }
        }
    }
}
