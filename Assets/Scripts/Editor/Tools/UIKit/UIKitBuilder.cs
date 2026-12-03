using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEngine;
using Sdf = CarDominoLoop.Editor.UIKitSdf;

namespace CarDominoLoop.Editor
{
    public static class UIKitBuilder
    {
        // =========================== CONSTANTS ===========================

        private const string KIT_DIR = "Assets/GameAssets/Art Graphics/UI/Kit";
        private const string PANELS_DIR = KIT_DIR + "/Panels";
        private const string ICONS_DIR = KIT_DIR + "/Icons";
        private const string THEME_DIR = "Assets/Resources/UI";
        private const string THEME_PATH = THEME_DIR + "/UITheme.asset";
        private const string FONT_DIR = "Assets/GameAssets/Art Graphics/Fonts/Fredoka/TMP_Assets";
        private const string LEGACY_ICON_DIR = "Assets/Resources/Icons";
        private const float PIXELS_PER_UNIT = 100f;
        private const string ICON_PREFIX = "icon_";

        private const int PANEL_SIZE = 128;
        private const int SHADOW_SIZE = 192;
        private const int PILL_WIDTH = 128;
        private const int PILL_HEIGHT = 64;
        private const int BADGE_SIZE = 64;
        private const int WHITE_SIZE = 8;

        private const float CARD_RADIUS = 40f;
        private const float BUTTON_RADIUS = 32f;
        private const float BUTTON_LIP = 8f;
        private const float BUTTON_LIP_SHADE = 0.72f;
        private const float BORDER_STROKE = 6f;
        private const float PILL_STROKE = 5f;
        private const float SHADOW_BLUR = 16f;

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Build Placeholder UI Kit", false, 17)]
        public static void BuildKit()
        {
            EnsureFolder(PANELS_DIR);
            EnsureFolder(ICONS_DIR);
            EnsureFolder(THEME_DIR);

            Dictionary<string, Vector4> spriteBorders = new Dictionary<string, Vector4>();
            WritePanels(spriteBorders);
            Dictionary<UIIconType, string> iconPaths = WriteIcons(spriteBorders);

            AssetDatabase.Refresh();
            foreach (KeyValuePair<string, Vector4> entry in spriteBorders)
            {
                ConfigureSprite(entry.Key, entry.Value);
            }

            UIThemeSO theme = LoadOrCreateTheme();
            theme.EditorAssign(
                LoadFont("Fredoka-Regular SDF"),
                LoadFont("Fredoka-SemiBold SDF"),
                LoadFont("Fredoka-Bold SDF"),
                LoadSprite(PanelPath("ui_card")),
                LoadSprite(PanelPath("ui_card_border")),
                LoadSprite(PanelPath("ui_card_shadow")),
                LoadSprite(PanelPath("ui_button")),
                LoadSprite(PanelPath("ui_button_flat")),
                LoadSprite(PanelPath("ui_pill")),
                LoadSprite(PanelPath("ui_pill_border")),
                LoadSprite(PanelPath("ui_badge")),
                LoadSprite(PanelPath("ui_badge_ring")),
                LoadSprite(PanelPath("ui_white")),
                BuildIconEntries(iconPaths));

            EditorUtility.SetDirty(theme);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UIKitBuilder] Placeholder UI kit built: {spriteBorders.Count} sprites, theme at {THEME_PATH}");
        }

        // ========================= PRIVATE METHODS =======================

