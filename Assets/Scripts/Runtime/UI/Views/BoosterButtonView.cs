using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class BoosterButtonView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float EMPTY_ICON_ALPHA = 0.6f;

        // ========================= READONLY FIELDS ======================

        private readonly Color _mutedDisc = new Color(0.55f, 0.58f, 0.71f);

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Data")]
        [SerializeField] private UIThemeSO _theme;
        [SerializeField] private BoosterType _boosterType;
        [SerializeField] private UIIconType _iconType;

        [Header("Parts")]
        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Image _disc;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image _badge;
        [SerializeField] private TextMeshProUGUI _badgeText;

        // ============================ EVENTS =============================

        public event Action<BoosterType> OnClicked;

        // =========================== PROPERTIES ==========================

        public BoosterType BoosterType => _boosterType;

        // ======================= UNITY CALLBACKS =========================

        private void Awake()
        {
            _button.onClick.AddListener(() => OnClicked?.Invoke(_boosterType));
        }

        // ========================= PUBLIC METHODS ========================

        public void SetState(BoosterButtonState state, int charges, int unlockLevel)
        {
            Color boosterColor = _theme.GetBoosterColor(_boosterType);
            bool usable = state == BoosterButtonState.Ready || state == BoosterButtonState.Active;

            _background.color = state == BoosterButtonState.Active ? _theme.Accent : usable ? Color.white : _theme.Disabled;
            _disc.color = usable ? boosterColor : _mutedDisc;
            _icon.sprite = _theme.GetIcon(state == BoosterButtonState.Locked ? UIIconType.Lock : _iconType);
            _icon.color = state == BoosterButtonState.Empty ? new Color(1f, 1f, 1f, EMPTY_ICON_ALPHA) : _theme.TextLight;
            _label.color = usable ? _theme.TextDark : _theme.TextMuted;

            switch (state)
            {
                case BoosterButtonState.Locked:
                    SetBadge(_theme.Accent, _theme.TextDark, $"L{unlockLevel}");
                    break;
                case BoosterButtonState.Empty:
                    SetBadge(_mutedDisc, _theme.TextLight, "0");
                    break;
                default:
                    SetBadge(_theme.Positive, _theme.TextLight, charges.ToString());
                    break;
            }
        }

        public void SetInteractable(bool interactable)
        {
            _button.interactable = interactable;
        }

        public void SetBadgeText(string text)
        {
            _badgeText.text = text;
        }

        // ========================= PRIVATE METHODS =======================

        private void SetBadge(Color background, Color textColor, string text)
        {
            _badge.color = background;
            _badgeText.color = textColor;
            _badgeText.text = text;
        }
    }
}
