using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CarDominoLoop.Editor
{
    public static class UIPrefabFactory
    {
        // =========================== CONSTANTS ===========================

        private const float PRESSED_TINT = 0.85f;
        private const float DISABLED_TINT = 0.7f;
        private const float BUTTON_LABEL_LIFT = 4f;

        // ========================= STATIC METHODS ========================

        public static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            go.layer = LayerMask.NameToLayer("UI");
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform CreateCentered(string name, Transform parent, Vector2 position, Vector2 size)
        {
            Vector2 half = new Vector2(0.5f, 0.5f);
            return CreateRect(name, parent, half, half, half, position, size);
        }

        public static RectTransform CreateStretched(string name, Transform parent)
        {
            RectTransform rect = CreateRect(name, parent, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image AddImage(RectTransform rect, Sprite sprite, Color color, bool raycastTarget = false)
        {
            Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = raycastTarget;
            bool sliced = sprite != null && sprite.border != Vector4.zero;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced && sprite != null;
            if (sliced)
            {
                image.pixelsPerUnitMultiplier = BorderFitMultiplier(sprite, rect.sizeDelta);
            }

            return image;
        }

        public static TextMeshProUGUI AddText(RectTransform rect, string text, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool wrap = false)
        {
            TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.enableWordWrapping = wrap;
            tmp.raycastTarget = false;
            return tmp;
        }

        public static Button AddButton(RectTransform rect, Graphic target)
        {
            Button button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = target;
            ColorBlock colors = button.colors;
            colors.pressedColor = new Color(PRESSED_TINT, PRESSED_TINT, PRESSED_TINT, 1f);
            colors.disabledColor = new Color(DISABLED_TINT, DISABLED_TINT, DISABLED_TINT, 0.6f);
            button.colors = colors;
            rect.gameObject.AddComponent<JFeel.TapEffect>();
            rect.gameObject.AddComponent<UIButtonSound>();
            return button;
        }

        public static Button CreateLabelButton(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color,
            string label, TMP_FontAsset font, float fontSize, Color labelColor, out TextMeshProUGUI labelText)
        {
            RectTransform rect = CreateCentered(name, parent, position, size);
            Image background = AddImage(rect, sprite, color, true);
            Button button = AddButton(rect, background);
            RectTransform labelRect = CreateStretched("Label", rect);
            labelRect.offsetMin = new Vector2(20f, BUTTON_LABEL_LIFT);
            labelRect.offsetMax = new Vector2(-20f, BUTTON_LABEL_LIFT);
            labelText = AddText(labelRect, label, font, fontSize, labelColor);
            return button;
        }

        public static Button CreateIconButton(string name, Transform parent, Vector2 position, float size, Sprite background, Color backgroundColor,
            Sprite icon, Color iconColor, float iconSize, out Image iconImage)
        {
            RectTransform rect = CreateCentered(name, parent, position, new Vector2(size, size));
            Image backgroundImage = AddImage(rect, background, backgroundColor, true);
            Button button = AddButton(rect, backgroundImage);
            RectTransform iconRect = CreateCentered("Icon", rect, new Vector2(0f, BUTTON_LABEL_LIFT), new Vector2(iconSize, iconSize));
            iconImage = AddImage(iconRect, icon, iconColor);
            return button;
        }

        public static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            if (property == null)
            {
                Debug.LogError($"[UIPrefabFactory] {target.GetType().Name} has no field '{fieldName}'.");
                return;
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetReferences(Object target, string fieldName, Object[] values)
        {
            SerializedObject serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(fieldName);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetInt(Object target, string fieldName, int value)
        {
            SerializedObject serialized = new SerializedObject(target);
            serialized.FindProperty(fieldName).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ========================= PRIVATE METHODS =======================

        private static float BorderFitMultiplier(Sprite sprite, Vector2 size)
        {
            Vector4 border = sprite.border;
            float horizontal = border.x + border.z;
            float vertical = border.y + border.w;
            float multiplier = 1f;
            if (size.x > 0f && horizontal > size.x)
            {
                multiplier = Mathf.Max(multiplier, horizontal / size.x);
            }

            if (size.y > 0f && vertical > size.y)
            {
                multiplier = Mathf.Max(multiplier, vertical / size.y);
            }

            return multiplier;
        }
    }
}
