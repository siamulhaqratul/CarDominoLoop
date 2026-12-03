using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class TargetHintView : MonoBehaviour
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private TextMeshProUGUI _text;
        [SerializeField] private Button _cancelButton;

        // ============================ EVENTS =============================

        public event Action OnCancelClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _cancelButton.onClick.AddListener(() => OnCancelClicked?.Invoke());
        }

        // ========================= PUBLIC METHODS ========================

        public void Show(string message)
        {
            _text.text = message;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
