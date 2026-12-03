using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using F = CarDominoLoop.Editor.UIPrefabFactory;

namespace CarDominoLoop.Editor
{
    public static class UIPrefabBuilder
    {
        // =========================== CONSTANTS ===========================

        private const string PREFAB_DIR = "Assets/GameAssets/Prefabs/UI";
        private const string COMPONENTS_DIR = PREFAB_DIR + "/Components";
        private const string HUD_DIR = PREFAB_DIR + "/HUD";
        private const string POPUPS_DIR = PREFAB_DIR + "/Popups";
        private const string ROOT_PREFAB_PATH = PREFAB_DIR + "/UI_Root.prefab";
        private const string BANNER_MATERIAL_PATH = "Assets/GameAssets/Art Graphics/UI/Kit/Fredoka-Bold SDF Banner Outline.mat";
        private const string THEME_PATH = "Assets/Resources/UI/UITheme.asset";

        private const float BOOSTER_SIZE = 164f;
        private const float BOOSTER_SPACING = 28f;
        private const float PICK_BOOSTER_SCALE = 1.34f;
        private const float CLOSE_SIZE = 84f;
        private const float RIBBON_HEIGHT = 104f;
        private const float SHADOW_OFFSET = 18f;
        private const float SHADOW_GROW = 40f;
        private const float BANNER_HEIGHT = 165f;
        private const float BANNER_GOLD_HEIGHT = 10f;

        private static readonly Color BannerBlue = new Color(0.02f, 0.42f, 0.92f);
        private static readonly Color BannerGold = new Color(1f, 0.79f, 0.16f);
        private static readonly Color BannerOutline = new Color32(27, 44, 102, 255);
        private static readonly Color CardStroke = new Color(0.97f, 0.91f, 0.87f);
        private static readonly Color ProgressTrack = new Color(0.10f, 0.12f, 0.23f, 0.55f);
        private static readonly Color HintBackground = new Color(0.09f, 0.11f, 0.23f, 0.92f);

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Build UI Prefabs (overwrites)", false, 18)]
        public static void BuildPrefabs()
        {
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(THEME_PATH);
            if (theme == null)
            {
                Debug.LogError("[UIPrefabBuilder] UITheme missing. Run Build Placeholder UI Kit first.");
                return;
            }

            EnsureFolder(COMPONENTS_DIR);
            EnsureFolder(HUD_DIR);
            EnsureFolder(POPUPS_DIR);

            Material bannerMaterial = BuildBannerMaterial(theme);
            BoosterButtonView boosterButton = SavePrefab<BoosterButtonView>(BuildBoosterButton(theme), $"{COMPONENTS_DIR}/UI_BoosterButton.prefab");
            LevelCellView levelCell = SavePrefab<LevelCellView>(BuildLevelCell(theme), $"{COMPONENTS_DIR}/UI_LevelCell.prefab");

            HudTopBarView topBar = SavePrefab<HudTopBarView>(BuildTopBar(theme), $"{HUD_DIR}/HUD_TopBar.prefab");
            BoosterDockView dock = SavePrefab<BoosterDockView>(BuildBoosterDock(theme, boosterButton), $"{HUD_DIR}/HUD_BoosterDock.prefab");
            TargetHintView hint = SavePrefab<TargetHintView>(BuildTargetHint(theme), $"{HUD_DIR}/HUD_TargetHint.prefab");
            BottomBannerView banner = SavePrefab<BottomBannerView>(BuildBottomBanner(theme, bannerMaterial), $"{HUD_DIR}/HUD_BottomBanner.prefab");

            WinPopupView win = SavePrefab<WinPopupView>(BuildWinPopup(theme), $"{POPUPS_DIR}/Popup_Win.prefab");
            LosePopupView lose = SavePrefab<LosePopupView>(BuildLosePopup(theme), $"{POPUPS_DIR}/Popup_Lose.prefab");
            BoosterPickPopupView pick = SavePrefab<BoosterPickPopupView>(BuildBoosterPickPopup(theme, boosterButton), $"{POPUPS_DIR}/Popup_BoosterPick.prefab");
            MilestonePopupView milestone = SavePrefab<MilestonePopupView>(BuildMilestonePopup(theme), $"{POPUPS_DIR}/Popup_Milestone.prefab");
            SettingsPopupView settings = SavePrefab<SettingsPopupView>(BuildSettingsPopup(theme), $"{POPUPS_DIR}/Popup_Settings.prefab");
            LevelPickerPopupView picker = SavePrefab<LevelPickerPopupView>(BuildLevelPickerPopup(theme, levelCell), $"{POPUPS_DIR}/Popup_LevelPicker.prefab");

            UIRootView root = SavePrefab<UIRootView>(BuildRoot(topBar, dock, hint, banner, win, lose, pick, milestone, settings, picker), ROOT_PREFAB_PATH);
            AssignToSceneManager(root, theme);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UIPrefabBuilder] UI prefabs built under {PREFAB_DIR}");
        }