        private static void WritePanels(Dictionary<string, Vector4> spriteBorders)
        {
            Vector2 panelCenter = new Vector2(PANEL_SIZE * 0.5f, PANEL_SIZE * 0.5f);
            Vector2 panelHalf = new Vector2(PANEL_SIZE * 0.5f - 2f, PANEL_SIZE * 0.5f - 2f);
            Vector2 strokeHalf = panelHalf - new Vector2(BORDER_STROKE, BORDER_STROKE);

            UIKitSdfCanvas card = new UIKitSdfCanvas(PANEL_SIZE, PANEL_SIZE);
            card.Fill(p => Sdf.RoundBox(p, panelCenter, panelHalf, CARD_RADIUS), Color.white);
            Save(PanelPath("ui_card"), card, Uniform(48f), spriteBorders);

            UIKitSdfCanvas cardBorder = new UIKitSdfCanvas(PANEL_SIZE, PANEL_SIZE);
            cardBorder.Fill(p => Sdf.Subtract(
                Sdf.RoundBox(p, panelCenter, panelHalf, CARD_RADIUS),
                Sdf.RoundBox(p, panelCenter, strokeHalf, CARD_RADIUS - BORDER_STROKE)), Color.white);
            Save(PanelPath("ui_card_border"), cardBorder, Uniform(48f), spriteBorders);

            Vector2 shadowCenter = new Vector2(SHADOW_SIZE * 0.5f, SHADOW_SIZE * 0.5f);
            UIKitSdfCanvas cardShadow = new UIKitSdfCanvas(SHADOW_SIZE, SHADOW_SIZE);
            cardShadow.FillSoft(p => Sdf.RoundBox(p, shadowCenter, panelHalf, CARD_RADIUS), Color.white, SHADOW_BLUR);
            Save(PanelPath("ui_card_shadow"), cardShadow, Uniform(72f), spriteBorders);

            Vector2 buttonHalf = new Vector2(panelHalf.x, panelHalf.y - BUTTON_LIP * 0.5f);
            Vector2 lipCenter = panelCenter - new Vector2(0f, BUTTON_LIP * 0.5f);
            Vector2 faceCenter = panelCenter + new Vector2(0f, BUTTON_LIP * 0.5f);
            Color lipColor = new Color(BUTTON_LIP_SHADE, BUTTON_LIP_SHADE, BUTTON_LIP_SHADE, 1f);
            UIKitSdfCanvas button = new UIKitSdfCanvas(PANEL_SIZE, PANEL_SIZE);
            button.Fill(p => Sdf.RoundBox(p, lipCenter, buttonHalf, BUTTON_RADIUS), lipColor);
            button.Fill(p => Sdf.RoundBox(p, faceCenter, buttonHalf, BUTTON_RADIUS), Color.white);
            Save(PanelPath("ui_button"), button, new Vector4(44f, 52f, 44f, 44f), spriteBorders);

            UIKitSdfCanvas buttonFlat = new UIKitSdfCanvas(PANEL_SIZE, PANEL_SIZE);
            buttonFlat.Fill(p => Sdf.RoundBox(p, panelCenter, panelHalf, BUTTON_RADIUS), Color.white);
            Save(PanelPath("ui_button_flat"), buttonFlat, Uniform(44f), spriteBorders);

            Vector2 pillCenter = new Vector2(PILL_WIDTH * 0.5f, PILL_HEIGHT * 0.5f);
            Vector2 pillHalf = new Vector2(PILL_WIDTH * 0.5f - 2f, PILL_HEIGHT * 0.5f - 2f);
            Vector2 pillInnerHalf = pillHalf - new Vector2(PILL_STROKE, PILL_STROKE);
            Vector4 pillBorder = new Vector4(32f, 31f, 32f, 31f);
            UIKitSdfCanvas pill = new UIKitSdfCanvas(PILL_WIDTH, PILL_HEIGHT);
            pill.Fill(p => Sdf.RoundBox(p, pillCenter, pillHalf, pillHalf.y), Color.white);
            Save(PanelPath("ui_pill"), pill, pillBorder, spriteBorders);

            UIKitSdfCanvas pillStroke = new UIKitSdfCanvas(PILL_WIDTH, PILL_HEIGHT);
            pillStroke.Fill(p => Sdf.Subtract(
                Sdf.RoundBox(p, pillCenter, pillHalf, pillHalf.y),
                Sdf.RoundBox(p, pillCenter, pillInnerHalf, pillInnerHalf.y)), Color.white);
            Save(PanelPath("ui_pill_border"), pillStroke, pillBorder, spriteBorders);

            Vector2 badgeCenter = new Vector2(BADGE_SIZE * 0.5f, BADGE_SIZE * 0.5f);
            float badgeRadius = BADGE_SIZE * 0.5f - 2f;
            UIKitSdfCanvas badge = new UIKitSdfCanvas(BADGE_SIZE, BADGE_SIZE);
            badge.Fill(p => Sdf.Circle(p, badgeCenter, badgeRadius), Color.white);
            Save(PanelPath("ui_badge"), badge, Vector4.zero, spriteBorders);

            UIKitSdfCanvas badgeRing = new UIKitSdfCanvas(BADGE_SIZE, BADGE_SIZE);
            badgeRing.Fill(p => Sdf.Ring(p, badgeCenter, badgeRadius - PILL_STROKE * 0.5f, PILL_STROKE), Color.white);
            Save(PanelPath("ui_badge_ring"), badgeRing, Vector4.zero, spriteBorders);

            UIKitSdfCanvas white = new UIKitSdfCanvas(WHITE_SIZE, WHITE_SIZE);
            white.Fill(p => -1f, Color.white);
            Save(PanelPath("ui_white"), white, Uniform(WHITE_SIZE * 0.5f - 1f), spriteBorders);
        }

