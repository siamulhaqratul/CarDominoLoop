using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class LevelCellView : MonoBehaviour
    {
        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private UIThemeSO _theme;
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private TextMeshProUGUI _label;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private int _levelIndex;

        // ============================ EVENTS =============================

        public event Action<int> OnClicked;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _button.onClick.AddListener(() => OnClicked?.Invoke(_levelIndex));
        }

        // ========================= PUBLIC METHODS ========================

        public void Setup(int levelIndex)
        {
            _levelIndex = levelIndex;
            _label.text = (levelIndex + 1).ToString();
        }

        public void SetState(bool isCurrent, bool isCleared)
        {
            _background.color = isCurrent ? _theme.Accent : isCleared ? _theme.Positive : _theme.Surface;
            _label.color = isCleared && !isCurrent ? _theme.TextLight : _theme.TextDark;
        }
    }
}
