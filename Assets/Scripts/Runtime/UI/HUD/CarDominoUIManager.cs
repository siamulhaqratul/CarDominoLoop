using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop
{
    public class CarDominoUIManager : RTObject
    {
        // =========================== CONSTANTS ===========================

        private const int REFERENCE_WIDTH = 1080;
        private const int REFERENCE_HEIGHT = 1920;
        private const float LANDSCAPE_ASPECT_THRESHOLD = 1.02f;
        private const float WIDE_LANDSCAPE_WIDTH = 1120f;

        private const float TOP_RESERVED_PORTRAIT = 220f;
        private const float TOP_RESERVED_LANDSCAPE = 132f;
        private const float TOP_RESERVED_WIDE_LANDSCAPE = 98f;
        private const float BOTTOM_RESERVED_DOCK_PORTRAIT = 362f;
        private const float BOTTOM_RESERVED_PORTRAIT = 172f;
        private const float BOTTOM_RESERVED_DOCK_LANDSCAPE = 222f;
        private const float BOTTOM_RESERVED_LANDSCAPE = 106f;


        private const string HINT_AIR_LIFT = "TAP ANY CAR IN THE QUEUE";
        private const string HINT_EJECT = "TAP ANY OPEN PARKING LANE";
        private const string DEFAULT_BANNER = "TAP TO <color=#FFD93D>SEND</color>";

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("UI Prefab")]
        [Tooltip("UI_Root prefab built by RTTools > Car Domino Loop > Build UI Prefabs.")]
        [SerializeField] private UIRootView _uiRootPrefab;

        [Header("Theme")]
        [Tooltip("UI theme; loaded from Resources/UI/UITheme when empty.")]
        [SerializeField] private UIThemeSO _theme;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private UIRootView _root;
        private int _lastScreenW = -1;
        private int _lastScreenH = -1;
        private Rect _lastSafeArea;
        private bool _lastDockVisible;
        private int _currentLevelIndex;
        private int _totalLevels = 30;
        private HashSet<int> _clearedLevels = new HashSet<int>();
        private bool _musicOn = true;
        private bool _soundOn = true;
        private bool _hapticsOn = true;

        // ============================ EVENTS =============================

        public event Action OnRestartClicked;
        public event Action OnSoundToggleClicked;
        public event Action OnMusicToggleClicked;
        public event Action OnHapticsToggleClicked;
        public event Action OnNextLevelClicked;
        public event Action<int> OnSelectLevelClicked;
        public event Action<BoosterType> OnBoosterClicked;
        public event Action OnBoosterCancelClicked;
        public event Action OnContinueClicked;
        public event Action<BoosterType> OnContinueBoosterPicked;

        // =========================== PROPERTIES ==========================

        public bool IsAnyPopupOpen => _root != null && _root.IsAnyPopupOpen();

        // ======================= UNITY CALLBACKS =========================

        public override void Awake()
        {
            base.Awake();
            BuildUiIfNeeded();
        }

        private void Update()
        {
            if (Screen.width != _lastScreenW || Screen.height != _lastScreenH || Screen.safeArea != _lastSafeArea)
            {
                ApplyResponsiveLayout(false);
            }
        }

        // ========================= PUBLIC METHODS ========================

        public void BindLevelInfo(int levelIndex, int totalLevels, string levelTitle, HashSet<int> clearedLevels)
        {
            BuildUiIfNeeded();
            _currentLevelIndex = levelIndex;
            _totalLevels = Mathf.Max(1, totalLevels);
            _clearedLevels = clearedLevels ?? new HashSet<int>();

            _root.TopBar.SetLevel(levelIndex + 1);
            _root.BottomBanner.SetTitle(FormatBannerTitle(levelTitle));
            SetProgress(0f, true);
            HideAllModals();
        }

        public void SetProgress(float normalized, bool immediate = false)
        {
            BuildUiIfNeeded();
            _root.TopBar.SetProgress(normalized, immediate);
        }

        public void SetProgressCounts(int parked, int total)
        {
            BuildUiIfNeeded();
            _root.TopBar.SetProgressCounts(parked, total);
        }

        public void UpdateToggleStates(bool soundOn, bool hapticsOn)
        {
            UpdateToggleStates(soundOn, soundOn, hapticsOn);
        }

        public void UpdateToggleStates(bool musicOn, bool soundOn, bool hapticsOn)
        {
            BuildUiIfNeeded();
            _musicOn = musicOn;
            _soundOn = soundOn;
            _hapticsOn = hapticsOn;
            _root.SettingsPopup.SetStates(_musicOn, _soundOn, _hapticsOn);
        }

        public void UpdateBoosterDock(CarDominoSimulation sim)
        {
            BuildUiIfNeeded();
            if (sim == null)
            {
                return;
            }

            bool showDock = sim.IsAnyBoosterUnlocked();
            _root.BoosterDock.gameObject.SetActive(showDock);

            UpdateBoosterButton(sim, BoosterType.AnyQueue);
            UpdateBoosterButton(sim, BoosterType.AddSlot);
            UpdateBoosterButton(sim, BoosterType.EjectCol);

            if (sim.ActiveBooster == BoosterType.AnyQueue)
            {
                _root.TargetHint.Show(HINT_AIR_LIFT);
            }
            else if (sim.ActiveBooster == BoosterType.EjectCol)
            {
                _root.TargetHint.Show(HINT_EJECT);
            }
            else
            {
                _root.TargetHint.Hide();
            }

            if (_lastDockVisible != showDock)
            {
                _lastDockVisible = showDock;
                ApplyResponsiveLayout(true);
            }
        }

        public void GetPlayfieldNormalizedMargins(bool dockVisible, out float topMargin, out float bottomMargin, out float leftMargin, out float rightMargin)
        {
            BuildUiIfNeeded();
            ComputeResponsiveMetrics(
                out float canvasW,
                out float canvasH,
                out bool isLandscape,
                out float topInset,
                out float bottomInset,
                out float leftInset,
                out float rightInset);

            bool wideLandscape = isLandscape && (canvasW - leftInset - rightInset) >= WIDE_LANDSCAPE_WIDTH;
            float topReserved = isLandscape ? (wideLandscape ? TOP_RESERVED_WIDE_LANDSCAPE : TOP_RESERVED_LANDSCAPE) : TOP_RESERVED_PORTRAIT;
            float bottomReserved = isLandscape
                ? (dockVisible ? BOTTOM_RESERVED_DOCK_LANDSCAPE : BOTTOM_RESERVED_LANDSCAPE)
                : (dockVisible ? BOTTOM_RESERVED_DOCK_PORTRAIT : BOTTOM_RESERVED_PORTRAIT);

            topMargin = Mathf.Clamp((topInset + topReserved) / canvasH, 0.04f, 0.42f);
            bottomMargin = Mathf.Clamp((bottomInset + bottomReserved) / canvasH, 0.04f, 0.45f);
            leftMargin = Mathf.Clamp(leftInset / canvasW, 0f, 0.25f);
            rightMargin = Mathf.Clamp(rightInset / canvasW, 0f, 0.25f);
        }

        public void ShowMilestoneModal(string milestoneKey, string title, string description)
        {
            BuildUiIfNeeded();
            ResolveMilestoneIcon(milestoneKey, out Sprite icon, out Color discColor);
            _root.MilestonePopup.SetTitle("NEW!");
            _root.MilestonePopup.Setup(title, description, icon, discColor, Color.white);
            _root.MilestonePopup.Show();
        }

        public void ShowWinModal(int levelIndex, int totalLevels)
        {
            BuildUiIfNeeded();
            _root.WinPopup.Setup(levelIndex + 1, totalLevels);
            _root.WinPopup.Show();
        }

        public void ShowLoseModal()
        {
            ShowLoseModal(true);
        }

        public void ShowLoseModal(bool canContinue)
        {
            BuildUiIfNeeded();
            _root.LosePopup.Setup(canContinue);
            _root.LosePopup.Show();
        }

        public void ShowBoosterPick(CarDominoSimulation sim)
        {
            BuildUiIfNeeded();
            _root.LosePopup.Hide();
            _root.BoosterPickPopup.Show(sim.IsBoosterUnlocked, GetUnlockLevel);
        }

        public void HideAllModals()
        {
            if (_root != null)
            {
                _root.HideAllPopups();
            }
        }

        public void OpenLevelPicker()
        {
            BuildUiIfNeeded();
            _root.LevelPickerPopup.Refresh(_totalLevels, _currentLevelIndex, _clearedLevels);
            _root.LevelPickerPopup.Show();
        }

        public void OpenSettings()
        {
            BuildUiIfNeeded();
            _root.SettingsPopup.SetStates(_musicOn, _soundOn, _hapticsOn);
            _root.SettingsPopup.Show();
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildUiIfNeeded()
        {
            if (_root != null)
            {
                return;
            }

            if (_theme == null)
            {
                _theme = Resources.Load<UIThemeSO>(UIThemeSO.RESOURCE_PATH);
            }

            if (_uiRootPrefab == null)
            {
                Debug.LogError("[CarDominoUIManager] UI_Root prefab is not assigned. Run RTTools > Car Domino Loop > Build UI Prefabs.");
                return;
            }

            _root = Instantiate(_uiRootPrefab, transform);
            _root.name = _uiRootPrefab.name;
            _root.HideAllPopups();
            _root.TargetHint.Hide();
            _root.BoosterDock.gameObject.SetActive(false);
            SubscribeViewEvents();
            ApplyResponsiveLayout(true);
        }

        private void SubscribeViewEvents()
        {
            _root.TopBar.OnLevelClicked += OpenLevelPicker;
            _root.TopBar.OnRestartClicked += () => OnRestartClicked?.Invoke();
            _root.TopBar.OnSettingsClicked += OpenSettings;
            _root.BoosterDock.OnBoosterClicked += type => OnBoosterClicked?.Invoke(type);
            _root.TargetHint.OnCancelClicked += () => OnBoosterCancelClicked?.Invoke();

            _root.WinPopup.OnNextClicked += () => OnNextLevelClicked?.Invoke();
            _root.WinPopup.OnReplayClicked += () => OnRestartClicked?.Invoke();
            _root.LosePopup.OnContinueClicked += () => OnContinueClicked?.Invoke();
            _root.LosePopup.OnRetryClicked += () => OnRestartClicked?.Invoke();
            _root.BoosterPickPopup.OnBoosterPicked += HandleContinueBoosterPicked;
            _root.SettingsPopup.OnMusicToggleClicked += () => OnMusicToggleClicked?.Invoke();
            _root.SettingsPopup.OnSoundToggleClicked += () => OnSoundToggleClicked?.Invoke();
            _root.SettingsPopup.OnHapticsToggleClicked += () => OnHapticsToggleClicked?.Invoke();
            _root.SettingsPopup.OnRestartClicked += () => OnRestartClicked?.Invoke();
            _root.LevelPickerPopup.OnLevelSelected += index => OnSelectLevelClicked?.Invoke(index);
        }

        private void HandleContinueBoosterPicked(BoosterType booster)
        {
            _root.BoosterPickPopup.Hide();
            OnContinueBoosterPicked?.Invoke(booster);
        }

        private void UpdateBoosterButton(CarDominoSimulation sim, BoosterType type)
        {
            BoosterButtonView button = _root.BoosterDock.GetButton(type);
            if (button == null)
            {
                return;
            }

            int charges = sim.GetBoosterCharges(type);
            BoosterButtonState state;
            if (!sim.IsBoosterUnlocked(type))
            {
                state = BoosterButtonState.Locked;
            }
            else if (sim.ActiveBooster == type)
            {
                state = BoosterButtonState.Active;
            }
            else
            {
                state = charges > 0 ? BoosterButtonState.Ready : BoosterButtonState.Empty;
            }

            button.SetState(state, charges, GetUnlockLevel(type));
        }

        private static int GetUnlockLevel(BoosterType type)
        {
            return BoosterConfigSO.GetUnlockLevel(type);
        }

        private void ResolveMilestoneIcon(string key, out Sprite icon, out Color discColor)
        {
            discColor = _theme.Primary;
            switch (key)
            {
                case "anyQueue":
                    icon = _theme.GetIcon(UIIconType.AirLift);
                    discColor = _theme.AirLiftColor;
                    break;
                case "addSlot":
                    icon = _theme.GetIcon(UIIconType.AddSlot);
                    discColor = _theme.AddSlotColor;
                    break;
                case "ejectCol":
                    icon = _theme.GetIcon(UIIconType.Eject);
                    discColor = _theme.EjectColor;
                    break;
                case "blocker_linked":
                    icon = Resources.Load<Sprite>("Icons/icon_linked");
                    discColor = _theme.Surface;
                    break;
                case "blocker_mystery":
                    icon = Resources.Load<Sprite>("Icons/icon_mystery");
                    discColor = _theme.Surface;
                    break;
                case "blocker_shutter":
                    icon = Resources.Load<Sprite>("Icons/icon_shutter");
                    discColor = _theme.Surface;
                    break;
                default:
                    icon = _theme.GetIcon(UIIconType.Star);
                    break;
            }
        }

        private void ApplyResponsiveLayout(bool force)
        {
            if (_root == null)
            {
                return;
            }

            int w = Mathf.Max(1, Screen.width);
            int h = Mathf.Max(1, Screen.height);
            Rect safeArea = Screen.safeArea;
            if (!force && w == _lastScreenW && h == _lastScreenH && safeArea == _lastSafeArea)
            {
                return;
            }

            _lastScreenW = w;
            _lastScreenH = h;
            _lastSafeArea = safeArea;

            ComputeResponsiveMetrics(
                out float canvasW,
                out float canvasH,
                out bool isLandscape,
                out float topInset,
                out float bottomInset,
                out float leftInset,
                out float rightInset);

            _root.ApplyLayout(isLandscape, canvasW - leftInset - rightInset, canvasH - topInset - bottomInset, bottomInset);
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
            CanvasScaler scaler = _root.CanvasScaler;
            int w = Mathf.Max(1, Screen.width);
            int h = Mathf.Max(1, Screen.height);
            float aspect = w / (float)h;
            isLandscape = aspect > LANDSCAPE_ASPECT_THRESHOLD;

            if (isLandscape)
            {
                scaler.referenceResolution = new Vector2(REFERENCE_HEIGHT, REFERENCE_WIDTH);
                scaler.matchWidthOrHeight = 1f;
                canvasH = REFERENCE_WIDTH;
                canvasW = canvasH * aspect;
            }
            else
            {
                scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
                const float referenceAspect = (float)REFERENCE_WIDTH / REFERENCE_HEIGHT;
                if (aspect < referenceAspect)
                {
                    scaler.matchWidthOrHeight = 0f;
                    canvasW = REFERENCE_WIDTH;
                    canvasH = canvasW / Mathf.Max(0.25f, aspect);
                }
                else
                {
                    scaler.matchWidthOrHeight = 1f;
                    canvasH = REFERENCE_HEIGHT;
                    canvasW = canvasH * aspect;
                }
            }

            Rect safeArea = Screen.safeArea;
            if (safeArea.width <= 0f || safeArea.height <= 0f)
            {
                safeArea = new Rect(0f, 0f, w, h);
            }

            topInset = Mathf.Max(0f, (h - (safeArea.y + safeArea.height)) / h) * canvasH;
            bottomInset = Mathf.Max(0f, safeArea.y / h) * canvasH;
            leftInset = Mathf.Max(0f, safeArea.x / w) * canvasW;
            rightInset = Mathf.Max(0f, (w - (safeArea.x + safeArea.width)) / w) * canvasW;
        }

        private static string FormatBannerTitle(string title)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return DEFAULT_BANNER;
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
    }
}
