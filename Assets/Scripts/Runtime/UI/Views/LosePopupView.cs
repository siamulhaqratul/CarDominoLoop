using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class LosePopupView : PopupView
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Lose Content")]
        [SerializeField] private TextMeshProUGUI _reasonText;
        [Tooltip("Rewarded-ad continue button; hidden once the continue is used.")]
        [SerializeField] private Button _continueButton;
        [SerializeField] private Button _retryButton;

        // ============================ EVENTS =============================

        public event Action OnContinueClicked;
        public event Action OnRetryClicked;

        // ======================= UNITY CALLBACKS =========================

        protected override void Awake()
        {
            base.Awake();
            _continueButton.onClick.AddListener(() => OnContinueClicked?.Invoke());
            _retryButton.onClick.AddListener(() => OnRetryClicked?.Invoke());
        }

        // ========================= PUBLIC METHODS ========================

        public void Setup(bool canContinue)
        {
            _continueButton.gameObject.SetActive(canContinue);
            _reasonText.text = canContinue
                ? "The loop is full. Watch an ad to continue with a booster of your choice."
                : "The conveyor loop is full with no matching lanes.";
        }
    }
}
