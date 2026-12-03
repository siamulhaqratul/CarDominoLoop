using System;
using UnityEngine;

namespace CarDominoLoop
{
    [Serializable]
    public class UIIconEntry
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Tooltip("Which icon this entry provides.")]
        [SerializeField] private UIIconType _type;

        [Tooltip("Sprite used for this icon. Swap for the artist's version without code changes.")]
        [SerializeField] private Sprite _sprite;

        // ========================= INITIALIZE METHODS ========================

        public UIIconEntry(UIIconType type, Sprite sprite)
        {
            _type = type;
            _sprite = sprite;
        }

        // =========================== PROPERTIES ==========================

        public UIIconType Type => _type;
        public Sprite Sprite => _sprite;
    }
}