        // ========================= PRIVATE METHODS =======================

        private static GameObject BuildBoosterButton(UIThemeSO theme)
        {
            RectTransform root = F.CreateCentered("UI_BoosterButton", null, Vector2.zero, new Vector2(BOOSTER_SIZE, BOOSTER_SIZE));
            Image background = F.AddImage(root, theme.ButtonSprite, Color.white, true);
            Button button = F.AddButton(root, background);

            RectTransform discRect = F.CreateCentered("Disc", root, new Vector2(0f, 22f), new Vector2(92f, 92f));
            Image disc = F.AddImage(discRect, theme.BadgeSprite, theme.AirLiftColor);
            RectTransform iconRect = F.CreateCentered("Icon", discRect, Vector2.zero, new Vector2(58f, 58f));
            Image icon = F.AddImage(iconRect, theme.GetIcon(UIIconType.AirLift), theme.TextLight);

            RectTransform labelRect = F.CreateCentered("Label", root, new Vector2(0f, -46f), new Vector2(156f, 36f));
            TextMeshProUGUI label = F.AddText(labelRect, "AIR-LIFT", theme.FontBold, theme.CaptionSize, theme.TextDark);

            RectTransform badgeRect = F.CreateCentered("Badge", root, new Vector2(66f, 66f), new Vector2(58f, 58f));
            Image badge = F.AddImage(badgeRect, theme.BadgeSprite, theme.Positive);
            F.AddImage(F.CreateStretched("Ring", badgeRect), theme.BadgeRingSprite, Color.white);
            TextMeshProUGUI badgeText = F.AddText(F.CreateStretched("Count", badgeRect), "2", theme.FontBold, theme.CaptionSize, theme.TextLight);

            BoosterButtonView view = root.gameObject.AddComponent<BoosterButtonView>();
            F.SetReference(view, "_theme", theme);
            F.SetInt(view, "_boosterType", (int)BoosterType.AnyQueue);
            F.SetInt(view, "_iconType", (int)UIIconType.AirLift);
            F.SetReference(view, "_button", button);
            F.SetReference(view, "_background", background);
            F.SetReference(view, "_disc", disc);
            F.SetReference(view, "_icon", icon);
            F.SetReference(view, "_label", label);
            F.SetReference(view, "_badge", badge);
            F.SetReference(view, "_badgeText", badgeText);
            return root.gameObject;
        }

        private static GameObject BuildLevelCell(UIThemeSO theme)
        {
            RectTransform root = F.CreateCentered("UI_LevelCell", null, Vector2.zero, new Vector2(136f, 100f));
            Image background = F.AddImage(root, theme.ButtonFlatSprite, theme.Surface, true);
            Button button = F.AddButton(root, background);
            TextMeshProUGUI label = F.AddText(F.CreateStretched("Label", root), "1", theme.FontBold, 36f, theme.TextDark);

            LevelCellView view = root.gameObject.AddComponent<LevelCellView>();
            F.SetReference(view, "_theme", theme);
            F.SetReference(view, "_button", button);
            F.SetReference(view, "_background", background);
            F.SetReference(view, "_label", label);
            return root.gameObject;
        }

