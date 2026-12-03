using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class MilestonePopupView : PopupView
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Milestone Content")]
        [SerializeField] private Image _iconDisc;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _headlineText;
        [SerializeField] private TextMeshProUGUI _descriptionText;
        [SerializeField] private Button _confirmButton;

        // ============================ EVENTS =============================

        public event Action OnConfirmed;

        // ======================= UNITY CALLBACKS =========================

        protected override void Awake()
        {
            base.Awake();
            _confirmButton.onClick.AddListener(HandleConfirm);
        }

        // ========================= PUBLIC METHODS ========================

        public void Setup(string headline, string description, Sprite icon, Color discColor, Color iconColor)
        {
            _headlineText.text = headline;
            _descriptionText.text = description;
            _icon.sprite = icon;
            _icon.color = iconColor;
            _iconDisc.color = discColor;
            _iconDisc.gameObject.SetActive(icon != null);
        }

        // ========================= PRIVATE METHODS =======================

        private void HandleConfirm()
        {
            Hide();
            OnConfirmed?.Invoke();
        }
    }
}
