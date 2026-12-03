using System;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    [RequireComponent(typeof(Button))]
    public class UIButtonSound : MonoBehaviour
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Tooltip("Play the shared click sound and haptic when this button is clicked.")]
        [SerializeField] private bool _playClickFeedback = true;

        // ============================ EVENTS =============================

        public static event Action OnAnyButtonClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            GetComponent<Button>().onClick.AddListener(HandleClicked);
        }

        // ========================= PRIVATE METHODS =======================

        private void HandleClicked()
        {
            if (_playClickFeedback)
            {
                OnAnyButtonClicked?.Invoke();
            }
        }
    }
}
