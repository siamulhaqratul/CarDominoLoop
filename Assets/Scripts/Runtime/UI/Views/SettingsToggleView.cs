using System;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class SettingsToggleView : MonoBehaviour
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private UIThemeSO _theme;
        [SerializeField] private UIIconType _onIcon;
        [SerializeField] private UIIconType _offIcon;
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Image _icon;

        // ============================ EVENTS =============================

        public event Action OnClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _button.onClick.AddListener(() => OnClicked?.Invoke());
        }

        // ========================= PUBLIC METHODS ========================

        public void SetOn(bool isOn)
        {
            _background.color = isOn ? _theme.Positive : _theme.Disabled;
            _icon.sprite = _theme.GetIcon(isOn ? _onIcon : _offIcon);
            _icon.color = isOn ? _theme.TextLight : _theme.TextMuted;
        }
    }
}
