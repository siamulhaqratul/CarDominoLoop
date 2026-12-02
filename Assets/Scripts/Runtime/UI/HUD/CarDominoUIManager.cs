using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class CarDominoUIManager : RTObject
    {
        // =========================== CONSTANTS ===========================

        private const int REFERENCE_WIDTH = 1080;
        private const int REFERENCE_HEIGHT = 1920;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private TMP_FontAsset _fontAsset;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private Canvas _canvas;
        private CanvasScaler _canvasScaler;
        private Sprite _whiteSprite;

        private RectTransform _topHudRect;
        private RectTransform _levelPickerBtnRect;
        private RectTransform _rightActionsRect;
        private RectTransform _progressWrapRect;
        private RectTransform _bottomBannerRect;
        private RectTransform _bannerTextRect;
        private RectTransform _boosterDockRect;
        private RectTransform _targetHintRect;

        private RectTransform _milestoneCard;
        private RectTransform _winCard;
        private RectTransform _loseCard;
        private RectTransform _levelPickerCard;

        private int _lastScreenW = -1;
        private int _lastScreenH = -1;
        private Rect _lastSafeArea;
        private bool _lastDockVisible;

        private TextMeshProUGUI _lvlBadgeText;
        private TextMeshProUGUI _lvlCountText;
        private Image _hapticsBtnBg;
        private Image _soundBtnBg;
        private RectTransform _progressFillRect;
        private float _targetProgress;
        private float _currentProgress;

        private TextMeshProUGUI _bannerText;
        private RectTransform _bannerSheenRect;
        private float _sheenTimer;

        private GameObject _boosterDock;
        private GameObject _targetHintObj;
        private TextMeshProUGUI _targetHintText;
        private BoosterButtonRefs _airLiftBtn;
        private BoosterButtonRefs _addSlotBtn;
        private BoosterButtonRefs _ejectBtn;

        private Sprite _airLiftSprite;
        private Sprite _addSlotSprite;
        private Sprite _ejectSprite;
        private Sprite _lockSprite;
        private Sprite _linkedSprite;
        private Sprite _mysterySprite;
        private Sprite _shutterSprite;

        private GameObject _milestoneModal;
        private Image _milestoneIconImage;
        private TextMeshProUGUI _milestoneTitleText;
        private TextMeshProUGUI _milestoneDescText;

        private GameObject _winModal;
        private TextMeshProUGUI _winTitleText;
        private TextMeshProUGUI _winSubText;
        private TextMeshProUGUI _winNextBtnText;

        private GameObject _loseModal;
        private GameObject _levelPickerModal;
        private readonly List<Image> _levelCellBgs = new List<Image>();

        private int _currentLevelIndex;
        private int _totalLevels = 30;
        private HashSet<int> _clearedLevels = new HashSet<int>();

        // ============================ EVENTS =============================

        public event Action OnRestartClicked;
        public event Action OnSoundToggleClicked;
        public event Action OnHapticsToggleClicked;
        public event Action OnNextLevelClicked;
        public event Action<int> OnSelectLevelClicked;
        public event Action<BoosterType> OnBoosterClicked;

        // ======================= UNITY CALLBACKS =========================

        public override void Awake()
        {
            base.Awake();
            BuildUiHierarchyIfNeeded();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH || Screen.safeArea != _lastSafeArea)
            {
                ApplyResponsiveLayout(false);
            }

            if (_progressFillRect != null)
            {
                _currentProgress = Mathf.Lerp(_currentProgress, _targetProgress, Time.unscaledDeltaTime * 10f);
                _progressFillRect.anchorMax = new Vector2(Mathf.Clamp01(_currentProgress), 1f);
            }

            if (_bannerSheenRect != null)
            {
                _sheenTimer = (_sheenTimer + Time.unscaledDeltaTime) % 4.2f;
                float norm = Mathf.Clamp01((_sheenTimer - 2.6f) / 1.6f);
                float span = _bottomBannerRect != null ? Mathf.Max(750f, _bottomBannerRect.rect.width * 0.65f) : 750f;
                float x = Mathf.Lerp(-span, span, norm);
                _bannerSheenRect.anchoredPosition = new Vector2(x, 0f);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void BindLevelInfo(int levelIndex, int totalLevels, string levelTitle, HashSet<int> clearedLevels)
        {
            BuildUiHierarchyIfNeeded();
            _currentLevelIndex = levelIndex;
            _totalLevels = Mathf.Max(1, totalLevels);
            _clearedLevels = clearedLevels ?? new HashSet<int>();

            _lvlBadgeText.text = $"LVL {levelIndex + 1}";
            _lvlCountText.text = $"{levelIndex + 1} / {_totalLevels}";
            _bannerText.text = FormatBannerTitle(levelTitle);

            SetProgress(0f, true);
            HideAllModals();
        }

        public void SetProgress(float normalized, bool immediate = false)
        {
            _targetProgress = Mathf.Clamp01(normalized);
            if (immediate && _progressFillRect != null)
            {
                _currentProgress = _targetProgress;
                _progressFillRect.anchorMax = new Vector2(_currentProgress, 1f);
            }
        }

        public void UpdateToggleStates(bool soundOn, bool hapticsOn)
        {
            if (_soundBtnBg != null)
            {
                _soundBtnBg.color = soundOn ? Color.white : new Color(0.78f, 0.81f, 0.89f);
            }

            if (_hapticsBtnBg != null)
            {
                _hapticsBtnBg.color = hapticsOn ? Color.white : new Color(0.78f, 0.81f, 0.89f);
            }
        }

        public void UpdateBoosterDock(CarDominoSimulation sim)
        {
            BuildUiHierarchyIfNeeded();
            if (sim == null)
            {
                return;
            }

            bool showDock = sim.IsBoosterUnlocked(BoosterType.AnyQueue);
            _boosterDock.SetActive(showDock);

            UpdateSingleBooster(_airLiftBtn, sim.IsBoosterUnlocked(BoosterType.AnyQueue), sim.GetBoosterCharges(BoosterType.AnyQueue),
                sim.ActiveBooster == BoosterType.AnyQueue, _airLiftSprite, 7);
            UpdateSingleBooster(_addSlotBtn, sim.IsBoosterUnlocked(BoosterType.AddSlot), sim.GetBoosterCharges(BoosterType.AddSlot),
                sim.ActiveBooster == BoosterType.AddSlot, _addSlotSprite, 14);
            UpdateSingleBooster(_ejectBtn, sim.IsBoosterUnlocked(BoosterType.EjectCol), sim.GetBoosterCharges(BoosterType.EjectCol),
                sim.ActiveBooster == BoosterType.EjectCol, _ejectSprite, 22);

            if (sim.ActiveBooster == BoosterType.AnyQueue)
            {
                _targetHintText.text = "TAP ANY CAR IN BOTTOM QUEUE";
                _targetHintObj.SetActive(true);
            }
            else if (sim.ActiveBooster == BoosterType.EjectCol)
            {
                _targetHintText.text = "TAP ANY OPEN PARKING LANE";
                _targetHintObj.SetActive(true);
            }
            else
            {
                _targetHintObj.SetActive(false);
            }

            if (_lastDockVisible != showDock)
            {
                _lastDockVisible = showDock;
                ApplyResponsiveLayout(true);
            }
        }

        public void GetPlayfieldNormalizedMargins(bool dockVisible, out float topMargin, out float bottomMargin, out float leftMargin, out float rightMargin)
        {
            BuildUiHierarchyIfNeeded();
            ComputeResponsiveMetrics(
                out float canvasW,
                out float canvasH,
                out bool isLandscape,
                out float topInset,
                out float bottomInset,
                out float leftInset,
                out float rightInset);

            bool compactProgressInTopRow = isLandscape && (canvasW - leftInset - rightInset) >= 1120f;
            float topUiCanvas = topInset + (isLandscape ? (compactProgressInTopRow ? 98f : 132f) : 170f);
            float bottomUiCanvas = bottomInset + (isLandscape
                ? (dockVisible ? 222f : 106f)
                : (dockVisible ? 336f : 172f));

            topMargin = Mathf.Clamp(topUiCanvas / canvasH, 0.04f, 0.42f);
            bottomMargin = Mathf.Clamp(bottomUiCanvas / canvasH, 0.04f, 0.45f);
            leftMargin = Mathf.Clamp(leftInset / canvasW, 0f, 0.25f);
            rightMargin = Mathf.Clamp(rightInset / canvasW, 0f, 0.25f);
        }

        public void ShowMilestoneModal(string milestoneKey, string title, string description)
        {
            BuildUiHierarchyIfNeeded();
            _milestoneTitleText.text = title;
            _milestoneDescText.text = description;
            Sprite icon = GetSpriteForMilestone(milestoneKey);
            _milestoneIconImage.sprite = icon;
            _milestoneIconImage.gameObject.SetActive(icon != null);
            _milestoneModal.SetActive(true);
        }

        public void ShowWinModal(int levelIndex, int totalLevels)
        {
            BuildUiHierarchyIfNeeded();
            bool isLast = levelIndex >= totalLevels - 1;
            _winTitleText.text = isLast ? $"ALL {totalLevels} CLEARED!" : "LEVEL CLEAR!";
            _winSubText.text = isLast
                ? "You mastered every domino loop puzzle!"
                : $"Level {levelIndex + 1} complete - ready for the next?";
            _winNextBtnText.text = isLast ? "PLAY AGAIN" : "NEXT LEVEL";
            _winModal.SetActive(true);
        }

        public void ShowLoseModal()
        {
            BuildUiHierarchyIfNeeded();
            _loseModal.SetActive(true);
        }

        public void HideAllModals()
        {
            if (_winModal != null) _winModal.SetActive(false);
            if (_loseModal != null) _loseModal.SetActive(false);
            if (_levelPickerModal != null) _levelPickerModal.SetActive(false);
            if (_milestoneModal != null) _milestoneModal.SetActive(false);
        }

        public void OpenLevelPicker()
        {
            BuildUiHierarchyIfNeeded();
            RefreshLevelGridVisuals();
            _levelPickerModal.SetActive(true);
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildUiHierarchyIfNeeded()
        {
            if (_canvas != null)
            {
                return;
            }

            _whiteSprite = CreateWhiteSprite();
            LoadIconSprites();

            if (_fontAsset == null)
            {
                _fontAsset = Resources.Load<TMP_FontAsset>("Fonts/Fredoka-Regular SDF");
            }
            if (_fontAsset == null)
            {
                _fontAsset = TMP_Settings.defaultFontAsset;
            }

            GameObject canvasObj = new GameObject("CarDominoCanvas");
            canvasObj.transform.SetParent(transform, false);
            canvasObj.layer = LayerMask.NameToLayer("UI");

            _canvas = canvasObj.AddComponent<Canvas>();
            Camera uiCam = mainCamera != null ? mainCamera : Camera.main;
            if (uiCam != null)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceCamera;
                _canvas.worldCamera = uiCam;
                _canvas.planeDistance = 2.0f;
            }
            else
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _canvas.sortingOrder = 10;

            _canvasScaler = canvasObj.AddComponent<CanvasScaler>();
            _canvasScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _canvasScaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            _canvasScaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildTopHud(canvasObj.transform);
            BuildProgressBar(canvasObj.transform);
            BuildBoosterDock(canvasObj.transform);
            BuildTargetHint(canvasObj.transform);
            BuildBottomBanner(canvasObj.transform);
            BuildMilestoneModal(canvasObj.transform);
            BuildWinModal(canvasObj.transform);
            BuildLoseModal(canvasObj.transform);
            BuildLevelPickerModal(canvasObj.transform);

            ApplyResponsiveLayout(true);
        }

        private void LoadIconSprites()
        {
            _airLiftSprite = Resources.Load<Sprite>("Icons/icon_airlift");
            _addSlotSprite = Resources.Load<Sprite>("Icons/icon_addslot");
            _ejectSprite = Resources.Load<Sprite>("Icons/icon_eject");
            _lockSprite = Resources.Load<Sprite>("Icons/icon_lock");
            _linkedSprite = Resources.Load<Sprite>("Icons/icon_linked");
            _mysterySprite = Resources.Load<Sprite>("Icons/icon_mystery");
            _shutterSprite = Resources.Load<Sprite>("Icons/icon_shutter");
        }

        private Sprite GetSpriteForMilestone(string key)
        {
            switch (key)
            {
                case "blocker_linked": return _linkedSprite;
                case "anyQueue": return _airLiftSprite;
                case "blocker_mystery": return _mysterySprite;
                case "addSlot": return _addSlotSprite;
                case "blocker_shutter": return _shutterSprite;
                case "ejectCol": return _ejectSprite;
                default: return _airLiftSprite;
            }
        }

        private void BuildTopHud(Transform root)
        {
            _topHudRect = CreateRect("TopHudBar", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            _topHudRect.offsetMin = new Vector2(28f, -126f);
            _topHudRect.offsetMax = new Vector2(-28f, -24f);

            // Level Selector Pill (Left)
            Button lvlBtn = CreatePillButton("LevelPickerBtn", _topHudRect, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(285f, 82f), new Color(0.18f, 0.21f, 0.36f), new Color(0.97f, 0.91f, 0.87f));
            lvlBtn.onClick.AddListener(OpenLevelPicker);
            _levelPickerBtnRect = lvlBtn.GetComponent<RectTransform>();

            RectTransform badgeBg = CreateRoundedBox("LvlBadge", lvlBtn.transform, new Color(1f, 0.78f, 0.22f));
            badgeBg.anchorMin = new Vector2(0f, 0.5f);
            badgeBg.anchorMax = new Vector2(0f, 0.5f);
            badgeBg.pivot = new Vector2(0f, 0.5f);
            badgeBg.anchoredPosition = new Vector2(12f, 0f);
            badgeBg.sizeDelta = new Vector2(118f, 56f);

            _lvlBadgeText = CreateTmpText("LvlBadgeText", badgeBg, "LVL 1", 28f, new Color(0.29f, 0.14f, 0f), FontStyles.Bold);
            _lvlCountText = CreateTmpText("LvlCountText", lvlBtn.transform, "1 / 30", 30f, Color.white, FontStyles.Bold);
            _lvlCountText.rectTransform.offsetMin = new Vector2(130f, 0f);

            // Action Buttons (Right): Haptics, Sound, Restart
            float btnSize = 82f;
            float gap = 14f;
            _rightActionsRect = CreateRect("RightActions", _topHudRect, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f));
            _rightActionsRect.anchoredPosition = Vector2.zero;
            _rightActionsRect.sizeDelta = new Vector2(btnSize * 3f + gap * 2f, btnSize);

            Button restartBtn = CreateIconButton("RestartBtn", _rightActionsRect, new Vector2(1f, 0.5f), new Vector2(-btnSize * 0.5f, 0f), btnSize, "RST", out _);
            restartBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());

            Button soundBtn = CreateIconButton("SoundBtn", _rightActionsRect, new Vector2(1f, 0.5f), new Vector2(-btnSize * 1.5f - gap, 0f), btnSize, "SFX", out _soundBtnBg);
            soundBtn.onClick.AddListener(() => OnSoundToggleClicked?.Invoke());

            Button hapticsBtn = CreateIconButton("HapticsBtn", _rightActionsRect, new Vector2(1f, 0.5f), new Vector2(-btnSize * 2.5f - gap * 2f, 0f), btnSize, "VIB", out _hapticsBtnBg);
            hapticsBtn.onClick.AddListener(() => OnHapticsToggleClicked?.Invoke());
        }

        private void BuildProgressBar(Transform root)
        {
            _progressWrapRect = CreateRoundedBox("ProgressBarWrap", root, new Color(0.10f, 0.12f, 0.23f, 0.55f));
            _progressWrapRect.anchorMin = new Vector2(0.5f, 1f);
            _progressWrapRect.anchorMax = new Vector2(0.5f, 1f);
            _progressWrapRect.pivot = new Vector2(0.5f, 1f);
            _progressWrapRect.anchoredPosition = new Vector2(0f, -138f);
            _progressWrapRect.sizeDelta = new Vector2(460f, 22f);

            UnityEngine.UI.Outline outline = _progressWrapRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.55f);
            outline.effectDistance = new Vector2(3f, 3f);

            RectTransform fillArea = CreateRect("FillArea", _progressWrapRect, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            fillArea.offsetMin = new Vector2(4f, 4f);
            fillArea.offsetMax = new Vector2(-4f, -4f);

            GameObject fillObj = new GameObject("ProgressFill");
            fillObj.transform.SetParent(fillArea, false);
            _progressFillRect = fillObj.AddComponent<RectTransform>();
            _progressFillRect.anchorMin = Vector2.zero;
            _progressFillRect.anchorMax = new Vector2(0f, 1f);
            _progressFillRect.offsetMin = Vector2.zero;
            _progressFillRect.offsetMax = Vector2.zero;

            Image fillImg = fillObj.AddComponent<Image>();
            fillImg.sprite = _whiteSprite;
            fillImg.color = new Color(0.26f, 0.91f, 0.48f);
        }

        private void BuildBoosterDock(Transform root)
        {
            _boosterDockRect = CreateRect("PowerupDock", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f));
            _boosterDockRect.anchoredPosition = new Vector2(0f, 190f);
            _boosterDockRect.sizeDelta = new Vector2(560f, 134f);

            HorizontalLayoutGroup layout = _boosterDockRect.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 28f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;

            _airLiftBtn = CreateBoosterButton("Booster_AirLift", _boosterDockRect, "AIR-LIFT", BoosterType.AnyQueue);
            _addSlotBtn = CreateBoosterButton("Booster_AddSlot", _boosterDockRect, "+1 SLOT", BoosterType.AddSlot);
            _ejectBtn = CreateBoosterButton("Booster_Eject", _boosterDockRect, "EJECT", BoosterType.EjectCol);

            _boosterDock = _boosterDockRect.gameObject;
            _boosterDock.SetActive(false);
        }

        private BoosterButtonRefs CreateBoosterButton(string objName, Transform parent, string label, BoosterType type)
        {
            RectTransform btnRect = CreateRoundedBox(objName, parent, Color.white);
            btnRect.sizeDelta = new Vector2(158f, 132f);

            UnityEngine.UI.Outline border = btnRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color(0.97f, 0.91f, 0.87f);
            border.effectDistance = new Vector2(5f, 5f);

            Button btn = btnRect.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => OnBoosterClicked?.Invoke(type));

            RectTransform iconRect = CreateRect("Icon", btnRect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            iconRect.anchoredPosition = new Vector2(0f, 17f);
            iconRect.sizeDelta = new Vector2(62f, 62f);
            Image iconImg = iconRect.gameObject.AddComponent<Image>();
            iconImg.preserveAspect = true;
            iconImg.raycastTarget = false;

            TextMeshProUGUI labelTxt = CreateTmpText("Label", btnRect, label, 20f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold,
                new Vector2(0f, -36f), new Vector2(150f, 36f));

            RectTransform badgeRect = CreateRoundedBox("Badge", btnRect, new Color(0.11f, 0.68f, 0.28f));
            badgeRect.anchorMin = new Vector2(1f, 1f);
            badgeRect.anchorMax = new Vector2(1f, 1f);
            badgeRect.pivot = new Vector2(0.5f, 0.5f);
            badgeRect.anchoredPosition = new Vector2(-10f, -10f);
            badgeRect.sizeDelta = new Vector2(64f, 44f);

            UnityEngine.UI.Outline badgeOutline = badgeRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            badgeOutline.effectColor = Color.white;
            badgeOutline.effectDistance = new Vector2(3f, 3f);

            TextMeshProUGUI badgeTxt = CreateTmpText("BadgeTxt", badgeRect, "2", 22f, Color.white, FontStyles.Bold);

            return new BoosterButtonRefs
            {
                Root = btnRect,
                Button = btn,
                Background = btnRect.GetComponent<Image>(),
                Icon = iconImg,
                Label = labelTxt,
                BadgeBg = badgeRect.GetComponent<Image>(),
                BadgeText = badgeTxt
            };
        }

        private void UpdateSingleBooster(BoosterButtonRefs refs, bool unlocked, int charges, bool activeTarget, Sprite unlockedSprite, int unlockLvl)
        {
            if (refs == null) return;

            if (!unlocked)
            {
                refs.Background.color = new Color(0.26f, 0.29f, 0.44f);
                refs.Icon.sprite = _lockSprite;
                refs.Icon.color = Color.white;
                refs.Label.color = new Color(0.84f, 0.86f, 0.96f);
                refs.BadgeBg.color = new Color(1f, 0.78f, 0.22f);
                refs.BadgeText.color = new Color(0.29f, 0.14f, 0f);
                refs.BadgeText.text = $"L{unlockLvl}";
                refs.Root.localScale = Vector3.one;
            }
            else if (activeTarget)
            {
                refs.Background.color = new Color(1f, 0.79f, 0.22f);
                refs.Icon.sprite = unlockedSprite;
                refs.Icon.color = Color.white;
                refs.Label.color = new Color(0.24f, 0.12f, 0f);
                refs.BadgeBg.color = new Color(0.11f, 0.68f, 0.28f);
                refs.BadgeText.color = Color.white;
                refs.BadgeText.text = charges.ToString();
                refs.Root.localScale = Vector3.one * 1.07f;
            }
            else if (charges <= 0)
            {
                refs.Background.color = new Color(0.76f, 0.79f, 0.87f);
                refs.Icon.sprite = unlockedSprite;
                refs.Icon.color = new Color(1f, 1f, 1f, 0.55f);
                refs.Label.color = new Color(0.45f, 0.48f, 0.60f);
                refs.BadgeBg.color = new Color(0.55f, 0.58f, 0.71f);
                refs.BadgeText.color = Color.white;
                refs.BadgeText.text = "0";
                refs.Root.localScale = Vector3.one;
            }
            else
            {
                refs.Background.color = Color.white;
                refs.Icon.sprite = unlockedSprite;
                refs.Icon.color = Color.white;
                refs.Label.color = new Color(0.15f, 0.18f, 0.35f);
                refs.BadgeBg.color = new Color(0.11f, 0.68f, 0.28f);
                refs.BadgeText.color = Color.white;
                refs.BadgeText.text = charges.ToString();
                refs.Root.localScale = Vector3.one;
            }
        }

        private void BuildTargetHint(Transform root)
        {
            _targetHintRect = CreateRoundedBox("TargetHintPill", root, new Color(0.09f, 0.11f, 0.23f, 0.92f));
            _targetHintRect.anchorMin = new Vector2(0.5f, 0f);
            _targetHintRect.anchorMax = new Vector2(0.5f, 0f);
            _targetHintRect.pivot = new Vector2(0.5f, 0f);
            _targetHintRect.anchoredPosition = new Vector2(0f, 342f);
            _targetHintRect.sizeDelta = new Vector2(640f, 58f);

            UnityEngine.UI.Outline outline = _targetHintRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1f, 0.89f, 0.37f);
            outline.effectDistance = new Vector2(4f, 4f);

            _targetHintText = CreateTmpText("HintText", _targetHintRect, "TAP ANY CAR IN BOTTOM QUEUE", 26f, new Color(1f, 0.89f, 0.37f), FontStyles.Bold);
            _targetHintObj = _targetHintRect.gameObject;
            _targetHintObj.SetActive(false);
        }

        private void BuildBottomBanner(Transform root)
        {
            _bottomBannerRect = CreateRect("BottomBanner", root, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            _bottomBannerRect.offsetMin = new Vector2(-20f, 0f);
            _bottomBannerRect.offsetMax = new Vector2(20f, 165f);

            Image bg = _bottomBannerRect.gameObject.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            bg.color = new Color(0.02f, 0.42f, 0.92f);

            RectTransform goldBorder = CreateRect("GoldBorder", _bottomBannerRect, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            goldBorder.sizeDelta = new Vector2(0f, 10f);
            Image goldImg = goldBorder.gameObject.AddComponent<Image>();
            goldImg.sprite = _whiteSprite;
            goldImg.color = new Color(1f, 0.79f, 0.16f);

            _bottomBannerRect.gameObject.AddComponent<RectMask2D>();
            _bannerSheenRect = CreateRect("BannerSheen", _bottomBannerRect, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f));
            _bannerSheenRect.sizeDelta = new Vector2(220f, 0f);
            _bannerSheenRect.localRotation = Quaternion.Euler(0f, 0f, -18f);
            Image sheenImg = _bannerSheenRect.gameObject.AddComponent<Image>();
            sheenImg.sprite = _whiteSprite;
            sheenImg.color = new Color(1f, 1f, 1f, 0.16f);

            _bannerText = CreateTmpText("BannerText", _bottomBannerRect, "TAP TO <color=#FFD93D>SEND</color>", 56f, Color.white, FontStyles.Bold);
            _bannerTextRect = _bannerText.rectTransform;
            _bannerText.outlineWidth = 0.24f;
            _bannerText.outlineColor = new Color32(27, 44, 102, 255);
        }

        private void BuildMilestoneModal(Transform root)
        {
            _milestoneModal = CreateModalOverlay("MilestoneModal", root, out _milestoneCard, new Vector2(840f, 640f));

            RectTransform iconRect = CreateRect("MilestoneIcon", _milestoneCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            iconRect.anchoredPosition = new Vector2(0f, 185f);
            iconRect.sizeDelta = new Vector2(130f, 130f);
            _milestoneIconImage = iconRect.gameObject.AddComponent<Image>();
            _milestoneIconImage.preserveAspect = true;

            _milestoneTitleText = CreateTmpText("MilestoneTitle", _milestoneCard, "BOOSTER UNLOCKED!", 50f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold, new Vector2(0f, 70f), new Vector2(760f, 80f));
            _milestoneDescText = CreateTmpText("MilestoneDesc", _milestoneCard, "", 30f, new Color(0.42f, 0.45f, 0.60f), FontStyles.Bold, new Vector2(0f, -38f), new Vector2(720f, 140f));
            _milestoneDescText.enableWordWrapping = true;

            Button okBtn = CreateActionModalButton("ClaimUnlockBtn", _milestoneCard, "AWESOME!", new Color(0.18f, 0.78f, 0.38f), Color.white, new Vector2(0f, -195f), new Vector2(680f, 104f), out _);
            okBtn.onClick.AddListener(() => _milestoneModal.SetActive(false));
        }

        private void BuildWinModal(Transform root)
        {
            _winModal = CreateModalOverlay("WinModal", root, out _winCard);
            CreateTmpText("Stars", _winCard, "* * *", 72f, new Color(1f, 0.78f, 0.16f), FontStyles.Bold, new Vector2(0f, 175f), new Vector2(700f, 90f));
            _winTitleText = CreateTmpText("WinTitle", _winCard, "LEVEL CLEAR!", 54f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold, new Vector2(0f, 88f), new Vector2(760f, 80f));
            _winSubText = CreateTmpText("WinSub", _winCard, "Smooth domino sorting!", 32f, new Color(0.42f, 0.45f, 0.60f), FontStyles.Bold, new Vector2(0f, 14f), new Vector2(720f, 80f));

            Button nextBtn = CreateActionModalButton("NextLevelBtn", _winCard, "NEXT LEVEL", new Color(0.18f, 0.78f, 0.38f), Color.white, new Vector2(0f, -92f), new Vector2(680f, 102f), out _winNextBtnText);
            nextBtn.onClick.AddListener(() => OnNextLevelClicked?.Invoke());

            Button replayBtn = CreateActionModalButton("ReplayWinBtn", _winCard, "Replay Level", new Color(0.91f, 0.93f, 0.98f), new Color(0.24f, 0.27f, 0.45f), new Vector2(0f, -206f), new Vector2(680f, 86f), out _);
            replayBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());
        }

        private void BuildLoseModal(Transform root)
        {
            _loseModal = CreateModalOverlay("LoseModal", root, out _loseCard);
            CreateTmpText("JamIcon", _loseCard, "TRAFFIC JAM!", 56f, new Color(0.91f, 0.23f, 0.23f), FontStyles.Bold, new Vector2(0f, 110f), new Vector2(740f, 90f));
            CreateTmpText("LoseSub", _loseCard, "The conveyor loop is full with no matching lanes.", 32f, new Color(0.42f, 0.45f, 0.60f), FontStyles.Bold, new Vector2(0f, 10f), new Vector2(700f, 110f));

            Button retryBtn = CreateActionModalButton("RetryLoseBtn", _loseCard, "TRY AGAIN", new Color(0.92f, 0.28f, 0.24f), Color.white, new Vector2(0f, -120f), new Vector2(680f, 106f), out _);
            retryBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());
        }

        private void BuildLevelPickerModal(Transform root)
        {
            _levelPickerModal = CreateModalOverlay("LevelPickerModal", root, out _levelPickerCard, new Vector2(880f, 920f));
            CreateTmpText("SelectTitle", _levelPickerCard, "SELECT LEVEL", 50f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold, new Vector2(0f, 385f), new Vector2(740f, 80f));

            RectTransform gridRoot = CreateRect("LevelGrid", _levelPickerCard, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            gridRoot.anchoredPosition = new Vector2(0f, 18f);
            gridRoot.sizeDelta = new Vector2(760f, 640f);

            GridLayoutGroup grid = gridRoot.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(134f, 94f);
            grid.spacing = new Vector2(18f, 14f);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;
            grid.childAlignment = TextAnchor.MiddleCenter;

            _levelCellBgs.Clear();
            for (int i = 0; i < 30; i++)
            {
                int idx = i;
                Button cellBtn = CreateActionModalButton($"LvlCell_{i + 1}", gridRoot, (i + 1).ToString(), Color.white, new Color(0.17f, 0.20f, 0.39f), Vector2.zero, new Vector2(134f, 94f), out _);
                _levelCellBgs.Add(cellBtn.GetComponent<Image>());
                cellBtn.onClick.AddListener(() => OnSelectLevelClicked?.Invoke(idx));
            }

            Button closeBtn = CreateActionModalButton("CloseLevelsBtn", _levelPickerCard, "Close", new Color(0.91f, 0.93f, 0.98f), new Color(0.24f, 0.27f, 0.45f), new Vector2(0f, -380f), new Vector2(680f, 86f), out _);
            closeBtn.onClick.AddListener(() => _levelPickerModal.SetActive(false));
        }

        private void ApplyResponsiveLayout(bool force)
        {
            if (_canvasScaler == null)
            {
                return;
            }

            int w = Mathf.Max(1, Screen.width);
            int h = Mathf.Max(1, Screen.height);
            Rect sa = Screen.safeArea;
            if (!force && w == _lastScreenW && h == _lastScreenH && sa == _lastSafeArea)
            {
                return;
            }

            _lastScreenW = w;
            _lastScreenH = h;
            _lastSafeArea = sa;

            ComputeResponsiveMetrics(
                out float canvasW,
                out float canvasH,
                out bool isLandscape,
                out float topInset,
                out float bottomInset,
                out float leftInset,
                out float rightInset);

            float hudScale = isLandscape ? 0.78f : 1f;
            float dockScale = isLandscape ? 0.74f : 1f;

            if (_topHudRect != null)
            {
                float topBarH = isLandscape ? 74f : 102f;
                float topGap = isLandscape ? 12f : 24f;
                float sidePad = isLandscape ? 24f : 28f;
                _topHudRect.offsetMin = new Vector2(sidePad + leftInset, -(topInset + topGap + topBarH));
                _topHudRect.offsetMax = new Vector2(-(sidePad + rightInset), -(topInset + topGap));
            }

            if (_levelPickerBtnRect != null)
            {
                _levelPickerBtnRect.localScale = Vector3.one * hudScale;
            }

            if (_rightActionsRect != null)
            {
                _rightActionsRect.localScale = Vector3.one * hudScale;
            }

            if (_progressWrapRect != null)
            {
                bool inlineTop = isLandscape && (canvasW - leftInset - rightInset) >= 1120f;
                if (inlineTop)
                {
                    float maxMiddleW = Mathf.Max(220f, (canvasW - leftInset - rightInset) - 520f);
                    _progressWrapRect.anchoredPosition = new Vector2((leftInset - rightInset) * 0.5f, -(topInset + 40f));
                    _progressWrapRect.sizeDelta = new Vector2(Mathf.Min(420f, maxMiddleW), 18f);
                }
                else
                {
                    float maxW = Mathf.Max(260f, canvasW - leftInset - rightInset - 80f);
                    float yPos = -(topInset + (isLandscape ? 94f : 138f));
                    _progressWrapRect.anchoredPosition = new Vector2((leftInset - rightInset) * 0.5f, yPos);
                    _progressWrapRect.sizeDelta = new Vector2(Mathf.Min(460f, maxW), isLandscape ? 18f : 22f);
                }
            }

            if (_bottomBannerRect != null)
            {
                float bannerH = (isLandscape ? 94f : 165f) + bottomInset;
                _bottomBannerRect.offsetMin = new Vector2(-20f, 0f);
                _bottomBannerRect.offsetMax = new Vector2(20f, bannerH);
            }

            if (_bannerTextRect != null)
            {
                _bannerTextRect.offsetMin = new Vector2(24f + leftInset, bottomInset);
                _bannerTextRect.offsetMax = new Vector2(-(24f + rightInset), -2f);
                _bannerText.fontSize = isLandscape ? 38f : 56f;
            }

            if (_boosterDockRect != null)
            {
                float dockY = bottomInset + (isLandscape ? 106f : 190f);
                _boosterDockRect.anchoredPosition = new Vector2((leftInset - rightInset) * 0.5f, dockY);
                float maxDockScaleX = Mathf.Max(0.45f, (canvasW - leftInset - rightInset - 40f) / 560f);
                _boosterDockRect.localScale = Vector3.one * Mathf.Min(dockScale, maxDockScaleX);
            }

            if (_targetHintRect != null)
            {
                float hintY = bottomInset + (isLandscape ? 216f : 342f);
                _targetHintRect.anchoredPosition = new Vector2((leftInset - rightInset) * 0.5f, hintY);
                float maxHintW = Mathf.Max(320f, canvasW - leftInset - rightInset - 48f);
                float hintW = Mathf.Min(640f, maxHintW);
                _targetHintRect.sizeDelta = new Vector2(hintW, isLandscape ? 48f : 58f);
                _targetHintText.fontSize = isLandscape ? 22f : 26f;
            }

            float availCardW = Mathf.Max(260f, canvasW - leftInset - rightInset - 60f);
            float availCardH = Mathf.Max(260f, canvasH - topInset - bottomInset - 60f);
            Vector2 cardCenterOffset = new Vector2((leftInset - rightInset) * 0.5f, (bottomInset - topInset) * 0.5f);
            ScaleModalCard(_milestoneCard, availCardW, availCardH, cardCenterOffset);
            ScaleModalCard(_winCard, availCardW, availCardH, cardCenterOffset);
            ScaleModalCard(_loseCard, availCardW, availCardH, cardCenterOffset);
            ScaleModalCard(_levelPickerCard, availCardW, availCardH, cardCenterOffset);
        }

        private void ComputeResponsiveMetrics(
            out float canvasW,
            out float canvasH,
            out bool isLandscape,
            out float topInset,
            out float bottomInset,
            out float leftInset,
            out float rightInset)
        {
            int w = Mathf.Max(1, Screen.width);
            int h = Mathf.Max(1, Screen.height);
            float aspect = w / (float)h;
            isLandscape = aspect > 1.02f;

            if (isLandscape)
            {
                _canvasScaler.referenceResolution = new Vector2(REFERENCE_HEIGHT, REFERENCE_WIDTH);
                _canvasScaler.matchWidthOrHeight = 1f;
                canvasH = REFERENCE_WIDTH;
                canvasW = canvasH * aspect;
            }
            else
            {
                _canvasScaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
                const float refAspect = (float)REFERENCE_WIDTH / REFERENCE_HEIGHT;
                if (aspect < refAspect)
                {
                    _canvasScaler.matchWidthOrHeight = 0f;
                    canvasW = REFERENCE_WIDTH;
                    canvasH = canvasW / Mathf.Max(0.25f, aspect);
                }
                else
                {
                    _canvasScaler.matchWidthOrHeight = 1f;
                    canvasH = REFERENCE_HEIGHT;
                    canvasW = canvasH * aspect;
                }
            }

            Rect sa = Screen.safeArea;
            if (sa.width <= 0f || sa.height <= 0f)
            {
                sa = new Rect(0f, 0f, w, h);
            }

            topInset = Mathf.Max(0f, (h - (sa.y + sa.height)) / h) * canvasH;
            bottomInset = Mathf.Max(0f, sa.y / h) * canvasH;
            leftInset = Mathf.Max(0f, sa.x / w) * canvasW;
            rightInset = Mathf.Max(0f, (w - (sa.x + sa.width)) / w) * canvasW;
        }

        private static void ScaleModalCard(RectTransform card, float maxW, float maxH, Vector2 centerOffset)
        {
            if (card == null)
            {
                return;
            }

            Vector2 sz = card.sizeDelta;
            float scale = Mathf.Clamp(Mathf.Min(maxW / Mathf.Max(1f, sz.x), maxH / Mathf.Max(1f, sz.y)), 0.35f, 1f);
            card.localScale = Vector3.one * scale;
            card.anchoredPosition = centerOffset;
        }

        private void RefreshLevelGridVisuals()
        {
            for (int i = 0; i < _levelCellBgs.Count; i++)
            {
                bool active = i < _totalLevels;
                _levelCellBgs[i].gameObject.SetActive(active);
                if (!active) continue;

                if (i == _currentLevelIndex)
                {
                    _levelCellBgs[i].color = new Color(1f, 0.78f, 0.22f);
                }
                else if (_clearedLevels.Contains(i))
                {
                    _levelCellBgs[i].color = new Color(0.26f, 0.85f, 0.46f);
                }
                else
                {
                    _levelCellBgs[i].color = new Color(0.94f, 0.95f, 0.99f);
                }
            }
        }

        private GameObject CreateModalOverlay(string modalName, Transform parent, out RectTransform cardRect, Vector2? cardSize = null)
        {
            RectTransform overlay = CreateRect(modalName, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;
            Image dim = overlay.gameObject.AddComponent<Image>();
            dim.sprite = _whiteSprite;
            dim.color = new Color(0.07f, 0.09f, 0.18f, 0.72f);

            cardRect = CreateRoundedBox("ModalCard", overlay, new Color(0.97f, 0.96f, 1f));
            cardRect.sizeDelta = cardSize ?? new Vector2(820f, 600f);

            UnityEngine.UI.Outline cardBorder = cardRect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            cardBorder.effectColor = new Color(0.97f, 0.91f, 0.87f);
            cardBorder.effectDistance = new Vector2(6f, 6f);

            overlay.gameObject.SetActive(false);
            return overlay.gameObject;
        }

        private Button CreateActionModalButton(string btnName, Transform parent, string label, Color bgColor, Color textColor, Vector2 pos, Vector2 size, out TextMeshProUGUI tmp)
        {
            RectTransform rect = CreateRoundedBox(btnName, parent, bgColor);
            rect.anchoredPosition = pos;
            rect.sizeDelta = size;
            Button btn = rect.gameObject.AddComponent<Button>();
            tmp = CreateTmpText("Label", rect, label, 36f, textColor, FontStyles.Bold);
            return btn;
        }

        private Button CreatePillButton(string btnName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Color bgColor, Color borderColor)
        {
            RectTransform rect = CreateRoundedBox(btnName, parent, bgColor);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.zero;

            UnityEngine.UI.Outline border = rect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = borderColor;
            border.effectDistance = new Vector2(4f, 4f);

            return rect.gameObject.AddComponent<Button>();
        }

        private Button CreateIconButton(string btnName, Transform parent, Vector2 anchor, Vector2 pos, float size, string label, out Image bgImage)
        {
            RectTransform rect = CreateRoundedBox(btnName, parent, Color.white);
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = pos;
            rect.sizeDelta = new Vector2(size, size);

            UnityEngine.UI.Outline border = rect.gameObject.AddComponent<UnityEngine.UI.Outline>();
            border.effectColor = new Color(0.97f, 0.91f, 0.87f);
            border.effectDistance = new Vector2(4f, 4f);

            bgImage = rect.GetComponent<Image>();
            CreateTmpText("IconText", rect, label, 28f, new Color(0.17f, 0.20f, 0.36f), FontStyles.Bold);
            return rect.gameObject.AddComponent<Button>();
        }

        private RectTransform CreateRoundedBox(string boxName, Transform parent, Color color)
        {
            RectTransform rect = CreateRect(boxName, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            Image img = rect.gameObject.AddComponent<Image>();
            img.sprite = _whiteSprite;
            img.color = color;
            return rect;
        }

        private TextMeshProUGUI CreateTmpText(string txtName, Transform parent, string text, float size, Color color, FontStyles style, Vector2? pos = null, Vector2? boxSize = null)
        {
            RectTransform rect = CreateRect(txtName, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
            if (pos.HasValue || boxSize.HasValue)
            {
                rect.anchorMin = new Vector2(0.5f, 0.5f);
                rect.anchorMax = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = pos ?? Vector2.zero;
                rect.sizeDelta = boxSize ?? new Vector2(400f, 100f);
            }
            else
            {
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (_fontAsset != null) tmp.font = _fontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.color = color;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static RectTransform CreateRect(string objName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            RectTransform rect = go.AddComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            return rect;
        }

        private static string FormatBannerTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return "TAP TO <color=#FFD93D>SEND</color>";
            }

            string[] words = title.Trim().Split(' ');
            if (words.Length <= 1)
            {
                return $"<color=#FFD93D>{title}</color>";
            }

            string last = words[words.Length - 1];
            string prefix = string.Join(" ", words, 0, words.Length - 1);
            return $"{prefix} <color=#FFD93D>{last}</color>";
        }

        private static Sprite CreateWhiteSprite()
        {
            Texture2D tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            Color[] px = { Color.white, Color.white, Color.white, Color.white };
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }

        private class BoosterButtonRefs
        {
            public RectTransform Root;
            public Button Button;
            public Image Background;
            public Image Icon;
            public TextMeshProUGUI Label;
            public Image BadgeBg;
            public TextMeshProUGUI BadgeText;
        }
    }
}
