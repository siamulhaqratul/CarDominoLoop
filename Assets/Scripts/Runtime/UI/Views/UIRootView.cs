using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class UIRootView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        public const float BANNER_HEIGHT_PORTRAIT = 165f;
        public const float BANNER_HEIGHT_LANDSCAPE = 94f;
        public const float DOCK_GAP_ABOVE_BANNER = 21f;
        public const float DOCK_HEIGHT = 164f;
        public const float HINT_GAP_ABOVE_DOCK = 16f;

        private const float HUD_SCALE_LANDSCAPE = 0.78f;
        private const float DOCK_SCALE_LANDSCAPE = 0.74f;
        private const float BANNER_FONT_PORTRAIT = 56f;
        private const float BANNER_FONT_LANDSCAPE = 38f;
        private const float POPUP_MARGIN = 60f;
        private const float POPUP_MIN_SCALE = 0.35f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Canvas")]
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasScaler _canvasScaler;
        [SerializeField] private RectTransform _safeArea;

        [Header("HUD")]
        [SerializeField] private HudTopBarView _topBar;
        [SerializeField] private BoosterDockView _boosterDock;
        [SerializeField] private TargetHintView _targetHint;
        [SerializeField] private BottomBannerView _bottomBanner;

        [Header("Popups")]
        [SerializeField] private WinPopupView _winPopup;
        [SerializeField] private LosePopupView _losePopup;
        [SerializeField] private BoosterPickPopupView _boosterPickPopup;
        [SerializeField] private MilestonePopupView _milestonePopup;
        [SerializeField] private SettingsPopupView _settingsPopup;
        [SerializeField] private LevelPickerPopupView _levelPickerPopup;

        // =========================== PROPERTIES ==========================

        public Canvas Canvas => _canvas;
        public CanvasScaler CanvasScaler => _canvasScaler;
        public HudTopBarView TopBar => _topBar;
        public BoosterDockView BoosterDock => _boosterDock;
        public TargetHintView TargetHint => _targetHint;
        public BottomBannerView BottomBanner => _bottomBanner;
        public WinPopupView WinPopup => _winPopup;
        public LosePopupView LosePopup => _losePopup;
        public BoosterPickPopupView BoosterPickPopup => _boosterPickPopup;
        public MilestonePopupView MilestonePopup => _milestonePopup;
        public SettingsPopupView SettingsPopup => _settingsPopup;
        public LevelPickerPopupView LevelPickerPopup => _levelPickerPopup;

        // ========================= PUBLIC METHODS ========================

        public void HideAllPopups()
        {
            _winPopup.HideImmediate();
            _losePopup.HideImmediate();
            _boosterPickPopup.HideImmediate();
            _milestonePopup.HideImmediate();
            _settingsPopup.HideImmediate();
            _levelPickerPopup.HideImmediate();
        }

        public bool IsAnyPopupOpen()
        {
            return _winPopup.IsOpen || _losePopup.IsOpen || _boosterPickPopup.IsOpen
                || _milestonePopup.IsOpen || _settingsPopup.IsOpen || _levelPickerPopup.IsOpen;
        }

        public void ApplyLayout(bool isLandscape, float canvasWidth, float canvasHeight, float bottomInsetCanvas)
        {
            float bannerHeight = isLandscape ? BANNER_HEIGHT_LANDSCAPE : BANNER_HEIGHT_PORTRAIT;
            RectTransform banner = _bottomBanner.RectTransform;
            banner.offsetMax = new Vector2(banner.offsetMax.x, bannerHeight + bottomInsetCanvas);
            _bottomBanner.Text.fontSize = isLandscape ? BANNER_FONT_LANDSCAPE : BANNER_FONT_PORTRAIT;
            _bottomBanner.Text.rectTransform.offsetMin = new Vector2(_bottomBanner.Text.rectTransform.offsetMin.x, bottomInsetCanvas);

            _topBar.transform.localScale = Vector3.one * (isLandscape ? HUD_SCALE_LANDSCAPE : 1f);

            float dockScale = isLandscape ? DOCK_SCALE_LANDSCAPE : 1f;
            RectTransform dock = (RectTransform)_boosterDock.transform;
            dock.localScale = Vector3.one * dockScale;
            dock.anchoredPosition = new Vector2(dock.anchoredPosition.x, bannerHeight + DOCK_GAP_ABOVE_BANNER);

            RectTransform hint = (RectTransform)_targetHint.transform;
            hint.anchoredPosition = new Vector2(hint.anchoredPosition.x, bannerHeight + DOCK_GAP_ABOVE_BANNER + DOCK_HEIGHT * dockScale + HINT_GAP_ABOVE_DOCK);

            float maxWidth = canvasWidth - POPUP_MARGIN;
            float maxHeight = canvasHeight - POPUP_MARGIN;
            PopupView[] popups = { _winPopup, _losePopup, _boosterPickPopup, _milestonePopup, _settingsPopup, _levelPickerPopup };
            foreach (PopupView popup in popups)
            {
                popup.FitCard(maxWidth, maxHeight, POPUP_MIN_SCALE);
            }
        }
    }
}