        private static Dictionary<UIIconType, string> WriteIcons(Dictionary<string, Vector4> spriteBorders)
        {
            Dictionary<UIIconType, string> iconPaths = new Dictionary<UIIconType, string>();
            foreach (UIIconType type in Enum.GetValues(typeof(UIIconType)))
            {
                if (!UIKitIconPainter.CanPaint(type))
                {
                    continue;
                }

                UIIconType captured = type;
                UIKitSdfCanvas canvas = new UIKitSdfCanvas(UIKitIconPainter.ICON_SIZE, UIKitIconPainter.ICON_SIZE);
                canvas.Fill(p => UIKitIconPainter.GlyphDistance(captured, p), Color.white);
                string path = $"{ICONS_DIR}/{ICON_PREFIX}{ToSnakeCase(type.ToString())}.png";
                Save(path, canvas, Vector4.zero, spriteBorders);
                iconPaths[type] = path;
            }

            iconPaths[UIIconType.Star] = $"{LEGACY_ICON_DIR}/icon_star.png";
            iconPaths[UIIconType.StarEmpty] = $"{LEGACY_ICON_DIR}/icon_star_empty.png";
            iconPaths[UIIconType.Hand] = $"{LEGACY_ICON_DIR}/icon_hand.png";
            return iconPaths;
        }

        private static List<UIIconEntry> BuildIconEntries(Dictionary<UIIconType, string> iconPaths)
        {
            List<UIIconEntry> entries = new List<UIIconEntry>();
            foreach (KeyValuePair<UIIconType, string> entry in iconPaths)
            {
                Sprite sprite = LoadSprite(entry.Value);
                if (sprite == null)
                {
                    Debug.LogWarning($"[UIKitBuilder] Missing sprite for {entry.Key} at {entry.Value}");
                    continue;
                }

                entries.Add(new UIIconEntry(entry.Key, sprite));
            }

            return entries;
        }

        private static void Save(string assetPath, UIKitSdfCanvas canvas, Vector4 border, Dictionary<string, Vector4> spriteBorders)
        {
            File.WriteAllBytes(assetPath, canvas.EncodeToPng());
            spriteBorders[assetPath] = border;
        }

        private static void ConfigureSprite(string assetPath, Vector4 border)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[UIKitBuilder] No texture importer for {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePixelsPerUnit = PIXELS_PER_UNIT;
            importer.spriteBorder = border;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }

        private static UIThemeSO LoadOrCreateTheme()
        {
            UIThemeSO theme = AssetDatabase.LoadAssetAtPath<UIThemeSO>(THEME_PATH);
            if (theme != null)
            {
                return theme;
            }

            theme = ScriptableObject.CreateInstance<UIThemeSO>();
            AssetDatabase.CreateAsset(theme, THEME_PATH);
            return theme;
        }

        private static TMP_FontAsset LoadFont(string fontName)
        {
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FONT_DIR}/{fontName}.asset");
        }

        private static Sprite LoadSprite(string assetPath)
        {
            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static string PanelPath(string spriteName)
        {
            return $"{PANELS_DIR}/{spriteName}.png";
        }

        private static Vector4 Uniform(float size)
        {
            return new Vector4(size, size, size, size);
        }

        private static string ToSnakeCase(string value)
        {
            return Regex.Replace(value, "(?<!^)([A-Z])", "_$1").ToLowerInvariant();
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
