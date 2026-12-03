using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class LinkRodView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float DEFAULT_ROOF_PIN_Y = 0.395f;
        private const float LAUNCH_FADE_START_T = 0.55f;
        private const float LAUNCH_FADE_END_T = 0.84f;
        private const float MIN_VISIBLE_WIDTH = 0.04f;

        private const float ARCH_BASE_HEIGHT = 0.19f;
        private const float ARCH_HEIGHT_PER_UNIT = 0.065f;
        private const float CONFLICT_HEIGHT_STEP = 0.15f;
        private const float CONFLICT_BOW_OFFSET = 0.23f;
        private const float CONFLICT_Z_TOLERANCE = 0.65f;
        private const float CONFLICT_X_MARGIN = 0.15f;

        private const int CURVE_HALF_SEGMENTS = 6;
        private const int CURVE_TOTAL_SEGMENTS = CURVE_HALF_SEGMENTS * 2;
        private const int PROFILE_SIDES = 8;

        private const float OUTER_HALF_WIDTH = 0.115f;
        private const float OUTER_HALF_HEIGHT = 0.044f;
        private const float INNER_HALF_WIDTH = 0.068f;
        private const float INNER_HALF_HEIGHT = 0.040f;
        private const float INNER_UP_OFFSET = 0.022f;

        private const float PIN_SHADOW_SIZE = 0.37f;
        private const float PIN_COLLAR_SIZE = 0.31f;
        private const float PIN_GROUP_SIZE = 0.23f;
        private const float PIN_CORE_SIZE = 0.13f;

        // ========================= READONLY FIELDS ======================

        private static readonly Color NeutralCreamColor = new Color(0.969f, 0.906f, 0.859f);
        private static readonly Color PinCoreColor = new Color(0.15f, 0.18f, 0.35f);
        private static readonly Color PinShadowColor = new Color(0.08f, 0.10f, 0.22f, 0.26f);

        private readonly Color[] _groupColors =
        {
            new Color(1f, 0.78f, 0.22f),
            new Color(0.28f, 0.80f, 1f),
            new Color(1f, 0.45f, 0.78f),
            new Color(0.45f, 0.90f, 0.35f),
            new Color(1f, 0.56f, 0.26f)
        };

        private readonly Dictionary<int, List<EndpointInfo>> _groupsBuffer = new Dictionary<int, List<EndpointInfo>>();
        private readonly Stack<List<EndpointInfo>> _endpointListPool = new Stack<List<EndpointInfo>>();
        private readonly List<PendingRod> _pendingRods = new List<PendingRod>();
        private readonly List<RodInstance> _pool = new List<RodInstance>();
        private readonly System.Comparison<EndpointInfo> _endpointOrder = CompareEndpoints;

        private readonly List<Vector3> _vertBuffer = new List<Vector3>((CURVE_TOTAL_SEGMENTS + 1) * PROFILE_SIDES);
        private readonly List<Vector3> _normBuffer = new List<Vector3>((CURVE_TOTAL_SEGMENTS + 1) * PROFILE_SIDES);
        private readonly List<int> _triBuffer = new List<int>(CURVE_TOTAL_SEGMENTS * PROFILE_SIDES * 6);

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private float _roofPinY = DEFAULT_ROOF_PIN_Y;
        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;

        // ========================= PUBLIC METHODS ========================

        public void SetRoofPinHeight(float roofPinY)
        {
            _roofPinY = roofPinY;
        }

        public void Initialize(CarColorPaletteSO palette, MaterialFactory materials)
        {
            _palette = palette;
            _materials = materials;
        }

        public void SyncLinks(
            IReadOnlyList<SimQueueLane> queueLanes,
            IReadOnlyList<SimTrackCar> trackCars = null,
            float queueCarLength = 1.37f)
        {
            CollectEndpoints(queueLanes, trackCars);
            BuildPendingRods();
            ResolveCrossingOffsets();

            for (int i = 0; i < _pendingRods.Count; i++)
            {
                RodInstance rod = GetOrCreateRod(i);
                rod.Root.SetActive(true);
                DrawRod(rod, _pendingRods[i]);
            }

            for (int i = _pendingRods.Count; i < _pool.Count; i++)
            {
                _pool[i].Root.SetActive(false);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void CollectEndpoints(IReadOnlyList<SimQueueLane> queueLanes, IReadOnlyList<SimTrackCar> trackCars)
        {
            foreach (List<EndpointInfo> used in _groupsBuffer.Values)
            {
                used.Clear();
                _endpointListPool.Push(used);
            }

            _groupsBuffer.Clear();

            for (int l = 0; l < queueLanes.Count; l++)
            {
                SimQueueLane lane = queueLanes[l];
                for (int r = 0; r < lane.Cars.Count; r++)
                {
                    SimQueueCar car = lane.Cars[r];
                    if (car.LinkGroupId == -1)
                    {
                        continue;
                    }

                    float shakeX = car.ShakeTimer > 0f ? Mathf.Sin(car.ShakeTimer * 55f) * 0.12f : 0f;
                    GetGroupList(car.LinkGroupId).Add(new EndpointInfo
                    {
                        BasePos = new Vector3(lane.X + shakeX, 0f, car.Z),
                        Color = car.Color,
                        IsMystery = car.IsMystery,
                        IsLaunching = false,
                        LaunchT = 0f
                    });
                }
            }

            if (trackCars == null)
            {
                return;
            }

            for (int i = 0; i < trackCars.Count; i++)
            {
                SimTrackCar tc = trackCars[i];
                if (tc.Phase != CarTransitPhase.Launching || tc.LaunchLinkGroupId == -1 || tc.T >= LAUNCH_FADE_END_T)
                {
                    continue;
                }

                GetGroupList(-tc.LaunchLinkGroupId).Add(new EndpointInfo
                {
                    BasePos = tc.Position,
                    Color = tc.Color,
                    IsMystery = tc.IsMystery,
                    IsLaunching = true,
                    LaunchT = tc.T
                });
            }
        }

        private void BuildPendingRods()
        {
            _pendingRods.Clear();

            foreach (KeyValuePair<int, List<EndpointInfo>> group in _groupsBuffer)
            {
                List<EndpointInfo> endpoints = group.Value;
                if (endpoints.Count < 2)
                {
                    continue;
                }

                endpoints.Sort(_endpointOrder);
                int groupKey = Mathf.Abs(group.Key);
                Color groupColor = _groupColors[groupKey % _groupColors.Length];

                for (int k = 0; k < endpoints.Count - 1; k++)
                {
                    EndpointInfo a = endpoints[k];
                    EndpointInfo b = endpoints[k + 1];
                    float maxLaunchT = Mathf.Max(a.IsLaunching ? a.LaunchT : 0f, b.IsLaunching ? b.LaunchT : 0f);
                    float widthScale = (a.IsLaunching || b.IsLaunching)
                        ? Mathf.Clamp01(1f - Mathf.InverseLerp(LAUNCH_FADE_START_T, LAUNCH_FADE_END_T, maxLaunchT))
                        : 1f;
                    if (widthScale <= MIN_VISIBLE_WIDTH)
                    {
                        continue;
                    }

                    _pendingRods.Add(new PendingRod
                    {
                        A = a,
                        B = b,
                        GroupKey = groupKey,
                        GroupColor = groupColor,
                        WidthScale = widthScale,
                        LateralBow = 0f,
                        HeightTier = 0
                    });
                }
            }

            _pendingRods.Sort((lhs, rhs) =>
            {
                float minLz = Mathf.Min(lhs.A.BasePos.z, lhs.B.BasePos.z);
                float minRz = Mathf.Min(rhs.A.BasePos.z, rhs.B.BasePos.z);
                int zCmp = minRz.CompareTo(minLz);
                if (Mathf.Abs(minRz - minLz) > 0.25f)
                {
                    return zCmp;
                }

                float minLx = Mathf.Min(lhs.A.BasePos.x, lhs.B.BasePos.x);
                float minRx = Mathf.Min(rhs.A.BasePos.x, rhs.B.BasePos.x);
                int xCmp = minLx.CompareTo(minRx);
                return Mathf.Abs(minLx - minRx) > 0.1f ? xCmp : lhs.GroupKey.CompareTo(rhs.GroupKey);
            });
        }

        private void ResolveCrossingOffsets()
        {
            int count = _pendingRods.Count;
            for (int i = 0; i < count; i++)
            {
                PendingRod cur = _pendingRods[i];
                int conflictIndex = 0;

                for (int j = 0; j < count; j++)
                {
                    if (i == j)
                    {
                        continue;
                    }

                    if (RodsOverlapInPlan(cur, _pendingRods[j]) && j < i)
                    {
                        conflictIndex++;
                    }
                }

                bool hasConflict = conflictIndex > 0;
                if (!hasConflict)
                {
                    for (int j = i + 1; j < count; j++)
                    {
                        if (RodsOverlapInPlan(cur, _pendingRods[j]))
                        {
                            hasConflict = true;
                            break;
                        }
                    }
                }

                if (!hasConflict)
                {
                    continue;
                }

                switch (conflictIndex % 3)
                {
                    case 0:
                        cur.LateralBow = CONFLICT_BOW_OFFSET;
                        cur.HeightTier = 0;
                        break;
                    case 1:
                        cur.LateralBow = -CONFLICT_BOW_OFFSET;
                        cur.HeightTier = 1;
                        break;
                    default:
                        cur.LateralBow = 0f;
                        cur.HeightTier = 2;
                        break;
                }

                _pendingRods[i] = cur;
            }
        }

        private static bool RodsOverlapInPlan(PendingRod lhs, PendingRod rhs)
        {
            float lMinX = Mathf.Min(lhs.A.BasePos.x, lhs.B.BasePos.x);
            float lMaxX = Mathf.Max(lhs.A.BasePos.x, lhs.B.BasePos.x);
            float rMinX = Mathf.Min(rhs.A.BasePos.x, rhs.B.BasePos.x);
            float rMaxX = Mathf.Max(rhs.A.BasePos.x, rhs.B.BasePos.x);
            if (lMaxX < rMinX + CONFLICT_X_MARGIN || rMaxX < lMinX + CONFLICT_X_MARGIN)
            {
                return false;
            }

            float lMinZ = Mathf.Min(lhs.A.BasePos.z, lhs.B.BasePos.z);
            float lMaxZ = Mathf.Max(lhs.A.BasePos.z, lhs.B.BasePos.z);
            float rMinZ = Mathf.Min(rhs.A.BasePos.z, rhs.B.BasePos.z);
            float rMaxZ = Mathf.Max(rhs.A.BasePos.z, rhs.B.BasePos.z);
            return lMaxZ + CONFLICT_Z_TOLERANCE >= rMinZ && rMaxZ + CONFLICT_Z_TOLERANCE >= lMinZ;
        }

        private List<EndpointInfo> GetGroupList(int key)
        {
            if (!_groupsBuffer.TryGetValue(key, out List<EndpointInfo> list))
            {
                list = _endpointListPool.Count > 0 ? _endpointListPool.Pop() : new List<EndpointInfo>(2);
                _groupsBuffer[key] = list;
            }

            return list;
        }

        private void DrawRod(RodInstance rod, PendingRod info)
        {
            EndpointInfo a = info.A;
            EndpointInfo b = info.B;
            float widthScale = info.WidthScale;

            CarColorType colorA = a.IsMystery ? CarColorType.Mystery : a.Color;
            CarColorType colorB = b.IsMystery ? CarColorType.Mystery : b.Color;

            Material creamMat = _materials.GetLitMaterial("Link_OuterCream", NeutralCreamColor, 0.35f);
            Material mainMatA = _materials.GetLitMaterial($"Link_Main_{colorA}", _palette.GetSwatch(colorA).MainBody, 0.55f);
            Material mainMatB = _materials.GetLitMaterial($"Link_Main_{colorB}", _palette.GetSwatch(colorB).MainBody, 0.55f);
            Material groupMat = _materials.GetLitMaterial($"Link_Group_{info.GroupKey % _groupColors.Length}", info.GroupColor, 0.45f);
            Material darkMat = _materials.GetLitMaterial("Link_PinCore", PinCoreColor, 0.4f);
            Material shadowMat = _materials.GetTransparentUnlitMaterial("Link_PinShadow", PinShadowColor);

            Vector3 posA = new Vector3(a.BasePos.x, _roofPinY, a.BasePos.z);
            Vector3 posB = new Vector3(b.BasePos.x, _roofPinY, b.BasePos.z);

            Vector3 deltaXZ = new Vector3(posB.x - posA.x, 0f, posB.z - posA.z);
            float span = deltaXZ.magnitude;
            Vector3 perp = span > 0.001f
                ? new Vector3(-deltaXZ.z / span, 0f, deltaXZ.x / span)
                : Vector3.forward;

            float archHeight = (ARCH_BASE_HEIGHT + span * ARCH_HEIGHT_PER_UNIT + info.HeightTier * CONFLICT_HEIGHT_STEP) * widthScale;
            float lateralBow = info.LateralBow * widthScale;

            BuildSplineTubeMesh(
                rod.OuterMesh, posA, posB, perp, archHeight, lateralBow,
                0, CURVE_TOTAL_SEGMENTS,
                OUTER_HALF_WIDTH * widthScale, OUTER_HALF_HEIGHT * widthScale, 0f);
            BuildSplineTubeMesh(
                rod.InnerAMesh, posA, posB, perp, archHeight, lateralBow,
                0, CURVE_HALF_SEGMENTS,
                INNER_HALF_WIDTH * widthScale, INNER_HALF_HEIGHT * widthScale, INNER_UP_OFFSET * widthScale);
            BuildSplineTubeMesh(
                rod.InnerBMesh, posA, posB, perp, archHeight, lateralBow,
                CURVE_HALF_SEGMENTS, CURVE_TOTAL_SEGMENTS,
                INNER_HALF_WIDTH * widthScale, INNER_HALF_HEIGHT * widthScale, INNER_UP_OFFSET * widthScale);

            rod.OuterRenderer.sharedMaterial = creamMat;
            rod.InnerARenderer.sharedMaterial = mainMatA;
            rod.InnerBRenderer.sharedMaterial = mainMatB;

            PlacePin(rod.PinA, posA, widthScale, creamMat, groupMat, darkMat, shadowMat);
            PlacePin(rod.PinB, posB, widthScale, creamMat, groupMat, darkMat, shadowMat);
        }

        private void BuildSplineTubeMesh(
            Mesh mesh,
            Vector3 posA,
            Vector3 posB,
            Vector3 perp,
            float archHeight,
            float lateralBow,
            int startStep,
            int endStep,
            float halfWidth,
            float halfHeight,
            float upOffset)
        {
            _vertBuffer.Clear();
            _normBuffer.Clear();
            _triBuffer.Clear();

            int ringCount = endStep - startStep + 1;
            for (int r = 0; r < ringCount; r++)
            {
                float t = (startStep + r) / (float)CURVE_TOTAL_SEGMENTS;
                Vector3 center = EvaluateArchPoint(posA, posB, perp, archHeight, lateralBow, t);
                Vector3 prev = EvaluateArchPoint(posA, posB, perp, archHeight, lateralBow, Mathf.Max(0f, t - 0.02f));
                Vector3 next = EvaluateArchPoint(posA, posB, perp, archHeight, lateralBow, Mathf.Min(1f, t + 0.02f));
                Vector3 tangent = (next - prev).normalized;
                if (tangent.sqrMagnitude < 0.0001f)
                {
                    tangent = Vector3.right;
                }

                Vector3 right = Vector3.Cross(Vector3.up, tangent).normalized;
                if (right.sqrMagnitude < 0.0001f)
                {
                    right = Vector3.forward;
                }

                Vector3 up = Vector3.Cross(tangent, right).normalized;
                center += up * upOffset;

                for (int s = 0; s < PROFILE_SIDES; s++)
                {
                    float angle = (s / (float)PROFILE_SIDES) * (Mathf.PI * 2f);
                    float cx = Mathf.Cos(angle);
                    float cy = Mathf.Sin(angle);
                    Vector3 normal = (right * cx + up * cy).normalized;
                    Vector3 vertex = center + right * (cx * halfWidth) + up * (cy * halfHeight);
                    _vertBuffer.Add(vertex);
                    _normBuffer.Add(normal);
                }
            }

            for (int r = 0; r < ringCount - 1; r++)
            {
                int rowA = r * PROFILE_SIDES;
                int rowB = (r + 1) * PROFILE_SIDES;
                for (int s = 0; s < PROFILE_SIDES; s++)
                {
                    int nextS = (s + 1) % PROFILE_SIDES;
                    int a0 = rowA + s;
                    int a1 = rowA + nextS;
                    int b0 = rowB + s;
                    int b1 = rowB + nextS;

                    _triBuffer.Add(a0);
                    _triBuffer.Add(a1);
                    _triBuffer.Add(b1);

                    _triBuffer.Add(a0);
                    _triBuffer.Add(b1);
                    _triBuffer.Add(b0);
                }
            }

            mesh.Clear();
            mesh.SetVertices(_vertBuffer);
            mesh.SetNormals(_normBuffer);
            mesh.SetTriangles(_triBuffer, 0);
            mesh.RecalculateBounds();
        }

        private static Vector3 EvaluateArchPoint(Vector3 posA, Vector3 posB, Vector3 perp, float archHeight, float lateralBow, float t)
        {
            float arc = Mathf.Sin(t * Mathf.PI);
            return Vector3.Lerp(posA, posB, t) + perp * (lateralBow * arc) + Vector3.up * (archHeight * arc);
        }

        private static void PlacePin(
            PinVisual pin,
            Vector3 position,
            float widthScale,
            Material collarMat,
            Material groupMat,
            Material coreMat,
            Material shadowMat)
        {
            pin.Shadow.position = position - Vector3.up * (0.024f * widthScale);
            pin.Shadow.localScale = new Vector3(PIN_SHADOW_SIZE * widthScale, 0.006f * widthScale, PIN_SHADOW_SIZE * widthScale);
            pin.ShadowRenderer.sharedMaterial = shadowMat;

            pin.Collar.position = position;
            pin.Collar.localScale = new Vector3(PIN_COLLAR_SIZE * widthScale, 0.048f * widthScale, PIN_COLLAR_SIZE * widthScale);
            pin.CollarRenderer.sharedMaterial = collarMat;

            pin.GroupRing.position = position + Vector3.up * (0.015f * widthScale);
            pin.GroupRing.localScale = new Vector3(PIN_GROUP_SIZE * widthScale, 0.056f * widthScale, PIN_GROUP_SIZE * widthScale);
            pin.GroupRingRenderer.sharedMaterial = groupMat;

            pin.Core.position = position + Vector3.up * (0.028f * widthScale);
            pin.Core.localScale = new Vector3(PIN_CORE_SIZE * widthScale, 0.064f * widthScale, PIN_CORE_SIZE * widthScale);
            pin.CoreRenderer.sharedMaterial = coreMat;
        }

        private static int CompareEndpoints(EndpointInfo a, EndpointInfo b)
        {
            int byLane = a.BasePos.x.CompareTo(b.BasePos.x);
            if (Mathf.Abs(a.BasePos.x - b.BasePos.x) > 0.15f)
            {
                return byLane;
            }

            return b.BasePos.z.CompareTo(a.BasePos.z);
        }

        private RodInstance GetOrCreateRod(int index)
        {
            while (_pool.Count <= index)
            {
                _pool.Add(CreateRodInstance(_pool.Count));
            }

            return _pool[index];
        }

        private RodInstance CreateRodInstance(int index)
        {
            Material creamMat = _materials.GetLitMaterial("Link_OuterCream", NeutralCreamColor, 0.35f);
            GameObject root = new GameObject($"LinkRod_{index}");
            root.transform.SetParent(transform, false);

            Renderer outerRend = CreateMeshObject("OuterMesh", root.transform, creamMat, out Mesh outerMesh);
            Renderer innerARend = CreateMeshObject("InnerA", root.transform, creamMat, out Mesh innerAMesh);
            Renderer innerBRend = CreateMeshObject("InnerB", root.transform, creamMat, out Mesh innerBMesh);

            return new RodInstance
            {
                Root = root,
                OuterMesh = outerMesh,
                OuterRenderer = outerRend,
                InnerAMesh = innerAMesh,
                InnerARenderer = innerARend,
                InnerBMesh = innerBMesh,
                InnerBRenderer = innerBRend,
                PinA = CreatePinVisual("PinA", root.transform, creamMat),
                PinB = CreatePinVisual("PinB", root.transform, creamMat)
            };
        }

        private static Renderer CreateMeshObject(string objName, Transform parent, Material mat, out Mesh mesh)
        {
            GameObject go = new GameObject(objName);
            go.transform.SetParent(parent, false);
            mesh = new Mesh { name = $"{objName}_SplineMesh" };
            mesh.MarkDynamic();
            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = mesh;
            MeshRenderer rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return rend;
        }

        private static PinVisual CreatePinVisual(string prefix, Transform parent, Material mat)
        {
            return new PinVisual
            {
                Shadow = CreatePrimitive(PrimitiveType.Cylinder, $"{prefix}_Shadow", parent, mat, false, out Renderer shadowRend),
                ShadowRenderer = shadowRend,
                Collar = CreatePrimitive(PrimitiveType.Cylinder, $"{prefix}_Collar", parent, mat, true, out Renderer collarRend),
                CollarRenderer = collarRend,
                GroupRing = CreatePrimitive(PrimitiveType.Cylinder, $"{prefix}_Group", parent, mat, false, out Renderer groupRend),
                GroupRingRenderer = groupRend,
                Core = CreatePrimitive(PrimitiveType.Cylinder, $"{prefix}_Core", parent, mat, false, out Renderer coreRend),
                CoreRenderer = coreRend
            };
        }

        private static Transform CreatePrimitive(PrimitiveType type, string objName, Transform parent, Material mat, bool castShadows, out Renderer renderer)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = mat;
            renderer.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        private struct EndpointInfo
        {
            public Vector3 BasePos;
            public CarColorType Color;
            public bool IsMystery;
            public bool IsLaunching;
            public float LaunchT;
        }

        private struct PendingRod
        {
            public EndpointInfo A;
            public EndpointInfo B;
            public int GroupKey;
            public Color GroupColor;
            public float WidthScale;
            public float LateralBow;
            public int HeightTier;
        }

        private struct PinVisual
        {
            public Transform Shadow;
            public Renderer ShadowRenderer;
            public Transform Collar;
            public Renderer CollarRenderer;
            public Transform GroupRing;
            public Renderer GroupRingRenderer;
            public Transform Core;
            public Renderer CoreRenderer;
        }

        private class RodInstance
        {
            public GameObject Root;
            public Mesh OuterMesh;
            public Renderer OuterRenderer;
            public Mesh InnerAMesh;
            public Renderer InnerARenderer;
            public Mesh InnerBMesh;
            public Renderer InnerBRenderer;
            public PinVisual PinA;
            public PinVisual PinB;
        }
    }
}
