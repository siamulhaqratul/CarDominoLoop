using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    [CreateAssetMenu(fileName = "UITheme", menuName = "Ratul/Car Domino Loop/UI Theme")]
    public class UIThemeSO : ScriptableObject
    {
        // =========================== CONSTANTS ===========================

        public const string RESOURCE_PATH = "UI/UITheme";

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Brand Colours")]
        [Tooltip("Dark navy used for HUD pills, headings and outlines.")]
        [SerializeField] private Color _primary = new Color(0.15f, 0.18f, 0.35f);
        [Tooltip("Warm yellow for highlights, level badge and active states.")]
        [SerializeField] private Color _accent = new Color(1f, 0.78f, 0.22f);
        [Tooltip("Green for confirm / next actions.")]
        [SerializeField] private Color _positive = new Color(0.18f, 0.78f, 0.38f);
        [Tooltip("Red for fail states and retry.")]
        [SerializeField] private Color _negative = new Color(0.92f, 0.28f, 0.24f);
        [Tooltip("Blue for informational and ad buttons.")]
        [SerializeField] private Color _info = new Color(0.16f, 0.5f, 0.95f);

        [Header("Surfaces")]
        [SerializeField] private Color _cardBackground = new Color(0.97f, 0.96f, 1f);
        [SerializeField] private Color _surface = new Color(0.91f, 0.93f, 0.98f);
        [SerializeField] private Color _overlay = new Color(0.07f, 0.09f, 0.18f, 0.72f);
        [SerializeField] private Color _shadow = new Color(0.07f, 0.09f, 0.2f, 0.35f);
        [SerializeField] private Color _disabled = new Color(0.76f, 0.79f, 0.87f);

        [Header("Text Colours")]
        [SerializeField] private Color _textDark = new Color(0.15f, 0.18f, 0.35f);
        [SerializeField] private Color _textMuted = new Color(0.42f, 0.45f, 0.6f);
        [SerializeField] private Color _textLight = Color.white;

        [Header("Booster Colours")]
        [SerializeField] private Color _airLiftColor = new Color(0.27f, 0.55f, 1f);
        [SerializeField] private Color _addSlotColor = new Color(0.18f, 0.78f, 0.38f);
        [SerializeField] private Color _ejectColor = new Color(1f, 0.55f, 0.15f);

        [Header("Fonts")]
        [SerializeField] private TMP_FontAsset _fontRegular;
        [SerializeField] private TMP_FontAsset _fontSemiBold;
        [SerializeField] private TMP_FontAsset _fontBold;

        [Header("Type Scale (canvas units at 1080x1920)")]
        [SerializeField] private float _titleSize = 56f;
        [SerializeField] private float _headingSize = 40f;
        [SerializeField] private float _bodySize = 32f;
        [SerializeField] private float _captionSize = 24f;

        [Header("Panel Sprites (9-slice)")]
        [SerializeField] private Sprite _cardSprite;
        [SerializeField] private Sprite _cardBorderSprite;
        [SerializeField] private Sprite _cardShadowSprite;
        [SerializeField] private Sprite _buttonSprite;
        [SerializeField] private Sprite _buttonFlatSprite;
        [SerializeField] private Sprite _pillSprite;
        [SerializeField] private Sprite _pillBorderSprite;
        [SerializeField] private Sprite _badgeSprite;
        [SerializeField] private Sprite _badgeRingSprite;
        [SerializeField] private Sprite _whiteSprite;

        [Header("Icons")]
        [SerializeField] private List<UIIconEntry> _icons = new List<UIIconEntry>();

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private Dictionary<UIIconType, Sprite> _iconLookup;

        // =========================== PROPERTIES ==========================

        public Color Primary => _primary;
        public Color Accent => _accent;
        public Color Positive => _positive;
        public Color Negative => _negative;
        public Color Info => _info;
        public Color CardBackground => _cardBackground;
        public Color Surface => _surface;
        public Color Overlay => _overlay;
        public Color Shadow => _shadow;
        public Color Disabled => _disabled;
        public Color TextDark => _textDark;
        public Color TextMuted => _textMuted;
        public Color TextLight => _textLight;
        public Color AirLiftColor => _airLiftColor;
        public Color AddSlotColor => _addSlotColor;
        public Color EjectColor => _ejectColor;
        public TMP_FontAsset FontRegular => _fontRegular;
        public TMP_FontAsset FontSemiBold => _fontSemiBold;
        public TMP_FontAsset FontBold => _fontBold;
        public float TitleSize => _titleSize;
        public float HeadingSize => _headingSize;
        public float BodySize => _bodySize;
        public float CaptionSize => _captionSize;
        public Sprite CardSprite => _cardSprite;
        public Sprite CardBorderSprite => _cardBorderSprite;
        public Sprite CardShadowSprite => _cardShadowSprite;
        public Sprite ButtonSprite => _buttonSprite;
        public Sprite ButtonFlatSprite => _buttonFlatSprite;
        public Sprite PillSprite => _pillSprite;
        public Sprite PillBorderSprite => _pillBorderSprite;
        public Sprite BadgeSprite => _badgeSprite;
        public Sprite BadgeRingSprite => _badgeRingSprite;
        public Sprite WhiteSprite => _whiteSprite;
        public IReadOnlyList<UIIconEntry> Icons => _icons;

        // ======================= UNITY CALLBACKS =========================

        private void OnValidate()
        {
            _iconLookup = null;
        }

        // ========================= PUBLIC METHODS ========================

        public Sprite GetIcon(UIIconType type)
        {
            if (_iconLookup == null)
            {
                BuildIconLookup();
            }

            return _iconLookup.TryGetValue(type, out Sprite sprite) ? sprite : null;
        }

        public Color GetBoosterColor(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.AnyQueue:
                    return _airLiftColor;
                case BoosterType.AddSlot:
                    return _addSlotColor;
                case BoosterType.EjectCol:
                    return _ejectColor;
                default:
                    return _primary;
            }
        }

#if UNITY_EDITOR
        public void EditorAssign(
            TMP_FontAsset regular,
            TMP_FontAsset semiBold,
            TMP_FontAsset bold,
            Sprite card,
            Sprite cardBorder,
            Sprite cardShadow,
            Sprite button,
            Sprite buttonFlat,
            Sprite pill,
            Sprite pillBorder,
            Sprite badge,
            Sprite badgeRing,
            Sprite white,
            List<UIIconEntry> icons)
        {
            _fontRegular = regular;
            _fontSemiBold = semiBold;
            _fontBold = bold;
            _cardSprite = card;
            _cardBorderSprite = cardBorder;
            _cardShadowSprite = cardShadow;
            _buttonSprite = button;
            _buttonFlatSprite = buttonFlat;
            _pillSprite = pill;
            _pillBorderSprite = pillBorder;
            _badgeSprite = badge;
            _badgeRingSprite = badgeRing;
            _whiteSprite = white;
            _icons = icons;
            _iconLookup = null;
        }
#endif

        // ========================= PRIVATE METHODS =======================

        private void BuildIconLookup()
        {
            _iconLookup = new Dictionary<UIIconType, Sprite>();
            foreach (UIIconEntry entry in _icons)
            {
                if (entry != null && entry.Sprite != null)
                {
                    _iconLookup[entry.Type] = entry.Sprite;
                }
            }
        }
    }
}
