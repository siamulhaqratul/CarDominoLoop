using System;
using UnityEngine;

namespace CarDominoLoop
{
    public class BoosterPickPopupView : PopupView
    {
        // =========================== CONSTANTS ===========================

        private const string PICK_BADGE_TEXT = "+1";

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Booster Options")]
        [SerializeField] private BoosterButtonView[] _options;

        // ============================ EVENTS =============================

        public event Action<BoosterType> OnBoosterPicked;

        // ======================= UNITY CALLBACKS =========================

        protected override void Awake()
        {
            base.Awake();
            foreach (BoosterButtonView option in _options)
            {
                option.OnClicked += type => OnBoosterPicked?.Invoke(type);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void Show(Func<BoosterType, bool> isUnlocked, Func<BoosterType, int> unlockLevelOf)
        {
            foreach (BoosterButtonView option in _options)
            {
                bool unlocked = isUnlocked(option.BoosterType);
                option.SetState(unlocked ? BoosterButtonState.Ready : BoosterButtonState.Locked, 1, unlockLevelOf(option.BoosterType));
                option.SetInteractable(unlocked);
                if (unlocked)
                {
                    option.SetBadgeText(PICK_BADGE_TEXT);
                }
            }

            Show();
        }
    }
}
