using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class ShutterLaneView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const int SLAT_COUNT = 10;
        private const float SHUTTER_Y = 0.98f;
        private const string LOCK_ICON_PATH = "Icons/icon_lock";

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;
        private DominoWorldLayout _layout;
        private Transform _root;
        private Sprite _lockSprite;

        private readonly List<ShutterRig> _rigs = new List<ShutterRig>();

        // ========================= PUBLIC METHODS ========================

        public void BuildShutters(
            DominoWorldLayout layout,
            IReadOnlyList<SimColumn> columns,
            CarColorPaletteSO palette,
            MaterialFactory materials,
            CarVisualConfigSO carConfig)
        {
            _layout = layout;
            _palette = palette;
            _materials = materials;
            if (_lockSprite == null)
            {
                _lockSprite = Resources.Load<Sprite>(LOCK_ICON_PATH);
            }

            if (_root != null)
            {
                Destroy(_root.gameObject);
            }

            _rigs.Clear();
            _root = new GameObject("ShutterLanesRoot").transform;
            _root.SetParent(transform, false);

            Material bodyMat = _materials.GetLitMaterial("Shutter_Body", new Color(0.471f, 0.580f, 0.941f), 0.45f);
            Material slatMat = _materials.GetLitMaterial("Shutter_Slat", new Color(0.320f, 0.420f, 0.780f), 0.35f);
            Material hoodMat = _materials.GetLitMaterial("Shutter_Hood", new Color(0.294f, 0.400f, 0.761f), 0.35f);
            Material lockBarMat = _materials.GetLitMaterial("Shutter_LockBar", new Color(0.220f, 0.310f, 0.659f), 0.4f);
            Material rimMat = _materials.GetLitMaterial("Shutter_Rim", new Color(0.722f, 0.788f, 1.0f), 0.5f);
            Material chipFrameMat = _materials.GetLitMaterial("Shutter_ChipFrame", new Color(0.969f, 0.906f, 0.859f), 0.35f);
            Material lockBackMat = _materials.GetLitMaterial("Shutter_LockBack", new Color(0.15f, 0.18f, 0.35f), 0.3f);

            float fullLen = _layout.LotHeight - 0.16f;
            float shWidth = _layout.ColSpacing - 0.12f;
            float topEdgeZ = _layout.LotTopZ - 0.08f;

            for (int i = 0; i < columns.Count; i++)
            {
                SimColumn col = columns[i];
                GameObject rigObj = new GameObject($"Shutter_{i}");
                rigObj.transform.SetParent(_root, false);

                Transform panelRoot = new GameObject("Panel").transform;
                panelRoot.SetParent(rigObj.transform, false);

                Transform rim = CreateBox("Rim", panelRoot, Vector3.zero, new Vector3(shWidth + 0.05f, 0.10f, fullLen), rimMat);
                Transform mainBody = CreateBox("Body", panelRoot, new Vector3(0f, 0.02f, 0f), new Vector3(shWidth, 0.12f, fullLen), bodyMat);

                List<Transform> slats = new List<Transform>(SLAT_COUNT);
                for (int s = 0; s < SLAT_COUNT; s++)
                {
                    Transform slat = CreateBox($"Slat_{s}", rigObj.transform, Vector3.zero, new Vector3(shWidth - 0.06f, 0.03f, 0.075f), slatMat);
                    slats.Add(slat);
                }

                Transform topHood = CreateBox("TopHood", rigObj.transform, new Vector3(col.X, SHUTTER_Y + 0.07f, topEdgeZ - 0.14f),
                    new Vector3(shWidth + 0.04f, 0.14f, 0.28f), hoodMat);
                Transform lockBar = CreateBox("LockBar", rigObj.transform, Vector3.zero,
                    new Vector3(shWidth + 0.04f, 0.15f, 0.24f), lockBarMat);

                Transform badgeRoot = new GameObject("UnlockBadge").transform;
                badgeRoot.SetParent(rigObj.transform, false);

                Transform lockBack = CreateCylinder("LockBack", badgeRoot, new Vector3(0f, 0f, 0.34f), new Vector3(0.62f, 0.05f, 0.62f), lockBackMat);
                GameObject lockIconObj = new GameObject("LockIcon");
                lockIconObj.transform.SetParent(badgeRoot, false);
                lockIconObj.transform.localPosition = new Vector3(0f, 0.065f, 0.34f);
                lockIconObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                lockIconObj.transform.localScale = Vector3.one * 0.36f;
                SpriteRenderer lockRenderer = lockIconObj.AddComponent<SpriteRenderer>();
                lockRenderer.sprite = _lockSprite;
                lockRenderer.sortingOrder = 10;
                lockRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lockRenderer.receiveShadows = false;

                CreateCylinder("ColorChipFrame", badgeRoot, new Vector3(0f, 0f, -0.32f), new Vector3(0.76f, 0.045f, 0.76f), chipFrameMat);
                Transform chipInner = CreateCylinder("ColorChipFill", badgeRoot, new Vector3(0f, 0.015f, -0.32f), new Vector3(0.60f, 0.055f, 0.60f), bodyMat);
                Transform chipHighlight = CreateCylinder("ColorChipTop", badgeRoot, new Vector3(0f, 0.025f, -0.26f), new Vector3(0.38f, 0.05f, 0.28f), bodyMat);

                ShutterRig rig = new ShutterRig
                {
                    Root = rigObj,
                    PanelRoot = panelRoot,
                    Rim = rim,
                    MainBody = mainBody,
                    Slats = slats,
                    TopHood = topHood,
                    LockBar = lockBar,
                    BadgeRoot = badgeRoot,
                    LockBack = lockBack,
                    ChipFillRenderer = chipInner.GetComponent<Renderer>(),
                    ChipHighlightRenderer = chipHighlight.GetComponent<Renderer>(),
                    FullLength = fullLen,
                    Width = shWidth,
                    TopEdgeZ = topEdgeZ,
                    ColumnX = col.X
                };

                _rigs.Add(rig);
            }

            SyncShutters(columns, 0f);
        }

        public void SyncShutters(IReadOnlyList<SimColumn> columns, float time)
        {
            for (int i = 0; i < columns.Count && i < _rigs.Count; i++)
            {
                SimColumn col = columns[i];
                ShutterRig rig = _rigs[i];
                float p = col.ShutterProgress;

                if (p <= 0.01f)
                {
                    rig.Root.SetActive(false);
                    continue;
                }

                rig.Root.SetActive(true);
                float curLen = rig.FullLength * p;
                float midZ = rig.TopEdgeZ - curLen * 0.5f;
                float bottomZ = rig.TopEdgeZ - curLen;

                rig.PanelRoot.position = new Vector3(rig.ColumnX, SHUTTER_Y, midZ);
                rig.Rim.localScale = new Vector3(rig.Width + 0.05f, 0.10f, curLen);
                rig.MainBody.localScale = new Vector3(rig.Width, 0.12f, curLen);
                rig.LockBar.position = new Vector3(rig.ColumnX, SHUTTER_Y + 0.05f, bottomZ + 0.10f);

                // Evenly spaced slats roll upward into TopHood as bottomZ rises
                float usableSpan = Mathf.Max(0.5f, rig.FullLength - 0.52f);
                float slatSpacing = usableSpan / SLAT_COUNT;
                float rollClipZ = rig.TopEdgeZ - 0.28f;
                for (int s = 0; s < rig.Slats.Count; s++)
                {
                    float slatZ = bottomZ + 0.26f + s * slatSpacing;
                    bool showSlat = slatZ < rollClipZ && slatZ > bottomZ + 0.18f;
                    rig.Slats[s].gameObject.SetActive(showSlat);
                    if (showSlat)
                    {
                        rig.Slats[s].position = new Vector3(rig.ColumnX, SHUTTER_Y + 0.085f, slatZ);
                    }
                }

                bool showBadge = col.HasShutter && p > 0.52f;
                rig.BadgeRoot.gameObject.SetActive(showBadge);
                if (showBadge)
                {
                    float bob = Mathf.Sin(time * 3.2f + rig.ColumnX * 1.1f) * 0.03f;
                    float scaleFactor = Mathf.Clamp01((p - 0.52f) / 0.35f);
                    rig.BadgeRoot.position = new Vector3(rig.ColumnX, SHUTTER_Y + 0.11f + bob, midZ);
                    rig.BadgeRoot.localScale = Vector3.one * scaleFactor;

                    CarColorSwatch swatch = _palette.GetSwatch(col.ShutterColor.Value);
                    rig.ChipFillRenderer.sharedMaterial = _materials.GetLitMaterial($"Shutter_Chip_{col.ShutterColor.Value}", swatch.MainBody, 0.55f);
                    rig.ChipHighlightRenderer.sharedMaterial = _materials.GetLitMaterial($"Shutter_ChipHi_{col.ShutterColor.Value}", swatch.TopHighlight, 0.65f);
                }
            }
        }

        // ========================= PRIVATE METHODS =======================

        private static Transform CreateBox(string boxName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = boxName;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static Transform CreateCylinder(string cylName, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = cylName;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private class ShutterRig
        {
            public GameObject Root;
            public Transform PanelRoot;
            public Transform Rim;
            public Transform MainBody;
            public List<Transform> Slats;
            public Transform TopHood;
            public Transform LockBar;
            public Transform BadgeRoot;
            public Transform LockBack;
            public Renderer ChipFillRenderer;
            public Renderer ChipHighlightRenderer;
            public float FullLength;
            public float Width;
            public float TopEdgeZ;
            public float ColumnX;
        }
    }
}
