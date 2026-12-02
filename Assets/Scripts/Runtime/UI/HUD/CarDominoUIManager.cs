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
        private Sprite _whiteSprite;

        private TextMeshProUGUI _lvlBadgeText;
        private TextMeshProUGUI _lvlCountText;
        private TextMeshProUGUI _speedBtnText;
        private Image _speedBtnBg;
        private Image _hapticsBtnBg;
        private Image _soundBtnBg;
        private RectTransform _progressFillRect;
        private float _targetProgress;
        private float _currentProgress;

        private TextMeshProUGUI _bannerText;
        private RectTransform _bannerSheenRect;
        private float _sheenTimer;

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
        public event Action OnSpeedToggleClicked;
        public event Action OnSoundToggleClicked;
        public event Action OnHapticsToggleClicked;
        public event Action OnNextLevelClicked;
        public event Action<int> OnSelectLevelClicked;

        // ======================= UNITY CALLBACKS =========================

        public override void Awake()
        {
            base.Awake();
            BuildUiHierarchyIfNeeded();
        }

        private void Update()
        {
            if (_progressFillRect != null)
            {
                _currentProgress = Mathf.Lerp(_currentProgress, _targetProgress, Time.unscaledDeltaTime * 10f);
                _progressFillRect.anchorMax = new Vector2(Mathf.Clamp01(_currentProgress), 1f);
            }

            if (_bannerSheenRect != null)
            {
                _sheenTimer = (_sheenTimer + Time.unscaledDeltaTime) % 4.2f;
                float norm = Mathf.Clamp01((_sheenTimer - 2.6f) / 1.6f);
                float x = Mathf.Lerp(-750f, 750f, norm);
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

        public void UpdateToggleStates(float speedMult, bool soundOn, bool hapticsOn)
        {
            if (_speedBtnText != null)
            {
                bool fast = speedMult > 1.05f;
                _speedBtnText.text = fast ? "1.5x" : "1x";
                _speedBtnBg.color = fast ? new Color(1f, 0.78f, 0.22f) : Color.white;
            }

            if (_soundBtnBg != null)
            {
                _soundBtnBg.color = soundOn ? Color.white : new Color(0.78f, 0.81f, 0.89f);
            }

            if (_hapticsBtnBg != null)
            {
                _hapticsBtnBg.color = hapticsOn ? Color.white : new Color(0.78f, 0.81f, 0.89f);
            }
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

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(REFERENCE_WIDTH, REFERENCE_HEIGHT);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildTopHud(canvasObj.transform);
            BuildProgressBar(canvasObj.transform);
            BuildBottomBanner(canvasObj.transform);
            BuildWinModal(canvasObj.transform);
            BuildLoseModal(canvasObj.transform);
            BuildLevelPickerModal(canvasObj.transform);
        }

        private void BuildTopHud(Transform root)
        {
            RectTransform bar = CreateRect("TopHudBar", root, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            bar.offsetMin = new Vector2(28f, -126f);
            bar.offsetMax = new Vector2(-28f, -24f);

            // Level Selector Pill (Left)
            Button lvlBtn = CreatePillButton("LevelPickerBtn", bar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(285f, 82f), new Color(0.18f, 0.21f, 0.36f), new Color(0.97f, 0.91f, 0.87f));
            lvlBtn.onClick.AddListener(OpenLevelPicker);

            RectTransform badgeBg = CreateRoundedBox("LvlBadge", lvlBtn.transform, new Color(1f, 0.78f, 0.22f));
            badgeBg.anchorMin = new Vector2(0f, 0.5f);
            badgeBg.anchorMax = new Vector2(0f, 0.5f);
            badgeBg.pivot = new Vector2(0f, 0.5f);
            badgeBg.anchoredPosition = new Vector2(12f, 0f);
            badgeBg.sizeDelta = new Vector2(118f, 56f);

            _lvlBadgeText = CreateTmpText("LvlBadgeText", badgeBg, "LVL 1", 28f, new Color(0.29f, 0.14f, 0f), FontStyles.Bold);
            _lvlCountText = CreateTmpText("LvlCountText", lvlBtn.transform, "1 / 30", 30f, Color.white, FontStyles.Bold);
            _lvlCountText.rectTransform.offsetMin = new Vector2(130f, 0f);

            // Action Buttons (Right)
            float btnSize = 82f;
            float gap = 14f;

            Button restartBtn = CreateIconButton("RestartBtn", bar, new Vector2(1f, 0.5f), new Vector2(-btnSize * 0.5f, 0f), btnSize, "RST", out _);
            restartBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());

            Button soundBtn = CreateIconButton("SoundBtn", bar, new Vector2(1f, 0.5f), new Vector2(-btnSize * 1.5f - gap, 0f), btnSize, "SFX", out _soundBtnBg);
            soundBtn.onClick.AddListener(() => OnSoundToggleClicked?.Invoke());

            Button hapticsBtn = CreateIconButton("HapticsBtn", bar, new Vector2(1f, 0.5f), new Vector2(-btnSize * 2.5f - gap * 2f, 0f), btnSize, "VIB", out _hapticsBtnBg);
            hapticsBtn.onClick.AddListener(() => OnHapticsToggleClicked?.Invoke());

            Button speedBtn = CreateIconButton("SpeedBtn", bar, new Vector2(1f, 0.5f), new Vector2(-btnSize * 3.5f - gap * 3f, 0f), btnSize, "1x", out _speedBtnBg);
            _speedBtnText = speedBtn.GetComponentInChildren<TextMeshProUGUI>();
            speedBtn.onClick.AddListener(() => OnSpeedToggleClicked?.Invoke());
        }

        private void BuildProgressBar(Transform root)
        {
            RectTransform wrap = CreateRoundedBox("ProgressBarWrap", root, new Color(0.10f, 0.12f, 0.23f, 0.55f));
            wrap.anchorMin = new Vector2(0.5f, 1f);
            wrap.anchorMax = new Vector2(0.5f, 1f);
            wrap.pivot = new Vector2(0.5f, 1f);
            wrap.anchoredPosition = new Vector2(0f, -138f);
            wrap.sizeDelta = new Vector2(460f, 22f);

            UnityEngine.UI.Outline outline = wrap.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor = new Color(1f, 1f, 1f, 0.55f);
            outline.effectDistance = new Vector2(3f, 3f);

            RectTransform fillArea = CreateRect("FillArea", wrap, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f));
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

        private void BuildBottomBanner(Transform root)
        {
            RectTransform banner = CreateRect("BottomBanner", root, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f));
            banner.offsetMin = new Vector2(-20f, 0f);
            banner.offsetMax = new Vector2(20f, 165f);

            Image bg = banner.gameObject.AddComponent<Image>();
            bg.sprite = _whiteSprite;
            bg.color = new Color(0.02f, 0.42f, 0.92f);

            RectTransform goldBorder = CreateRect("GoldBorder", banner, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f));
            goldBorder.sizeDelta = new Vector2(0f, 10f);
            Image goldImg = goldBorder.gameObject.AddComponent<Image>();
            goldImg.sprite = _whiteSprite;
            goldImg.color = new Color(1f, 0.79f, 0.16f);

            banner.gameObject.AddComponent<RectMask2D>();
            _bannerSheenRect = CreateRect("BannerSheen", banner, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f));
            _bannerSheenRect.sizeDelta = new Vector2(220f, 0f);
            _bannerSheenRect.localRotation = Quaternion.Euler(0f, 0f, -18f);
            Image sheenImg = _bannerSheenRect.gameObject.AddComponent<Image>();
            sheenImg.sprite = _whiteSprite;
            sheenImg.color = new Color(1f, 1f, 1f, 0.16f);

            _bannerText = CreateTmpText("BannerText", banner, "TAP TO <color=#FFD93D>SEND</color>", 56f, Color.white, FontStyles.Bold);
            _bannerText.outlineWidth = 0.24f;
            _bannerText.outlineColor = new Color32(27, 44, 102, 255);
        }

        private void BuildWinModal(Transform root)
        {
            _winModal = CreateModalOverlay("WinModal", root, out RectTransform card);
            CreateTmpText("Stars", card, "* * *", 72f, new Color(1f, 0.78f, 0.16f), FontStyles.Bold, new Vector2(0f, 175f), new Vector2(700f, 90f));
            _winTitleText = CreateTmpText("WinTitle", card, "LEVEL CLEAR!", 54f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold, new Vector2(0f, 88f), new Vector2(760f, 80f));
            _winSubText = CreateTmpText("WinSub", card, "Smooth domino sorting!", 32f, new Color(0.42f, 0.45f, 0.60f), FontStyles.Bold, new Vector2(0f, 14f), new Vector2(720f, 80f));

            Button nextBtn = CreateActionModalButton("NextLevelBtn", card, "NEXT LEVEL", new Color(0.18f, 0.78f, 0.38f), Color.white, new Vector2(0f, -92f), new Vector2(680f, 102f), out _winNextBtnText);
            nextBtn.onClick.AddListener(() => OnNextLevelClicked?.Invoke());

            Button replayBtn = CreateActionModalButton("ReplayWinBtn", card, "Replay Level", new Color(0.91f, 0.93f, 0.98f), new Color(0.24f, 0.27f, 0.45f), new Vector2(0f, -206f), new Vector2(680f, 86f), out _);
            replayBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());
        }

        private void BuildLoseModal(Transform root)
        {
            _loseModal = CreateModalOverlay("LoseModal", root, out RectTransform card);
            CreateTmpText("JamIcon", card, "TRAFFIC JAM!", 56f, new Color(0.91f, 0.23f, 0.23f), FontStyles.Bold, new Vector2(0f, 110f), new Vector2(740f, 90f));
            CreateTmpText("LoseSub", card, "The conveyor loop is full with no matching lanes.", 32f, new Color(0.42f, 0.45f, 0.60f), FontStyles.Bold, new Vector2(0f, 10f), new Vector2(700f, 110f));

            Button retryBtn = CreateActionModalButton("RetryLoseBtn", card, "TRY AGAIN", new Color(0.92f, 0.28f, 0.24f), Color.white, new Vector2(0f, -120f), new Vector2(680f, 106f), out _);
            retryBtn.onClick.AddListener(() => OnRestartClicked?.Invoke());
        }

        private void BuildLevelPickerModal(Transform root)
        {
            _levelPickerModal = CreateModalOverlay("LevelPickerModal", root, out RectTransform card, new Vector2(880f, 920f));
            CreateTmpText("SelectTitle", card, "SELECT LEVEL", 50f, new Color(0.15f, 0.18f, 0.35f), FontStyles.Bold, new Vector2(0f, 385f), new Vector2(740f, 80f));

            RectTransform gridRoot = CreateRect("LevelGrid", card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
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

            Button closeBtn = CreateActionModalButton("CloseLevelsBtn", card, "Close", new Color(0.91f, 0.93f, 0.98f), new Color(0.24f, 0.27f, 0.45f), new Vector2(0f, -380f), new Vector2(680f, 86f), out _);
            closeBtn.onClick.AddListener(() => _levelPickerModal.SetActive(false));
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
    }
}
