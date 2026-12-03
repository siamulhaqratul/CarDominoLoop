using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class ParkingLotView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float EJECT_TARGET_ALPHA = 0.22f;
        private const float EJECT_TARGET_PULSE = 0.12f;
        private const float EJECT_TARGET_PULSE_SPEED = 7f;

        // ========================= READONLY FIELDS ======================

        private readonly Color _ejectTargetColor = new Color(1f, 0.85f, 0.3f);

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;
        private Transform _root;

        private readonly List<Renderer> _columnHighlights = new List<Renderer>();
        private readonly List<GameObject> _dropBrackets = new List<GameObject>();
        private readonly List<MaterialPropertyBlock> _highlightBlocks = new List<MaterialPropertyBlock>();

        // ========================= PUBLIC METHODS ========================

        public void BuildLot(
            DominoWorldLayout layout,
            int numColumns,
            int numQueueLanes,
            CarColorPaletteSO palette,
            MaterialFactory materials)
        {
            _palette = palette;
            _materials = materials;

            if (_root != null)
            {
                Destroy(_root.gameObject);
            }

            _columnHighlights.Clear();
            _dropBrackets.Clear();
            _highlightBlocks.Clear();

            _root = new GameObject("ParkingLotGeometry").transform;
            _root.SetParent(transform, false);

            Material lotBaseMat = _materials.GetLitMaterial("Lot_Floor", new Color(0.290f, 0.302f, 0.360f), 0.2f);
            Material curbMat = _materials.GetLitMaterial("Track_Curb", new Color(0.969f, 0.906f, 0.859f), 0.35f);
            Material dividerMat = _materials.GetTransparentUnlitMaterial("Lot_Divider", new Color(1f, 1f, 1f, 0.38f));
            Material bayOutlineMat = _materials.GetTransparentUnlitMaterial("Lot_BayOutline", new Color(1f, 1f, 1f, 0.20f));
            Material arrowMat = _materials.GetTransparentUnlitMaterial("Lot_Arrow", new Color(1f, 1f, 1f, 0.45f));

            // Inner asphalt floor seated cleanly inside the rounded track curb
            CreateBox("LotFrame", new Vector3(layout.RoadCenterX, 0.02f, layout.RoadCenterZ),
                new Vector3(layout.LotWidth - 0.04f, 0.04f, layout.LotHeight - 0.04f), curbMat);
            CreateBox("LotFloor", new Vector3(layout.RoadCenterX, 0.05f, layout.RoadCenterZ),
                new Vector3(layout.LotWidth, 0.06f, layout.LotHeight), lotBaseMat);

            for (int i = 0; i < numColumns; i++)
            {
                float colX = layout.LotLeft + layout.ColSpacing * (i + 0.5f);
                float laneLeftX = layout.LotLeft + i * layout.ColSpacing;

                if (i > 0)
                {
                    CreateBox($"ColDivider_{i}", new Vector3(laneLeftX, 0.086f, layout.RoadCenterZ),
                        new Vector3(0.05f, 0.01f, layout.LotHeight - 0.5f), dividerMat);
                }

                // Top and bottom lane entry/exit arrows
                CreateArrowMarker($"TopArrow_{i}", new Vector3(colX, 0.088f, layout.LotTopZ - 0.20f), arrowMat);
                CreateArrowMarker($"BottomArrow_{i}", new Vector3(colX, 0.088f, layout.LotTopZ - layout.LotHeight + 0.20f), arrowMat);

                // Column highlight overlay (for entry flash & 4/5 anticipation glow)
                Material hlMat = new Material(_materials.GetTransparentUnlitMaterial($"LotHighlightBase_{i}", new Color(1f, 1f, 1f, 0f)));
                Renderer hlRend = CreateBox($"ColHighlight_{i}", new Vector3(colX, 0.085f, layout.RoadCenterZ),
                    new Vector3(layout.ColSpacing - 0.12f, 0.01f, layout.LotHeight - 0.22f), hlMat);
                _columnHighlights.Add(hlRend);
                _highlightBlocks.Add(new MaterialPropertyBlock());

                // Five parking bay outlines per column so 5-car lane capacity is clear
                float bayW = layout.CarWidth * 0.92f;
                float bayL = layout.CarLength * 0.88f;
                for (int r = 0; r < 5; r++)
                {
                    float bayZ = layout.ColTopZ - r * layout.RowStep;
                    CreateBracketGroup($"Bay_{i}_{r}", colX, bayZ, bayW, bayL, bayOutlineMat);
                }

                // Brighter top drop-slot corner brackets
                GameObject bracketGroup = CreateBracketGroup($"Brackets_{i}", colX, layout.ColTopZ, layout.CarWidth * 0.88f, layout.CarLength * 0.84f, dividerMat);
                _dropBrackets.Add(bracketGroup);
            }

            // Bottom queue lane dividers
            float totalQWidth = layout.QueueSpacing * numQueueLanes;
            float qStartX = -totalQWidth * 0.5f;
            float queueLength = Mathf.Max(4.2f, Mathf.Max(0, layout.MaxQueueDepth - 1) * layout.QueueRowStep + layout.QueueCarLength * 0.9f);
            float queueMidZ = layout.QueueTopZ + layout.QueueCarLength * 0.45f - queueLength * 0.5f;

            for (int l = 1; l < numQueueLanes; l++)
            {
                float lx = qStartX + l * layout.QueueSpacing;
                CreateBox($"QueueDivider_{l}", new Vector3(lx, 0.02f, queueMidZ),
                    new Vector3(0.05f, 0.01f, queueLength), dividerMat);
            }
        }

        public void UpdateColumnHighlights(IReadOnlyList<SimColumn> columns, float time, bool ejectTargeting)
        {
            for (int i = 0; i < columns.Count && i < _columnHighlights.Count; i++)
            {
                SimColumn col = columns[i];
                _dropBrackets[i].SetActive(!col.HasShutter && col.Cars.Count < 5);

                float alpha = 0f;
                Color glowColor = Color.white;

                if (ejectTargeting && !col.HasShutter && col.Cars.Count > 0)
                {
                    alpha = EJECT_TARGET_ALPHA + EJECT_TARGET_PULSE * Mathf.Sin(time * EJECT_TARGET_PULSE_SPEED);
                    glowColor = _ejectTargetColor;
                }
                else if (col.HighlightAlpha > 0.01f)
                {
                    alpha = col.HighlightAlpha * 0.28f;
                    glowColor = _palette.GetSwatch(col.HighlightColor).TopHighlight;
                }
                else if (!col.HasShutter && col.Cars.Count == 4 && AllMatch(col.Cars))
                {
                    alpha = 0.12f + 0.09f * Mathf.Sin(time * 6f);
                    glowColor = _palette.GetSwatch(col.Cars[0].Color).TopHighlight;
                }

                glowColor.a = alpha;
                MaterialPropertyBlock block = _highlightBlocks[i];
                block.SetColor("_BaseColor", glowColor);
                _columnHighlights[i].SetPropertyBlock(block);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private static bool AllMatch(List<SimParkedCar> cars)
        {
            CarColorType first = cars[0].Color;
            for (int i = 1; i < cars.Count; i++)
            {
                if (cars[i].Color != first)
                {
                    return false;
                }
            }

            return true;
        }

        private GameObject CreateBracketGroup(string name, float cx, float cz, float w, float l, Material mat)
        {
            GameObject group = new GameObject(name);
            group.transform.SetParent(_root, false);
            group.transform.position = new Vector3(cx, 0.088f, cz);

            float hw = w * 0.5f;
            float hl = l * 0.5f;
            float seg = 0.16f;
            float thick = 0.045f;

            CreateLocalBar(group.transform, new Vector3(-hw + seg * 0.5f, 0f, hl), new Vector3(seg, 0.01f, thick), mat);
            CreateLocalBar(group.transform, new Vector3(-hw, 0f, hl - seg * 0.5f), new Vector3(thick, 0.01f, seg), mat);
            CreateLocalBar(group.transform, new Vector3(hw - seg * 0.5f, 0f, hl), new Vector3(seg, 0.01f, thick), mat);
            CreateLocalBar(group.transform, new Vector3(hw, 0f, hl - seg * 0.5f), new Vector3(thick, 0.01f, seg), mat);

            CreateLocalBar(group.transform, new Vector3(-hw + seg * 0.5f, 0f, -hl), new Vector3(seg, 0.01f, thick), mat);
            CreateLocalBar(group.transform, new Vector3(-hw, 0f, -hl + seg * 0.5f), new Vector3(thick, 0.01f, seg), mat);
            CreateLocalBar(group.transform, new Vector3(hw - seg * 0.5f, 0f, -hl), new Vector3(seg, 0.01f, thick), mat);
            CreateLocalBar(group.transform, new Vector3(hw, 0f, -hl + seg * 0.5f), new Vector3(thick, 0.01f, seg), mat);

            return group;
        }

        private static void CreateLocalBar(Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bar.GetComponent<Collider>());
            bar.transform.SetParent(parent, false);
            bar.transform.localPosition = localPos;
            bar.transform.localScale = localScale;
            bar.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private void CreateArrowMarker(string markerName, Vector3 pos, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = markerName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            go.transform.localScale = new Vector3(0.14f, 0.01f, 0.14f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private Renderer CreateBox(string objName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            return rend;
        }
    }
}
