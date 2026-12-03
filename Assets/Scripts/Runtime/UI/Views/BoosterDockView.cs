using System;
using UnityEngine;

namespace CarDominoLoop
{
    public class BoosterDockView : MonoBehaviour
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private BoosterButtonView[] _buttons;

        // ============================ EVENTS =============================

        public event Action<BoosterType> OnBoosterClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            foreach (BoosterButtonView button in _buttons)
            {
                button.OnClicked += type => OnBoosterClicked?.Invoke(type);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public BoosterButtonView GetButton(BoosterType type)
        {
            foreach (BoosterButtonView button in _buttons)
            {
                if (button.BoosterType == type)
                {
                    return button;
                }
            }

            return null;
        }
    }
}
