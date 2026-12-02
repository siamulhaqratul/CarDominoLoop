using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class ShutterLaneView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const int SLAT_COUNT = 10;
        private const float SHUTTER_Y = 0.68f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;
        private DominoWorldLayout _layout;
        private Transform _root;

        private readonly List<ShutterRig> _rigs = new List<ShutterRig>();

        // ========================= PUBLIC METHODS ========================

        public void BuildShutters(
            DominoWorldLayout layout,
            IReadOnlyList<SimColumn> columns,
            CarColorPaletteSO palette,
            MaterialFactory materials)
        {
            _layout = layout;
            _palette = palette;
            _materials = materials;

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
                    Transform slat = CreateBox($"Slat_{s}", panelRoot, Vector3.zero, new Vector3(shWidth - 0.06f, 0.03f, 0.07f), slatMat);
                    slats.Add(slat);
                }

                Transform topHood = CreateBox("TopHood", rigObj.transform, new Vector3(col.X, SHUTTER_Y + 0.07f, topEdgeZ - 0.14f),
                    new Vector3(shWidth + 0.04f, 0.14f, 0.28f), hoodMat);
                Transform lockBar = CreateBox("LockBar", rigObj.transform, Vector3.zero,
                    new Vector3(shWidth + 0.04f, 0.15f, 0.24f), lockBarMat);

                GameObject keyCarObj = new GameObject("DisplayKeyCar");
                keyCarObj.transform.SetParent(rigObj.transform, false);
                CarUnit keyCar = keyCarObj.AddComponent<CarUnit>();
                keyCar.BuildVisuals(_palette, _materials);

                ShutterRig rig = new ShutterRig
                {
                    Root = rigObj,
                    PanelRoot = panelRoot,
                    Rim = rim,
                    MainBody = mainBody,
                    Slats = slats,
                    TopHood = topHood,
                    LockBar = lockBar,
                    KeyCar = keyCar,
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

                rig.PanelRoot.position = new Vector3(rig.ColumnX, SHUTTER_Y, midZ);
                rig.Rim.localScale = new Vector3(rig.Width + 0.05f, 0.10f, curLen);
                rig.MainBody.localScale = new Vector3(rig.Width, 0.12f, curLen);
                rig.LockBar.position = new Vector3(rig.ColumnX, SHUTTER_Y + 0.05f, rig.TopEdgeZ - curLen + 0.10f);

                for (int s = 0; s < rig.Slats.Count; s++)
                {
                    float frac = (s + 0.8f) / (SLAT_COUNT + 0.6f);
                    float localZ = (0.5f - frac) * curLen;
                    bool showSlat = curLen > 0.6f && Mathf.Abs(localZ) < curLen * 0.44f;
                    rig.Slats[s].gameObject.SetActive(showSlat);
                    if (showSlat)
                    {
                        rig.Slats[s].localPosition = new Vector3(0f, 0.075f, localZ);
                    }
                }

                bool showKeyCar = col.HasShutter && p > 0.55f;
                rig.KeyCar.gameObject.SetActive(showKeyCar);
                if (showKeyCar)
                {
                    float bob = Mathf.Sin(time * 3.4f + rig.ColumnX * 1.1f) * 0.06f;
                    float scaleFactor = Mathf.Min(1f, (p - 0.5f) * 2f) * 0.94f;
                    rig.KeyCar.transform.position = new Vector3(rig.ColumnX, SHUTTER_Y + 0.14f + bob, midZ);
                    rig.KeyCar.transform.rotation = Quaternion.Euler(0f, 122f, 0f);
                    rig.KeyCar.ConfigureState(
                        1000 + i,
                        col.ShutterColor.Value,
                        false,
                        false,
                        false,
                        _layout.CarWidth * scaleFactor,
                        _layout.CarLength * scaleFactor,
                        0f,
                        time);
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

        private class ShutterRig
        {
            public GameObject Root;
            public Transform PanelRoot;
            public Transform Rim;
            public Transform MainBody;
            public List<Transform> Slats;
            public Transform TopHood;
            public Transform LockBar;
            public CarUnit KeyCar;
            public float FullLength;
            public float Width;
            public float TopEdgeZ;
            public float ColumnX;
        }
    }
}
