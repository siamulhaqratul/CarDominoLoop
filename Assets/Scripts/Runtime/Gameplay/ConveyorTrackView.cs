using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class ConveyorTrackView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const int DASH_COUNT = 19;
        private const int PILL_CORNER_STEPS = 5;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private RoundedLoopTrack _track;
        private DominoWorldLayout _layout;
        private MaterialFactory _materials;

        private Transform _geometryRoot;
        private readonly List<Transform> _dashes = new List<Transform>();
        private readonly List<Transform> _entryChevrons = new List<Transform>();
        private Transform _badgeRoot;
        private Renderer _badgeFillRenderer;
        private TextMeshPro _badgeText;

        private float _dashOffset;
        private float _badgeBounce;
        private int _lastBadgeCount = -1;
        private int _lastBadgeMax = -1;

        // ========================= PUBLIC METHODS ========================

        public void BuildTrack(RoundedLoopTrack track, DominoWorldLayout layout, MaterialFactory materials, int queueLaneCount)
        {
            _track = track;
            _layout = layout;
            _materials = materials;
            _lastBadgeCount = -1;
            _lastBadgeMax = -1;

            if (_geometryRoot != null)
            {
                Destroy(_geometryRoot.gameObject);
            }

            _dashes.Clear();
            _geometryRoot = new GameObject("TrackGeometry").transform;
            _geometryRoot.SetParent(transform, false);

            Material curbMat = _materials.GetLitMaterial("Track_Curb", new Color(0.969f, 0.906f, 0.859f), 0.35f);
            Material curbShadowMat = _materials.GetLitMaterial("Track_CurbShadow", new Color(0.851f, 0.753f, 0.706f), 0.2f);
            Material asphaltMat = _materials.GetLitMaterial("Track_Asphalt", new Color(0.345f, 0.360f, 0.420f), 0.25f);
            Material dashMat = _materials.GetTransparentUnlitMaterial("Track_Dash", new Color(1f, 1f, 1f, 0.50f));

            List<Vector3> centerPts = _track.SampleCenterlinePoints(14);
            float halfT = _layout.RoadThickness * 0.5f;

            CreateRibbonMesh("CurbShadow", centerPts, halfT + 0.18f, 0.06f, -0.02f, curbShadowMat);
            CreateRibbonMesh("CurbOuter", centerPts, halfT + 0.14f, 0.08f, 0.03f, curbMat);
            CreateRibbonMesh("AsphaltRoad", centerPts, halfT, 0.09f, 0.06f, asphaltMat);

            BuildEntryRoadStubs(queueLaneCount, halfT, curbMat, curbShadowMat, asphaltMat);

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

            BuildCapacityDecal(curbMat, curbShadowMat);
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

            float pulse = 0.88f + 0.14f * Mathf.Sin(Time.time * 4.6f);
            for (int i = 0; i < _entryChevrons.Count; i++)
            {
                _entryChevrons[i].localScale = new Vector3(pulse, 1f, pulse);
            }

            UpdateCapacityBadge(trackCount, maxTrack);
        }

        public void TriggerBadgeBounce(float amount)
        {
            _badgeBounce = Mathf.Max(_badgeBounce, amount);
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildEntryRoadStubs(
            int queueLaneCount,
            float halfT,
            Material curbMat,
            Material curbShadowMat,
            Material asphaltMat)
        {
            _entryChevrons.Clear();

            float trackBottomZ = _layout.RoadCenterZ - _layout.RoadHeight * 0.5f;
            float stubStartZ = _layout.QueueTopZ + _layout.QueueCarLength * 0.24f;
            float stubEndZ = trackBottomZ;
            float stubLen = Mathf.Max(0.4f, stubEndZ - stubStartZ);
            float stubMidZ = (stubStartZ + stubEndZ) * 0.5f;
            float stubWidth = Mathf.Min(_layout.QueueCarWidth * 1.04f, _layout.QueueSpacing * 0.82f);

            float queueWidth = _layout.QueueSpacing * Mathf.Max(1, queueLaneCount);
            float firstLaneX = _layout.RoadCenterX - queueWidth * 0.5f + _layout.QueueSpacing * 0.5f;

            Material chevronMat = _materials.GetUnlitMaterial("Track_Chevron", new Color(1f, 0.878f, 0.361f));
            Mesh chevronMesh = CreateChevronMesh(0.32f, 0.28f, 0.08f);
            float arrowZ = trackBottomZ - halfT - 0.34f;

            for (int lane = 0; lane < queueLaneCount; lane++)
            {
                float laneX = firstLaneX + lane * _layout.QueueSpacing;

                CreateBox($"EntryStubShadow_{lane}", new Vector3(laneX, 0.01f, stubMidZ - 0.04f),
                    new Vector3(stubWidth + 0.26f, 0.06f, stubLen), curbShadowMat);
                CreateBox($"EntryStubCurb_{lane}", new Vector3(laneX, 0.07f, stubMidZ - 0.02f),
                    new Vector3(stubWidth + 0.20f, 0.08f, stubLen), curbMat);
                CreateBox($"EntryStubRoad_{lane}", new Vector3(laneX, 0.105f, stubMidZ),
                    new Vector3(stubWidth, 0.09f, stubLen), asphaltMat);

                GameObject arrowObj = new GameObject($"EntryChevron_{lane}");
                arrowObj.transform.SetParent(_geometryRoot, false);
                arrowObj.transform.position = new Vector3(laneX, 0.152f, arrowZ);
                arrowObj.AddComponent<MeshFilter>().sharedMesh = chevronMesh;
                MeshRenderer arrowRend = arrowObj.AddComponent<MeshRenderer>();
                arrowRend.sharedMaterial = chevronMat;
                arrowRend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                _entryChevrons.Add(arrowObj.transform);
            }
        }

        private void BuildCapacityDecal(Material borderMat, Material shadowMat)
        {
            _badgeRoot = new GameObject("CapacityDecal").transform;
            _badgeRoot.SetParent(_geometryRoot, false);
            _badgeRoot.position = new Vector3(_layout.BadgePosition.x, 0.045f, _layout.BadgePosition.z);

            Mesh shadowMesh = CreateFlatPillMesh(1.30f, 0.78f, 0.34f);
            Mesh borderMesh = CreateFlatPillMesh(1.22f, 0.72f, 0.31f);
            Mesh fillMesh = CreateFlatPillMesh(1.06f, 0.58f, 0.25f);

            CreateFlatMeshPart("DecalShadow", _badgeRoot, new Vector3(0f, 0.005f, -0.03f), shadowMesh, shadowMat);
            CreateFlatMeshPart("DecalBorder", _badgeRoot, new Vector3(0f, 0.012f, 0f), borderMesh, borderMat);
            _badgeFillRenderer = CreateFlatMeshPart("DecalFill", _badgeRoot, new Vector3(0f, 0.018f, 0f), fillMesh,
                _materials.GetUnlitMaterial("Badge_Normal", new Color(0.173f, 0.200f, 0.341f)));

            GameObject txtObj = new GameObject("DecalText");
            txtObj.transform.SetParent(_badgeRoot, false);
            txtObj.transform.localPosition = new Vector3(0f, 0.025f, 0f);
            txtObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            _badgeText = txtObj.AddComponent<TextMeshPro>();
            _badgeText.text = "0/5";
            _badgeText.fontSize = 3.7f;
            _badgeText.fontStyle = FontStyles.Bold;
            _badgeText.alignment = TextAlignmentOptions.Center;
            _badgeText.color = Color.white;
            _badgeText.rectTransform.sizeDelta = new Vector2(1.1f, 0.6f);
        }

        private void UpdateCapacityBadge(int count, int max)
        {
            if (_badgeRoot == null)
            {
                return;
            }

            if (count != _lastBadgeCount || max != _lastBadgeMax)
            {
                if (_lastBadgeCount != -1)
                {
                    TriggerBadgeBounce(0.75f);
                }

                _lastBadgeCount = count;
                _lastBadgeMax = max;
                _badgeText.text = $"{count}/{max}";

                bool isFull = count >= max;
                _badgeFillRenderer.sharedMaterial = isFull
                    ? _materials.GetUnlitMaterial("Badge_Full", new Color(0.910f, 0.231f, 0.231f))
                    : _materials.GetUnlitMaterial("Badge_Normal", new Color(0.173f, 0.200f, 0.341f));
            }

            float bounceScale = 1f + Mathf.Sin(_badgeBounce * Mathf.PI) * 0.16f;
            _badgeRoot.localScale = Vector3.one * bounceScale;
        }

        private void UpdateDashes(float dt, float speedMultiplier)
        {
            float totalLen = _track.TotalLength;
            float clampedDt = Mathf.Min(dt, 0.05f);
            _dashOffset = (_dashOffset + CarDominoSimulation.BASE_TRACK_SPEED * speedMultiplier * clampedDt) % totalLen;
            float spacing = totalLen / DASH_COUNT;

            for (int i = 0; i < _dashes.Count; i++)
            {
                float s = (_dashOffset + i * spacing) % totalLen;
                _track.Sample(s, out Vector3 pos, out Vector3 fwd);
                _dashes[i].position = new Vector3(pos.x, 0.16f, pos.z);
                _dashes[i].rotation = Quaternion.LookRotation(fwd, Vector3.up);
            }
        }

        private void CreateBox(string objName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_geometryRoot, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static Renderer CreateFlatMeshPart(string objName, Transform parent, Vector3 localPos, Mesh mesh, Material mat)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rend;
        }

        private static Mesh CreateChevronMesh(float width, float length, float thickness)
        {
            float hw = width * 0.5f;
            float hl = length * 0.5f;
            Vector3[] verts =
            {
                new Vector3(0f, 0f, hl),
                new Vector3(hw, 0f, -hl + thickness),
                new Vector3(hw - thickness, 0f, -hl),
                new Vector3(0f, 0f, hl - thickness * 1.45f),
                new Vector3(-hw + thickness, 0f, -hl),
                new Vector3(-hw, 0f, -hl + thickness)
            };
            int[] tris =
            {
                0, 1, 3,
                1, 2, 3,
                0, 3, 5,
                3, 4, 5
            };
            Vector3[] norms = new Vector3[verts.Length];
            for (int i = 0; i < norms.Length; i++)
            {
                norms[i] = Vector3.up;
            }

            Mesh mesh = new Mesh
            {
                name = "EntryChevronMesh",
                vertices = verts,
                normals = norms,
                triangles = tris
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        private static Mesh CreateFlatPillMesh(float width, float height, float cornerRadius)
        {
            float hw = width * 0.5f;
            float hh = height * 0.5f;
            float r = Mathf.Min(cornerRadius, hw * 0.9f, hh * 0.9f);
            Vector2[] centers =
            {
                new Vector2(hw - r, hh - r),
                new Vector2(-hw + r, hh - r),
                new Vector2(-hw + r, -hh + r),
                new Vector2(hw - r, -hh + r)
            };

            List<Vector3> verts = new List<Vector3>(1 + (PILL_CORNER_STEPS + 1) * 4);
            verts.Add(Vector3.zero);
            for (int c = 0; c < 4; c++)
            {
                for (int s = 0; s <= PILL_CORNER_STEPS; s++)
                {
                    float angle = (c + s / (float)PILL_CORNER_STEPS) * Mathf.PI * 0.5f;
                    verts.Add(new Vector3(centers[c].x + Mathf.Cos(angle) * r, 0f, centers[c].y + Mathf.Sin(angle) * r));
                }
            }

            int ringCount = verts.Count - 1;
            int[] tris = new int[ringCount * 3];
            for (int i = 0; i < ringCount; i++)
            {
                int next = i + 1 < ringCount ? i + 2 : 1;
                tris[i * 3 + 0] = 0;
                tris[i * 3 + 1] = next;
                tris[i * 3 + 2] = i + 1;
            }

            Vector3[] norms = new Vector3[verts.Count];
            for (int i = 0; i < norms.Length; i++)
            {
                norms[i] = Vector3.up;
            }

            Mesh mesh = new Mesh
            {
                name = "CapacityPillMesh",
                vertices = verts.ToArray(),
                normals = norms,
                triangles = tris
            };
            mesh.RecalculateBounds();
            return mesh;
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