        private static GameObject BuildTopBar(UIThemeSO theme)
        {
            RectTransform root = F.CreateRect("HUD_TopBar", null, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero);
            root.offsetMin = new Vector2(28f, -136f);
            root.offsetMax = new Vector2(-28f, -24f);

            RectTransform pillRect = F.CreateRect("LevelPill", root, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(300f, 96f));
            Image pill = F.AddImage(pillRect, theme.PillSprite, theme.Primary, true);
            Button levelButton = F.AddButton(pillRect, pill);
            F.AddImage(F.CreateStretched("Stroke", pillRect), theme.PillBorderSprite, new Color(1f, 1f, 1f, 0.85f));
            TextMeshProUGUI levelText = F.AddText(F.CreateStretched("LevelText", pillRect), "Level 1", theme.FontBold, theme.HeadingSize, theme.TextLight);

            Button settingsButton = CreateHudIconButton("SettingsButton", root, 0f, theme, UIIconType.Settings);
            Button restartButton = CreateHudIconButton("RestartButton", root, -122f, theme, UIIconType.Restart);

            RectTransform track = F.CreateRect("Progress", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(520f, 40f));
            F.AddImage(track, theme.PillSprite, ProgressTrack);
            RectTransform fillArea = F.CreateStretched("FillArea", track);
            fillArea.offsetMin = new Vector2(5f, 5f);
            fillArea.offsetMax = new Vector2(-5f, -5f);
            RectTransform fill = F.CreateStretched("Fill", fillArea);
            fill.anchorMax = new Vector2(0f, 1f);
            Image fillImage = F.AddImage(fill, theme.PillSprite, theme.Positive);
            fillImage.pixelsPerUnitMultiplier = 2.2f;
            RectTransform progressLabelRect = F.CreateStretched("Label", track);
            TextMeshProUGUI progressLabel = F.AddText(progressLabelRect, "0 / 0", theme.FontBold, 24f, theme.TextLight);
            progressLabel.fontSharedMaterial = BuildBannerMaterial(theme);

            HudTopBarView view = root.gameObject.AddComponent<HudTopBarView>();
            F.SetReference(view, "_levelButton", levelButton);
            F.SetReference(view, "_levelText", levelText);
            F.SetReference(view, "_restartButton", restartButton);
            F.SetReference(view, "_settingsButton", settingsButton);
            F.SetReference(view, "_progressFill", fill);
            F.SetReference(view, "_progressLabel", progressLabel);
            return root.gameObject;
        }

