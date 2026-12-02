using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class ConveyorTrackView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const int DASH_COUNT = 38;
        private const float DASH_SCROLL_SPEED = 2.2f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private RoundedLoopTrack _track;
        private DominoWorldLayout _layout;
        private MaterialFactory _materials;

        private Transform _geometryRoot;
        private readonly List<Transform> _dashes = new List<Transform>();
        private Transform _entryChevron;
        private Renderer _entryChevronRenderer;
        private Transform _badgeRoot;
        private Renderer _badgeFillRenderer;
        private TextMeshPro _badgeText;

        private float _dashOffset;
        private float _badgeBounce;

        // ========================= PUBLIC METHODS ========================

        public void BuildTrack(RoundedLoopTrack track, DominoWorldLayout layout, MaterialFactory materials)
        {
            _track = track;
            _layout = layout;
            _materials = materials;

            if (_geometryRoot != null)
            {
                Destroy(_geometryRoot.gameObject);
            }

            _dashes.Clear();
            _geometryRoot = new GameObject("TrackGeometry").transform;
            _geometryRoot.SetParent(transform, false);

            Material curbMat = _materials.GetLitMaterial("Track_Curb", new Color(0.969f, 0.906f, 0.859f), 0.35f);
            Material curbShadowMat = _materials.GetLitMaterial("Track_CurbShadow", new Color(0.851f, 0.753f, 0.706f), 0.2f);
            Material asphaltMat = _materials.GetLitMaterial("Track_Asphalt", new Color(0.365f, 0.396f, 0.525f), 0.25f);
            Material dashMat = _materials.GetUnlitMaterial("Track_Dash", new Color(1f, 1f, 1f, 0.42f));
            Material plazaMat = _materials.GetLitMaterial("Plaza_Floor", new Color(0.588f, 0.557f, 0.769f), 0.15f);

            List<Vector3> centerPts = _track.SampleCenterlinePoints(14);
            float halfT = _layout.RoadThickness * 0.5f;

            CreateRibbonMesh("CurbShadow", centerPts, halfT + 0.18f, 0.06f, -0.02f, curbShadowMat);
            CreateRibbonMesh("CurbOuter", centerPts, halfT + 0.14f, 0.08f, 0.03f, curbMat);
            CreateRibbonMesh("AsphaltRoad", centerPts, halfT, 0.09f, 0.06f, asphaltMat);

            // Entry gate cutout bridge
            GameObject gateBridge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            gateBridge.name = "EntryGateBridge";
            Destroy(gateBridge.GetComponent<Collider>());
            gateBridge.transform.SetParent(_geometryRoot, false);
            gateBridge.transform.position = new Vector3(_layout.RoadCenterX, 0.08f, _layout.RoadCenterZ - _layout.RoadHeight * 0.5f - halfT - 0.10f);
            gateBridge.transform.localScale = new Vector3(Mathf.Max(1.25f, _layout.CarWidth * 1.3f), 0.14f, 0.42f);
            gateBridge.GetComponent<Renderer>().sharedMaterial = plazaMat;

            // Entry pulsing chevron
            GameObject chevronObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chevronObj.name = "EntryChevron";
            Destroy(chevronObj.GetComponent<Collider>());
            chevronObj.transform.SetParent(_geometryRoot, false);
            chevronObj.transform.position = new Vector3(_layout.RoadCenterX, 0.165f, _layout.RoadCenterZ - _layout.RoadHeight * 0.5f - halfT - 0.18f);
            chevronObj.transform.rotation = Quaternion.Euler(0f, 45f, 0f);
            chevronObj.transform.localScale = new Vector3(0.28f, 0.05f, 0.28f);
            _entryChevron = chevronObj.transform;
            _entryChevronRenderer = chevronObj.GetComponent<Renderer>();
            _entryChevronRenderer.sharedMaterial = _materials.GetUnlitMaterial("Track_Chevron", new Color(1f, 0.878f, 0.361f));

            // Animated counter-clockwise dashes
            for (int i = 0; i < DASH_COUNT; i++)
            {
                GameObject dash = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dash.name = $"Dash_{i}";
                Destroy(dash.GetComponent<Collider>());
                dash.transform.SetParent(_geometryRoot, false);
                dash.transform.localScale = new Vector3(0.11f, 0.02f, 0.36f);
                dash.GetComponent<Renderer>().sharedMaterial = dashMat;
                _dashes.Add(dash.transform);
            }

            BuildCapacityBadge(curbMat);
            UpdateDashes(0f, 1f);
        }

        public void UpdateVisuals(float dt, float speedMultiplier, int trackCount, int maxTrack)
        {
            if (_track == null)
            {
                return;
            }

            if (_badgeBounce > 0f)
            {
                _badgeBounce = Mathf.Max(0f, _badgeBounce - dt * 4.5f);
            }

            UpdateDashes(dt, speedMultiplier);

            if (_entryChevron != null)
            {
                float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 5f);
                _entryChevron.localScale = new Vector3(0.28f * pulse, 0.05f, 0.28f * pulse);
            }

            UpdateCapacityBadge(trackCount, maxTrack);
        }

        public void TriggerBadgeBounce(float amount)
        {
            _badgeBounce = Mathf.Max(_badgeBounce, amount);
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildCapacityBadge(Material borderMat)
        {
            _badgeRoot = new GameObject("CapacityBadge").transform;
            _badgeRoot.SetParent(_geometryRoot, false);
            _badgeRoot.position = _layout.BadgePosition;
            _badgeRoot.rotation = Quaternion.Euler(65f, 0f, -8f);

            GameObject border = GameObject.CreatePrimitive(PrimitiveType.Cube);
            border.name = "BadgeBorder";
            Destroy(border.GetComponent<Collider>());
            border.transform.SetParent(_badgeRoot, false);
            border.transform.localPosition = new Vector3(0f, 0f, 0.04f);
            border.transform.localScale = new Vector3(1.42f, 0.86f, 0.12f);
            border.GetComponent<Renderer>().sharedMaterial = borderMat;

            GameObject fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fill.name = "BadgeFill";
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_badgeRoot, false);
            fill.transform.localPosition = Vector3.zero;
            fill.transform.localScale = new Vector3(1.26f, 0.72f, 0.14f);
            _badgeFillRenderer = fill.GetComponent<Renderer>();
            _badgeFillRenderer.sharedMaterial = _materials.GetUnlitMaterial("Badge_Normal", new Color(0.173f, 0.200f, 0.341f));

            GameObject txtObj = new GameObject("BadgeText");
            txtObj.transform.SetParent(_badgeRoot, false);
            txtObj.transform.localPosition = new Vector3(0f, 0f, -0.09f);
            _badgeText = txtObj.AddComponent<TextMeshPro>();
            _badgeText.text = "0/5";
            _badgeText.fontSize = 4.2f;
            _badgeText.fontStyle = FontStyles.Bold;
            _badgeText.alignment = TextAlignmentOptions.Center;
            _badgeText.color = Color.white;
            _badgeText.rectTransform.sizeDelta = new Vector2(1.4f, 0.8f);
        }

        private void UpdateCapacityBadge(int count, int max)
        {
            if (_badgeRoot == null)
            {
                return;
            }

            float bounceScale = 1f + Mathf.Sin(_badgeBounce * Mathf.PI) * 0.18f;
            _badgeRoot.localScale = Vector3.one * bounceScale;
            _badgeText.text = $"{count}/{max}";

            bool isFull = count >= max;
            _badgeFillRenderer.sharedMaterial = isFull
                ? _materials.GetUnlitMaterial("Badge_Full", new Color(0.910f, 0.231f, 0.231f))
                : _materials.GetUnlitMaterial("Badge_Normal", new Color(0.173f, 0.200f, 0.341f));
        }

        private void UpdateDashes(float dt, float speedMultiplier)
        {
            float totalLen = _track.TotalLength;
            _dashOffset = (_dashOffset + DASH_SCROLL_SPEED * speedMultiplier * dt) % totalLen;
            float spacing = totalLen / DASH_COUNT;

            for (int i = 0; i < _dashes.Count; i++)
            {
                float s = (_dashOffset + i * spacing) % totalLen;
                _track.Sample(s, out Vector3 pos, out Vector3 fwd);
                _dashes[i].position = new Vector3(pos.x, 0.16f, pos.z);
                _dashes[i].rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }
        }

        private void CreateRibbonMesh(
            string objName,
            List<Vector3> centerline,
            float halfWidth,
            float thickness,
            float baseY,
            Material mat)
        {
            int count = centerline.Count;
            if (count < 3)
            {
                return;
            }

            Vector3[] vertices = new Vector3[count * 4];
            int[] triangles = new int[count * 12];

            for (int i = 0; i < count; i++)
            {
                Vector3 prev = centerline[(i - 1 + count) % count];
                Vector3 curr = centerline[i];
                Vector3 next = centerline[(i + 1) % count];

                Vector3 t1 = (curr - prev).normalized;
                Vector3 t2 = (next - curr).normalized;
                Vector3 n1 = new Vector3(-t1.z, 0f, t1.x);
                Vector3 n2 = new Vector3(-t2.z, 0f, t2.x);
                Vector3 avgN = (n1 + n2).normalized;
                float miter = Mathf.Clamp(1f / Mathf.Max(0.4f, Vector3.Dot(avgN, n1)), 1f, 1.6f);

                Vector3 inner = curr + avgN * (halfWidth * miter);
                Vector3 outer = curr - avgN * (halfWidth * miter);

                int vBase = i * 4;
                vertices[vBase + 0] = new Vector3(inner.x, baseY + thickness, inner.z);
                vertices[vBase + 1] = new Vector3(outer.x, baseY + thickness, outer.z);
                vertices[vBase + 2] = new Vector3(outer.x, baseY, outer.z);
                vertices[vBase + 3] = new Vector3(inner.x, baseY, inner.z);
            }

            int triIdx = 0;
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int a = i * 4;
                int b = next * 4;

                // Top face
                triangles[triIdx++] = a + 0; triangles[triIdx++] = b + 0; triangles[triIdx++] = b + 1;
                triangles[triIdx++] = a + 0; triangles[triIdx++] = b + 1; triangles[triIdx++] = a + 1;

                // Outer side
                triangles[triIdx++] = a + 1; triangles[triIdx++] = b + 1; triangles[triIdx++] = b + 2;
                triangles[triIdx++] = a + 1; triangles[triIdx++] = b + 2; triangles[triIdx++] = a + 2;
            }

            Mesh mesh = new Mesh
            {
                name = $"{objName}_Mesh",
                vertices = vertices,
                triangles = triangles
            };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GameObject go = new GameObject(objName);
            go.transform.SetParent(_geometryRoot, false);
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }
    }
}