        private static Button CreateHudIconButton(string name, Transform parent, float x, UIThemeSO theme, UIIconType icon)
        {
            Button button = F.CreateIconButton(name, parent, Vector2.zero, 104f, theme.ButtonSprite, Color.white, theme.GetIcon(icon), theme.Primary, 62f, out _);
            RectTransform rect = (RectTransform)button.transform;
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 4f);
            return button;
        }

        private static GameObject BuildBoosterDock(UIThemeSO theme, BoosterButtonView buttonPrefab)
        {
            float width = BOOSTER_SIZE * 3f + BOOSTER_SPACING * 2f;
            RectTransform root = F.CreateRect("HUD_BoosterDock", null, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, UIRootView.BANNER_HEIGHT_PORTRAIT + UIRootView.DOCK_GAP_ABOVE_BANNER), new Vector2(width, BOOSTER_SIZE));
            HorizontalLayoutGroup layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = BOOSTER_SPACING;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            BoosterButtonView[] buttons = CreateBoosterSet(theme, buttonPrefab, root, 0f, 1f);
            BoosterDockView view = root.gameObject.AddComponent<BoosterDockView>();
            F.SetReferences(view, "_buttons", buttons);
            return root.gameObject;
        }

        private static BoosterButtonView[] CreateBoosterSet(UIThemeSO theme, BoosterButtonView prefab, Transform parent, float spacing, float scale)
        {
            BoosterType[] types = { BoosterType.AnyQueue, BoosterType.AddSlot, BoosterType.EjectCol };
            UIIconType[] icons = { UIIconType.AirLift, UIIconType.AddSlot, UIIconType.Eject };
            string[] labels = { "AIR-LIFT", "+1 SLOT", "EJECT" };
            BoosterButtonView[] buttons = new BoosterButtonView[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                Transform holder = parent;
                if (spacing > 0f)
                {
                    RectTransform slot = F.CreateCentered($"Slot_{i}", parent, new Vector2((i - 1) * spacing, 0f), new Vector2(BOOSTER_SIZE, BOOSTER_SIZE));
                    slot.localScale = Vector3.one * scale;
                    holder = slot;
                }

                BoosterButtonView button = (BoosterButtonView)PrefabUtility.InstantiatePrefab(prefab, holder);
                button.name = $"Booster_{labels[i].Replace("+", string.Empty).Replace(" ", string.Empty)}";
                RectTransform rect = (RectTransform)button.transform;
                rect.anchoredPosition = Vector2.zero;

                F.SetInt(button, "_boosterType", (int)types[i]);
                F.SetInt(button, "_iconType", (int)icons[i]);
                TextMeshProUGUI label = button.transform.Find("Label").GetComponent<TextMeshProUGUI>();
                label.text = labels[i];
                Image disc = button.transform.Find("Disc").GetComponent<Image>();
                disc.color = theme.GetBoosterColor(types[i]);
                Image icon = disc.transform.Find("Icon").GetComponent<Image>();
                icon.sprite = theme.GetIcon(icons[i]);
                RecordOverrides(button.gameObject, rect, label, disc, icon);
                buttons[i] = button;
            }

            return buttons;
        }

        private static GameObject BuildTargetHint(UIThemeSO theme)
        {
            float y = UIRootView.BANNER_HEIGHT_PORTRAIT + UIRootView.DOCK_GAP_ABOVE_BANNER + UIRootView.DOCK_HEIGHT + UIRootView.HINT_GAP_ABOVE_DOCK;
            RectTransform root = F.CreateRect("HUD_TargetHint", null, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, y), new Vector2(680f, 76f));
            F.AddImage(root, theme.PillSprite, HintBackground, true);
            F.AddImage(F.CreateStretched("Stroke", root), theme.PillBorderSprite, theme.Accent);
            RectTransform textRect = F.CreateCentered("HintText", root, new Vector2(-30f, 0f), new Vector2(560f, 70f));
            TextMeshProUGUI text = F.AddText(textRect, "TAP ANY CAR IN THE QUEUE", theme.FontBold, 28f, theme.Accent);
            Button cancel = F.CreateIconButton("CancelButton", root, new Vector2(300f, 0f), 56f, theme.BadgeSprite, theme.Accent,
                theme.GetIcon(UIIconType.Close), theme.Primary, 28f, out Image cancelIcon);
            ((RectTransform)cancelIcon.transform).anchoredPosition = Vector2.zero;

            TargetHintView view = root.gameObject.AddComponent<TargetHintView>();
            F.SetReference(view, "_text", text);
            F.SetReference(view, "_cancelButton", cancel);
            return root.gameObject;
        }

        private static GameObject BuildBottomBanner(UIThemeSO theme, Material bannerMaterial)
        {
            RectTransform root = F.CreateRect("HUD_BottomBanner", null, Vector2.zero, new Vector2(1f, 0f), new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
            root.offsetMin = new Vector2(-20f, 0f);
            root.offsetMax = new Vector2(20f, BANNER_HEIGHT);
            F.AddImage(root, theme.WhiteSprite, BannerBlue, true);
            root.gameObject.AddComponent<RectMask2D>();

            RectTransform gold = F.CreateRect("GoldBorder", root, new Vector2(0f, 1f), Vector2.one, new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, BANNER_GOLD_HEIGHT));
            F.AddImage(gold, theme.WhiteSprite, BannerGold);

            RectTransform sheen = F.CreateRect("Sheen", root, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(220f, 0f));
            sheen.localRotation = Quaternion.Euler(0f, 0f, -18f);
            F.AddImage(sheen, theme.WhiteSprite, new Color(1f, 1f, 1f, 0.16f));

            RectTransform textRect = F.CreateStretched("BannerText", root);
            textRect.offsetMin = new Vector2(24f, 0f);
            textRect.offsetMax = new Vector2(-24f, -2f);
            TextMeshProUGUI text = F.AddText(textRect, "TAP TO <color=#FFD93D>SEND</color>", theme.FontBold, 56f, Color.white);
            text.fontSharedMaterial = bannerMaterial;

            BottomBannerView view = root.gameObject.AddComponent<BottomBannerView>();
            F.SetReference(view, "_text", text);
            F.SetReference(view, "_sheen", sheen);
            return root.gameObject;
        }

        private static GameObject BuildWinPopup(UIThemeSO theme)
        {
            GameObject root = BuildPopupFrame("Popup_Win", theme, new Vector2(820f, 780f), theme.Positive, "LEVEL CLEAR!", false, out RectTransform card, out TextMeshProUGUI title, out Button close);
            Image[] stars = new Image[3];
            float[] starX = { -150f, 0f, 150f };
            float[] starY = { 200f, 215f, 200f };
            float[] starSize = { 120f, 150f, 120f };
            float[] starTilt = { 14f, 0f, -14f };
            for (int i = 0; i < stars.Length; i++)
            {
                RectTransform starRect = F.CreateCentered($"Star_{i}", card, new Vector2(starX[i], starY[i]), new Vector2(starSize[i], starSize[i]));
                starRect.localRotation = Quaternion.Euler(0f, 0f, starTilt[i]);
                stars[i] = F.AddImage(starRect, theme.GetIcon(UIIconType.Star), Color.white);
            }

            RectTransform subtitleRect = F.CreateCentered("Subtitle", card, new Vector2(0f, 90f), new Vector2(700f, 80f));
            TextMeshProUGUI subtitle = F.AddText(subtitleRect, "Level 1 complete - ready for the next?", theme.FontSemiBold, theme.BodySize, theme.TextMuted, TextAlignmentOptions.Center, true);
            Button next = F.CreateLabelButton("NextButton", card, new Vector2(0f, -60f), new Vector2(600f, 128f), theme.ButtonSprite, theme.Positive,
                "NEXT LEVEL", theme.FontBold, theme.HeadingSize, theme.TextLight, out TextMeshProUGUI nextLabel);
            Button replay = F.CreateLabelButton("ReplayButton", card, new Vector2(0f, -215f), new Vector2(600f, 104f), theme.ButtonFlatSprite, theme.Surface,
                "Replay Level", theme.FontSemiBold, 34f, theme.TextDark, out _);

            WinPopupView view = root.AddComponent<WinPopupView>();
            WireFrame(view, card, title, close);
            F.SetReferences(view, "_stars", stars);
            F.SetReference(view, "_subtitleText", subtitle);
            F.SetReference(view, "_nextButton", next);
            F.SetReference(view, "_nextLabel", nextLabel);
            F.SetReference(view, "_replayButton", replay);
            return root;
        }

        private static GameObject BuildLosePopup(UIThemeSO theme)
        {
            GameObject root = BuildPopupFrame("Popup_Lose", theme, new Vector2(820f, 640f), theme.Negative, "TRAFFIC JAM!", false, out RectTransform card, out TextMeshProUGUI title, out Button close);
            RectTransform reasonRect = F.CreateCentered("Reason", card, new Vector2(0f, 165f), new Vector2(700f, 120f));
            TextMeshProUGUI reason = F.AddText(reasonRect, "The loop is full. Watch an ad to continue with a booster of your choice.", theme.FontSemiBold, theme.BodySize, theme.TextMuted, TextAlignmentOptions.Center, true);

            Button continueButton = F.CreateLabelButton("ContinueButton", card, new Vector2(0f, 10f), new Vector2(600f, 132f), theme.ButtonSprite, theme.Info,
                "CONTINUE", theme.FontBold, theme.HeadingSize, theme.TextLight, out TextMeshProUGUI continueLabel);
            continueLabel.rectTransform.offsetMin = new Vector2(120f, 4f);
            RectTransform adIcon = F.CreateCentered("AdIcon", continueButton.transform, new Vector2(-210f, 6f), new Vector2(72f, 72f));
            F.AddImage(adIcon, theme.GetIcon(UIIconType.AdVideo), theme.TextLight);

            Button retry = F.CreateLabelButton("RetryButton", card, new Vector2(0f, -160f), new Vector2(600f, 120f), theme.ButtonSprite, theme.Negative,
                "TRY AGAIN", theme.FontBold, theme.HeadingSize, theme.TextLight, out _);

            LosePopupView view = root.AddComponent<LosePopupView>();
            WireFrame(view, card, title, close);
            F.SetReference(view, "_reasonText", reason);
            F.SetReference(view, "_continueButton", continueButton);
            F.SetReference(view, "_retryButton", retry);
            return root;
        }

        private static GameObject BuildBoosterPickPopup(UIThemeSO theme, BoosterButtonView buttonPrefab)
        {
            GameObject root = BuildPopupFrame("Popup_BoosterPick", theme, new Vector2(900f, 620f), theme.Info, "PICK A BOOSTER", false, out RectTransform card, out TextMeshProUGUI title, out Button close);
            RectTransform subtitleRect = F.CreateCentered("Subtitle", card, new Vector2(0f, 175f), new Vector2(760f, 80f));
            F.AddText(subtitleRect, "Choose one and get back on the road!", theme.FontSemiBold, theme.BodySize, theme.TextMuted, TextAlignmentOptions.Center, true);

            RectTransform options = F.CreateCentered("Options", card, new Vector2(0f, -40f), new Vector2(780f, 240f));
            BoosterButtonView[] buttons = CreateBoosterSet(theme, buttonPrefab, options, 260f, PICK_BOOSTER_SCALE);

            BoosterPickPopupView view = root.AddComponent<BoosterPickPopupView>();
            WireFrame(view, card, title, close);
            F.SetReferences(view, "_options", buttons);
            return root;
        }

        private static GameObject BuildMilestonePopup(UIThemeSO theme)
        {
            GameObject root = BuildPopupFrame("Popup_Milestone", theme, new Vector2(820f, 720f), theme.Positive, "NEW!", false, out RectTransform card, out TextMeshProUGUI title, out Button close);
            RectTransform discRect = F.CreateCentered("IconDisc", card, new Vector2(0f, 170f), new Vector2(170f, 170f));
            Image disc = F.AddImage(discRect, theme.BadgeSprite, theme.AirLiftColor);
            RectTransform iconRect = F.CreateCentered("Icon", discRect, Vector2.zero, new Vector2(110f, 110f));
            Image icon = F.AddImage(iconRect, theme.GetIcon(UIIconType.AirLift), Color.white);

            RectTransform headlineRect = F.CreateCentered("Headline", card, new Vector2(0f, 20f), new Vector2(740f, 70f));
            TextMeshProUGUI headline = F.AddText(headlineRect, "AIR-LIFT UNLOCKED!", theme.FontBold, 44f, theme.TextDark);
            RectTransform descriptionRect = F.CreateCentered("Description", card, new Vector2(0f, -95f), new Vector2(720f, 150f));
            TextMeshProUGUI description = F.AddText(descriptionRect, "Tap Air-Lift, then tap any car in the queue.", theme.FontSemiBold, 30f, theme.TextMuted, TextAlignmentOptions.Center, true);
            Button confirm = F.CreateLabelButton("ConfirmButton", card, new Vector2(0f, -250f), new Vector2(520f, 120f), theme.ButtonSprite, theme.Positive,
                "AWESOME!", theme.FontBold, theme.HeadingSize, theme.TextLight, out _);

            MilestonePopupView view = root.AddComponent<MilestonePopupView>();
            WireFrame(view, card, title, close);
            F.SetReference(view, "_iconDisc", disc);
            F.SetReference(view, "_icon", icon);
            F.SetReference(view, "_headlineText", headline);
            F.SetReference(view, "_descriptionText", description);
            F.SetReference(view, "_confirmButton", confirm);
            return root;
        }

        private static GameObject BuildSettingsPopup(UIThemeSO theme)
        {
            GameObject root = BuildPopupFrame("Popup_Settings", theme, new Vector2(820f, 800f), theme.Primary, "SETTINGS", true, out RectTransform card, out TextMeshProUGUI title, out Button close);
            SettingsToggleView music = BuildToggleRow(card, theme, "Music", 220f, UIIconType.MusicOn, UIIconType.MusicOff);
            SettingsToggleView sound = BuildToggleRow(card, theme, "Sound", 85f, UIIconType.SoundOn, UIIconType.SoundOff);
            SettingsToggleView haptics = BuildToggleRow(card, theme, "Haptics", -50f, UIIconType.HapticsOn, UIIconType.HapticsOff);

            Button restart = F.CreateLabelButton("RestartButton", card, new Vector2(0f, -225f), new Vector2(600f, 120f), theme.ButtonSprite, theme.Accent,
                "RESTART LEVEL", theme.FontBold, 36f, theme.TextDark, out TextMeshProUGUI restartLabel);
            restartLabel.rectTransform.offsetMin = new Vector2(90f, 4f);
            RectTransform restartIcon = F.CreateCentered("Icon", restart.transform, new Vector2(-205f, 6f), new Vector2(60f, 60f));
            F.AddImage(restartIcon, theme.GetIcon(UIIconType.Restart), theme.TextDark);

            SettingsPopupView view = root.AddComponent<SettingsPopupView>();
            WireFrame(view, card, title, close);
            F.SetReference(view, "_musicToggle", music);
            F.SetReference(view, "_soundToggle", sound);
            F.SetReference(view, "_hapticsToggle", haptics);
            F.SetReference(view, "_restartButton", restart);
            return root;
        }

        private static SettingsToggleView BuildToggleRow(Transform card, UIThemeSO theme, string label, float y, UIIconType onIcon, UIIconType offIcon)
        {
            RectTransform row = F.CreateCentered($"Row_{label}", card, new Vector2(0f, y), new Vector2(620f, 124f));
            RectTransform labelRect = F.CreateRect("Label", row, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(400f, 80f));
            F.AddText(labelRect, label, theme.FontBold, theme.HeadingSize, theme.TextDark, TextAlignmentOptions.Left);

            Button button = F.CreateIconButton("Toggle", row, Vector2.zero, 124f, theme.ButtonSprite, theme.Positive, theme.GetIcon(onIcon), theme.TextLight, 76f, out Image icon);
            RectTransform buttonRect = (RectTransform)button.transform;
            buttonRect.anchorMin = new Vector2(1f, 0.5f);
            buttonRect.anchorMax = new Vector2(1f, 0.5f);
            buttonRect.pivot = new Vector2(1f, 0.5f);
            buttonRect.anchoredPosition = Vector2.zero;

            SettingsToggleView view = row.gameObject.AddComponent<SettingsToggleView>();
            F.SetReference(view, "_theme", theme);
            F.SetInt(view, "_onIcon", (int)onIcon);
            F.SetInt(view, "_offIcon", (int)offIcon);
            F.SetReference(view, "_button", button);
            F.SetReference(view, "_background", button.targetGraphic);
            F.SetReference(view, "_icon", icon);
            return view;
        }

        private static GameObject BuildLevelPickerPopup(UIThemeSO theme, LevelCellView cellPrefab)
        {
            GameObject root = BuildPopupFrame("Popup_LevelPicker", theme, new Vector2(880f, 880f), theme.Primary, "SELECT LEVEL", true, out RectTransform card, out TextMeshProUGUI title, out Button close);
            RectTransform grid = F.CreateCentered("Grid", card, new Vector2(0f, -40f), new Vector2(760f, 680f));
            GridLayoutGroup layout = grid.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(136f, 100f);
            layout.spacing = new Vector2(18f, 16f);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = 5;
            layout.childAlignment = TextAnchor.UpperCenter;

            LevelPickerPopupView view = root.AddComponent<LevelPickerPopupView>();
            WireFrame(view, card, title, close);
            F.SetReference(view, "_grid", grid);
            F.SetReference(view, "_cellPrefab", cellPrefab);
            return root;
        }

        private static GameObject BuildPopupFrame(string name, UIThemeSO theme, Vector2 cardSize, Color ribbonColor, string titleText, bool hasClose,
            out RectTransform card, out TextMeshProUGUI title, out Button close)
        {
            RectTransform root = F.CreateRect(name, null, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            F.AddImage(root, theme.WhiteSprite, theme.Overlay, true);

            card = F.CreateCentered("Card", root, Vector2.zero, cardSize);
            F.AddImage(F.CreateCentered("Shadow", card, new Vector2(0f, -SHADOW_OFFSET), cardSize + new Vector2(SHADOW_GROW, SHADOW_GROW)), theme.CardShadowSprite, theme.Shadow);
            F.AddImage(F.CreateCentered("Body", card, Vector2.zero, cardSize), theme.CardSprite, theme.CardBackground, true);
            F.AddImage(F.CreateCentered("Stroke", card, Vector2.zero, cardSize), theme.CardBorderSprite, CardStroke);

            float ribbonWidth = Mathf.Min(560f, cardSize.x - 160f);
            RectTransform ribbon = F.CreateCentered("Ribbon", card, new Vector2(0f, cardSize.y * 0.5f), new Vector2(ribbonWidth, RIBBON_HEIGHT));
            F.AddImage(ribbon, theme.PillSprite, ribbonColor);
            RectTransform titleRect = F.CreateStretched("Title", ribbon);
            titleRect.offsetMin = new Vector2(24f, 2f);
            titleRect.offsetMax = new Vector2(-24f, 2f);
            title = F.AddText(titleRect, titleText, theme.FontBold, 50f, theme.TextLight);
            title.enableAutoSizing = true;
            title.fontSizeMin = 30f;
            title.fontSizeMax = 50f;

            close = null;
            if (hasClose)
            {
                Vector2 corner = new Vector2(cardSize.x * 0.5f - 24f, cardSize.y * 0.5f - 24f);
                close = F.CreateIconButton("CloseButton", card, corner, CLOSE_SIZE, theme.BadgeSprite, theme.Primary, theme.GetIcon(UIIconType.Close), theme.TextLight, 40f, out Image closeIcon);
                ((RectTransform)closeIcon.transform).anchoredPosition = Vector2.zero;
            }

            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        private static void WireFrame(PopupView view, RectTransform card, TextMeshProUGUI title, Button close)
        {
            F.SetReference(view, "_card", card);
            F.SetReference(view, "_titleText", title);
            F.SetReference(view, "_closeButton", close);
        }

        private static GameObject BuildRoot(HudTopBarView topBar, BoosterDockView dock, TargetHintView hint, BottomBannerView banner,
            WinPopupView win, LosePopupView lose, BoosterPickPopupView pick, MilestonePopupView milestone, SettingsPopupView settings, LevelPickerPopupView picker)
        {
            GameObject root = new GameObject("UI_Root", typeof(RectTransform));
            root.layer = LayerMask.NameToLayer("UI");
            Canvas canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            CanvasScaler scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();

            RectTransform safeArea = F.CreateStretched("SafeArea", root.transform);
            safeArea.gameObject.AddComponent<SafeAreaFitter>();
            HudTopBarView topBarInstance = InstantiateNested(topBar, safeArea);
            BoosterDockView dockInstance = InstantiateNested(dock, safeArea);
            TargetHintView hintInstance = InstantiateNested(hint, safeArea);
            BottomBannerView bannerInstance = InstantiateNested(banner, root.transform);

            RectTransform popups = F.CreateStretched("Popups", root.transform);
            WinPopupView winInstance = InstantiateNested(win, popups);
            LosePopupView loseInstance = InstantiateNested(lose, popups);
            BoosterPickPopupView pickInstance = InstantiateNested(pick, popups);
            MilestonePopupView milestoneInstance = InstantiateNested(milestone, popups);
            SettingsPopupView settingsInstance = InstantiateNested(settings, popups);
            LevelPickerPopupView pickerInstance = InstantiateNested(picker, popups);

            UIRootView view = root.AddComponent<UIRootView>();
            F.SetReference(view, "_canvas", canvas);
            F.SetReference(view, "_canvasScaler", scaler);
            F.SetReference(view, "_safeArea", safeArea);
            F.SetReference(view, "_topBar", topBarInstance);
            F.SetReference(view, "_boosterDock", dockInstance);
            F.SetReference(view, "_targetHint", hintInstance);
            F.SetReference(view, "_bottomBanner", bannerInstance);
            F.SetReference(view, "_winPopup", winInstance);
            F.SetReference(view, "_losePopup", loseInstance);
            F.SetReference(view, "_boosterPickPopup", pickInstance);
            F.SetReference(view, "_milestonePopup", milestoneInstance);
            F.SetReference(view, "_settingsPopup", settingsInstance);
            F.SetReference(view, "_levelPickerPopup", pickerInstance);
            return root;
        }

        private static T InstantiateNested<T>(T prefab, Transform parent) where T : Component
        {
            return (T)PrefabUtility.InstantiatePrefab(prefab, parent);
        }

        private static void RecordOverrides(params Object[] targets)
        {
            foreach (Object target in targets)
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
        }

        private static Material BuildBannerMaterial(UIThemeSO theme)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(BANNER_MATERIAL_PATH);
            if (material == null)
            {
                material = new Material(theme.FontBold.material);
                AssetDatabase.CreateAsset(material, BANNER_MATERIAL_PATH);
            }

            material.CopyPropertiesFromMaterial(theme.FontBold.material);
            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.24f);
            material.SetColor("_OutlineColor", BannerOutline);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static T SavePrefab<T>(GameObject instance, string path) where T : Component
        {
            GameObject asset = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return asset.GetComponent<T>();
        }

        private static void AssignToSceneManager(UIRootView rootPrefab, UIThemeSO theme)
        {
            CarDominoUIManager manager = Object.FindObjectOfType<CarDominoUIManager>();
            if (manager == null)
            {
                Debug.LogWarning("[UIPrefabBuilder] No CarDominoUIManager in the open scene; assign UI_Root manually.");
                return;
            }

            F.SetReference(manager, "_uiRootPrefab", rootPrefab);
            F.SetReference(manager, "_theme", theme);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            EditorSceneManager.SaveScene(manager.gameObject.scene);
        }

        private static void EnsureFolder(string assetFolder)
        {
            if (AssetDatabase.IsValidFolder(assetFolder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(assetFolder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(assetFolder));
        }
    }
}
