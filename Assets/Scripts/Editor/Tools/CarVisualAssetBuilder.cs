using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CarDominoLoop.Editor
{
    public static class CarVisualAssetBuilder
    {
        // =========================== CONSTANTS ===========================

        public const string FBX_PATH = "Assets/GameAssets/Art Graphics/Models/Cars/Mini_Car.fbx";

        private const string GENERATED_MESH_DIR = "Assets/GameAssets/Art Graphics/Models/Cars/Generated";
        private const string MATERIAL_DIR = "Assets/GameAssets/Art Graphics/Materials/Cars";
        private const string EYES_TEXTURE_DIR = "Assets/GameAssets/Art Graphics/Textures/Eyes/Temp";
        private const string PREFAB_PATH = "Assets/GameAssets/Prefabs/Cars/CarUnit_Mini.prefab";
        private const string EYES_SHEET_PATH = "Assets/GameAssets/ScriptableObjects/Cars/CarEyesSheet_Temp.asset";
        private const string CONFIG_PATH = "Assets/Resources/CarVisualConfig.asset";
        private const string PALETTE_PATH = "Assets/Resources/CarColorPalette.asset";
        private const string CAR_PAINT_SHADER = "Custom/CarPaint";
        private const string UNLIT_SHADER = "Universal Render Pipeline/Unlit";
        private const float LAUNCH_OUTLINE_Y = 0.012f;
        private const float LAUNCH_OUTLINE_MARGIN = 0.16f;
        private const float LAUNCH_OUTLINE_THICKNESS = 0.07f;
        private const float LAUNCH_OUTLINE_CORNER_FACTOR = 0.26f;
        private const int LAUNCH_OUTLINE_CORNER_STEPS = 8;
        private const string FONT_ASSET_PATH = "Assets/GameAssets/Art Graphics/Fonts/Fredoka/TMP_Assets/Fredoka-Regular SDF.asset";
        private const string FONT_OUTLINE_MATERIAL_PATH = "Assets/GameAssets/Art Graphics/Fonts/Fredoka/Materials/Fredoka-Regular SDF Outline.mat";

        private const float WELD_PRECISION = 10000f;
        private const float GROUND_TOLERANCE = 0.03f;

        // Mini_Car temporary region heuristics (fractions of model height; metres from body ends)
        private const float GLASS_MIN_HEIGHT = 0.613f;
        private const float GLASS_MAX_HEIGHT = 0.94f;
        private const float GLASS_MAX_UP_NORMAL = 0.75f;
        private const float WINDSHIELD_MIN_FORWARD_NORMAL = 0.35f;
        private const float HUB_MIN_SIDE_NORMAL = 0.8f;
        private const float HUB_RADIUS_FRACTION = 0.53f;
        private const float ROOF_MIN_HEIGHT = 0.95f;

        private const int EYE_CELL_WIDTH = 256;
        private const int EYE_CELL_HEIGHT = 128;
        private const float EYES_WIDTH_OF_WINDSHIELD = 0.78f;
        private const float EYES_SURFACE_CLEARANCE = 0.012f;
        private const float EYES_TILT_TOWARD_UP = 0.55f;
        private const int REGION_SMOOTH_PASSES = 2;
        private const float REGION_SMOOTH_MAJORITY = 2f;

        private static readonly Color RegionPaint = new Color(1f, 0f, 0f, 0f);
        private static readonly Color RegionDark = new Color(0f, 1f, 0f, 0f);
        private static readonly Color RegionDarkGlass = new Color(0f, 1f, 0f, 1f);
        private static readonly Color RegionWhite = new Color(0f, 0f, 1f, 0f);

        private static readonly string[] WheelNames = { "Wheel_FL", "Wheel_FR", "Wheel_RL", "Wheel_RR" };

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Build Car Visual Assets", false, 13)]
        public static void BuildAll()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(FBX_PATH);
            if (model == null)
            {
                Debug.LogError($"[CarVisualAssetBuilder] Model not found at {FBX_PATH}");
                return;
            }

            CarModelAnalysis analysis = AnalyzeModel(model);
            if (!analysis.IsValid)
            {
                Debug.LogError($"[CarVisualAssetBuilder] Model analysis failed: {analysis.Error}");
                return;
            }

            EnsureFolder(GENERATED_MESH_DIR);
            EnsureFolder(MATERIAL_DIR);
            EnsureFolder(EYES_TEXTURE_DIR);
            EnsureFolder(Path.GetDirectoryName(PREFAB_PATH).Replace('\\', '/'));
            EnsureFolder(Path.GetDirectoryName(EYES_SHEET_PATH).Replace('\\', '/'));

            Mesh bodyMesh = SaveMesh(analysis.BodyMesh, $"{GENERATED_MESH_DIR}/Car_Body.asset");
            Mesh[] wheelMeshes = new Mesh[4];
            for (int i = 0; i < 4; i++)
            {
                wheelMeshes[i] = SaveMesh(analysis.WheelMeshes[i], $"{GENERATED_MESH_DIR}/Car_{WheelNames[i]}.asset");
            }

            Material[] colorMaterials = BuildColorMaterials();
            Material rimMaterial = BuildLaunchRimMaterial();
            CarEyesSheetSO eyesSheet = BuildEyesSheet(analysis.EyesWidth);
            CarUnit prefab = BuildPrefab(analysis, bodyMesh, wheelMeshes, colorMaterials[(int)CarColorType.Blue], rimMaterial);

            CarVisualConfigSO config = AssetDatabase.LoadAssetAtPath<CarVisualConfigSO>(CONFIG_PATH);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<CarVisualConfigSO>();
                AssetDatabase.CreateAsset(config, CONFIG_PATH);
            }

            config.SetGeneratedData(prefab, colorMaterials, rimMaterial, analysis.ModelSize, analysis.WheelRadius, eyesSheet);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[CarVisualAssetBuilder] Built car visuals: islands={analysis.IslandCount}, size={analysis.ModelSize}, wheelRadius={analysis.WheelRadius:F3}, regions={analysis.RegionSummary}");
        }

        public static CarModelAnalysis AnalyzeModel(GameObject model)
        {
            CarModelAnalysis result = new CarModelAnalysis();

            List<Vector3> positions = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<Vector2> uvs = new List<Vector2>();
            List<int> triangles = new List<int>();
            CollectMeshData(model, positions, normals, uvs, triangles);

            if (triangles.Count == 0)
            {
                result.Error = "No mesh data found.";
                return result;
            }

            NormalizeOrientation(positions, normals);

            int triCount = triangles.Count / 3;
            int[] islandOfTri = ComputeIslands(positions, triangles, out int islandCount);
            result.IslandCount = islandCount;

            Bounds[] islandBounds = new Bounds[islandCount];
            int[] islandTriCount = new int[islandCount];
            bool[] islandInit = new bool[islandCount];
            for (int t = 0; t < triCount; t++)
            {
                int island = islandOfTri[t];
                islandTriCount[island]++;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = positions[triangles[t * 3 + k]];
                    if (!islandInit[island])
                    {
                        islandBounds[island] = new Bounds(p, Vector3.zero);
                        islandInit[island] = true;
                    }
                    else
                    {
                        islandBounds[island].Encapsulate(p);
                    }
                }
            }

            int bodyIsland = 0;
            for (int i = 1; i < islandCount; i++)
            {
                if (islandTriCount[i] > islandTriCount[bodyIsland]) bodyIsland = i;
            }

            List<int> wheelIslands = new List<int>();
            for (int i = 0; i < islandCount; i++)
            {
                if (i != bodyIsland && islandBounds[i].min.y < GROUND_TOLERANCE)
                {
                    wheelIslands.Add(i);
                }
            }

            if (wheelIslands.Count != 4)
            {
                System.Text.StringBuilder info = new System.Text.StringBuilder();
                for (int i = 0; i < islandCount; i++)
                {
                    info.Append($"\n  island {i}: tris={islandTriCount[i]} min={islandBounds[i].min:F3} max={islandBounds[i].max:F3}");
                }

                result.Error = $"Expected 4 wheel islands touching the ground, found {wheelIslands.Count} (islands={islandCount}).{info}";
                return result;
            }

            int[] wheelSlotOfIsland = new int[islandCount];
            for (int i = 0; i < islandCount; i++) wheelSlotOfIsland[i] = -1;
            result.WheelCenters = new Vector3[4];
            float radiusSum = 0f;
            foreach (int island in wheelIslands)
            {
                Vector3 c = islandBounds[island].center;
                int slot = (c.z > 0f ? 0 : 2) + (c.x < 0f ? 0 : 1);
                wheelSlotOfIsland[island] = slot;
                result.WheelCenters[slot] = c;
                radiusSum += islandBounds[island].extents.y;
            }

            result.WheelRadius = radiusSum / 4f;
            Bounds bodyBounds = islandBounds[bodyIsland];
            Bounds all = islandBounds[0];
            for (int i = 1; i < islandCount; i++) all.Encapsulate(islandBounds[i]);
            result.ModelSize = all.size;
            result.AxleHeight = result.WheelCenters[0].y;

            float height = all.size.y;
            Vector3[] lampCenters =
            {
                new Vector3(-0.40f, 0.335f, bodyBounds.max.z - 0.097f),
                new Vector3(0.40f, 0.335f, bodyBounds.max.z - 0.097f),
                new Vector3(-0.35f, 0.39f, bodyBounds.min.z + 0.036f),
                new Vector3(0.35f, 0.39f, bodyBounds.min.z + 0.036f)
            };
            float[] lampRadii = { 0.05f, 0.05f, 0.075f, 0.075f };

            Color[] triRegion = new Color[triCount];
            int paintCount = 0, darkCount = 0, whiteCount = 0;
            Vector3 windshieldSum = Vector3.zero;
            Vector3 windshieldNormalSum = Vector3.zero;
            float windshieldArea = 0f;
            float windshieldMinX = float.MaxValue, windshieldMaxX = float.MinValue;
            Vector3 roofSum = Vector3.zero;
            int roofCount = 0;
            List<Vector3> windshieldPoints = new List<Vector3>();

            for (int t = 0; t < triCount; t++)
            {
                Vector3 a = positions[triangles[t * 3]];
                Vector3 b = positions[triangles[t * 3 + 1]];
                Vector3 c = positions[triangles[t * 3 + 2]];
                Vector3 cross = Vector3.Cross(b - a, c - a);
                float area = cross.magnitude * 0.5f;
                Vector3 n = cross.sqrMagnitude > 1e-12f ? cross.normalized : Vector3.up;
                Vector3 vertexNormal = (normals[triangles[t * 3]] + normals[triangles[t * 3 + 1]] + normals[triangles[t * 3 + 2]]).normalized;
                if (Vector3.Dot(n, vertexNormal) < 0f) n = -n;
                Vector3 centroid = (a + b + c) / 3f;
                int island = islandOfTri[t];

                Color region;
                int wheelSlot = wheelSlotOfIsland[island];
                if (wheelSlot >= 0)
                {
                    Vector3 wc = result.WheelCenters[wheelSlot];
                    float radial = new Vector2(centroid.y - wc.y, centroid.z - wc.z).magnitude;
                    bool hub = Mathf.Abs(n.x) > HUB_MIN_SIDE_NORMAL && radial < result.WheelRadius * HUB_RADIUS_FRACTION;
                    region = hub ? RegionWhite : RegionDark;
                }
                else
                {
                    bool glassBand = island == bodyIsland
                        && centroid.y > height * GLASS_MIN_HEIGHT
                        && centroid.y < height * GLASS_MAX_HEIGHT
                        && Mathf.Abs(n.y) < GLASS_MAX_UP_NORMAL;

                    if (glassBand && n.z > WINDSHIELD_MIN_FORWARD_NORMAL)
                    {
                        region = RegionDarkGlass;
                        windshieldSum += centroid * area;
                        windshieldNormalSum += n * area;
                        windshieldArea += area;
                        windshieldPoints.Add(a);
                        windshieldPoints.Add(b);
                        windshieldPoints.Add(c);
                        windshieldMinX = Mathf.Min(windshieldMinX, Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
                        windshieldMaxX = Mathf.Max(windshieldMaxX, Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
                    }
                    else if (glassBand)
                    {
                        region = RegionDarkGlass;
                    }
                    else if (IsInsideAnyLamp(centroid, lampCenters, lampRadii))
                    {
                        region = RegionWhite;
                    }
                    else
                    {
                        region = RegionPaint;
                    }

                    if (island == bodyIsland && centroid.y > height * ROOF_MIN_HEIGHT)
                    {
                        roofSum += centroid;
                        roofCount++;
                    }
                }

                triRegion[t] = region;
                if (region.r > 0.5f) paintCount++;
                else if (region.g > 0.5f) darkCount++;
                else whiteCount++;
            }

            SmoothBodyRegions(positions, triangles, triRegion, islandOfTri, bodyIsland);
            paintCount = darkCount = whiteCount = 0;
            foreach (Color r in triRegion)
            {
                if (r.r > 0.5f) paintCount++;
                else if (r.g > 0.5f) darkCount++;
                else whiteCount++;
            }

            if (windshieldArea <= 0f)
            {
                result.Error = "Windshield region not detected.";
                return result;
            }

            Vector3 windshieldCenter = windshieldSum / windshieldArea;
            Vector3 windshieldNormal = windshieldNormalSum.normalized;
            float bulge = 0f;
            foreach (Vector3 point in windshieldPoints)
            {
                bulge = Mathf.Max(bulge, Vector3.Dot(point - windshieldCenter, windshieldNormal));
            }

            result.EyesPosition = windshieldCenter + windshieldNormal * (bulge + EYES_SURFACE_CLEARANCE);
            result.EyesNormal = Vector3.Slerp(windshieldNormal, Vector3.up, EYES_TILT_TOWARD_UP).normalized;
            result.EyesWidth = (windshieldMaxX - windshieldMinX) * EYES_WIDTH_OF_WINDSHIELD;
            Vector3 roofCenter = roofCount > 0 ? roofSum / roofCount : Vector3.zero;
            roofCenter.y = height;
            result.RoofCenter = roofCenter;
            result.RegionSummary = $"paint={paintCount} dark={darkCount} white={whiteCount}";

            result.BodyMesh = BuildRegionMesh("Car_Body", positions, normals, uvs, triangles, triRegion, t => wheelSlotOfIsland[islandOfTri[t]] < 0, Vector3.zero);
            result.WheelMeshes = new Mesh[4];
            for (int slot = 0; slot < 4; slot++)
            {
                int capturedSlot = slot;
                result.WheelMeshes[slot] = BuildRegionMesh($"Car_{WheelNames[slot]}", positions, normals, uvs, triangles, triRegion,
                    t => wheelSlotOfIsland[islandOfTri[t]] == capturedSlot, result.WheelCenters[slot]);
            }

            result.IsValid = true;
            return result;
        }

        // ========================= PRIVATE METHODS =======================

        private static void CollectMeshData(GameObject model, List<Vector3> positions, List<Vector3> normals, List<Vector2> uvs, List<int> triangles)
        {
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null) continue;

                // Include the asset root's own transform: single-mesh FBX files keep the exporter's rotation/scale on the root
                Matrix4x4 toRoot = filter.transform.localToWorldMatrix;
                Matrix4x4 normalMatrix = toRoot.inverse.transpose;
                int baseIndex = positions.Count;
                Vector3[] v = mesh.vertices;
                Vector3[] n = mesh.normals;
                Vector2[] uv = mesh.uv;

                for (int i = 0; i < v.Length; i++)
                {
                    positions.Add(toRoot.MultiplyPoint3x4(v[i]));
                    normals.Add(n.Length == v.Length ? normalMatrix.MultiplyVector(n[i]).normalized : Vector3.up);
                    uvs.Add(uv.Length == v.Length ? uv[i] : Vector2.zero);
                }

                bool flip = toRoot.determinant < 0f;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    int[] tris = mesh.GetTriangles(s);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        triangles.Add(baseIndex + tris[i]);
                        triangles.Add(baseIndex + (flip ? tris[i + 2] : tris[i + 1]));
                        triangles.Add(baseIndex + (flip ? tris[i + 1] : tris[i + 2]));
                    }
                }
            }
        }

        private static void NormalizeOrientation(List<Vector3> positions, List<Vector3> normals)
        {
            Bounds bounds = ComputeBounds(positions);
            Quaternion rotation = Quaternion.identity;

            // Length axis must be Z
            if (bounds.size.x > bounds.size.z)
            {
                rotation = Quaternion.Euler(0f, 90f, 0f);
                ApplyRotation(positions, normals, rotation);
                bounds = ComputeBounds(positions);
            }

            // Front is the end with the lower hood
            float endBand = bounds.size.z * 0.15f;
            float maxHeightPlusZ = float.MinValue;
            float maxHeightMinusZ = float.MinValue;
            foreach (Vector3 p in positions)
            {
                if (p.z > bounds.max.z - endBand) maxHeightPlusZ = Mathf.Max(maxHeightPlusZ, p.y);
                if (p.z < bounds.min.z + endBand) maxHeightMinusZ = Mathf.Max(maxHeightMinusZ, p.y);
            }

            if (maxHeightPlusZ > maxHeightMinusZ)
            {
                ApplyRotation(positions, normals, Quaternion.Euler(0f, 180f, 0f));
                bounds = ComputeBounds(positions);
            }

            Vector3 offset = new Vector3(-bounds.center.x, -bounds.min.y, -bounds.center.z);
            for (int i = 0; i < positions.Count; i++)
            {
                positions[i] += offset;
            }
        }

        private static void ApplyRotation(List<Vector3> positions, List<Vector3> normals, Quaternion rotation)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                positions[i] = rotation * positions[i];
                normals[i] = rotation * normals[i];
            }
        }

        private static Bounds ComputeBounds(List<Vector3> positions)
        {
            Bounds bounds = new Bounds(positions[0], Vector3.zero);
            for (int i = 1; i < positions.Count; i++) bounds.Encapsulate(positions[i]);
            return bounds;
        }

        private static int[] ComputeIslands(List<Vector3> positions, List<int> triangles, out int islandCount)
        {
            Dictionary<Vector3Int, int> weldMap = new Dictionary<Vector3Int, int>();
            int[] weldId = new int[positions.Count];
            for (int i = 0; i < positions.Count; i++)
            {
                Vector3 p = positions[i];
                Vector3Int key = new Vector3Int(Mathf.RoundToInt(p.x * WELD_PRECISION), Mathf.RoundToInt(p.y * WELD_PRECISION), Mathf.RoundToInt(p.z * WELD_PRECISION));
                if (!weldMap.TryGetValue(key, out int id))
                {
                    id = weldMap.Count;
                    weldMap[key] = id;
                }

                weldId[i] = id;
            }

            int[] parent = new int[weldMap.Count];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;

            int triCount = triangles.Count / 3;
            for (int t = 0; t < triCount; t++)
            {
                int a = weldId[triangles[t * 3]];
                Union(parent, a, weldId[triangles[t * 3 + 1]]);
                Union(parent, a, weldId[triangles[t * 3 + 2]]);
            }

            Dictionary<int, int> rootToIsland = new Dictionary<int, int>();
            int[] islandOfTri = new int[triCount];
            for (int t = 0; t < triCount; t++)
            {
                int root = Find(parent, weldId[triangles[t * 3]]);
                if (!rootToIsland.TryGetValue(root, out int island))
                {
                    island = rootToIsland.Count;
                    rootToIsland[root] = island;
                }

                islandOfTri[t] = island;
            }

            islandCount = rootToIsland.Count;
            return islandOfTri;
        }

        private static int Find(int[] parent, int x)
        {
            while (parent[x] != x)
            {
                parent[x] = parent[parent[x]];
                x = parent[x];
            }

            return x;
        }

        private static void Union(int[] parent, int a, int b)
        {
            int ra = Find(parent, a);
            int rb = Find(parent, b);
            if (ra != rb) parent[ra] = rb;
        }

        private static bool IsInsideAnyLamp(Vector3 point, Vector3[] centers, float[] radii)
        {
            for (int i = 0; i < centers.Length; i++)
            {
                if ((point - centers[i]).sqrMagnitude < radii[i] * radii[i]) return true;
            }

            return false;
        }

        // Flips isolated paint/glass triangles on the body to match their neighbours.
        // Removes dark specks where small triangles straddle the glass-band thresholds.
        private static void SmoothBodyRegions(List<Vector3> positions, List<int> triangles, Color[] triRegion, int[] islandOfTri, int bodyIsland)
        {
            int triCount = triRegion.Length;
            Dictionary<Vector3Int, List<int>> trisByVertex = new Dictionary<Vector3Int, List<int>>();
            float[] triArea = new float[triCount];

            Vector3Int Key(Vector3 p) => new Vector3Int(
                Mathf.RoundToInt(p.x * WELD_PRECISION),
                Mathf.RoundToInt(p.y * WELD_PRECISION),
                Mathf.RoundToInt(p.z * WELD_PRECISION));

            for (int t = 0; t < triCount; t++)
            {
                if (islandOfTri[t] != bodyIsland) continue;
                Vector3 a = positions[triangles[t * 3]];
                Vector3 b = positions[triangles[t * 3 + 1]];
                Vector3 c = positions[triangles[t * 3 + 2]];
                triArea[t] = Vector3.Cross(b - a, c - a).magnitude * 0.5f;
                for (int k = 0; k < 3; k++)
                {
                    Vector3Int key = Key(positions[triangles[t * 3 + k]]);
                    if (!trisByVertex.TryGetValue(key, out List<int> list))
                    {
                        list = new List<int>();
                        trisByVertex[key] = list;
                    }
                    list.Add(t);
                }
            }

            HashSet<int> seen = new HashSet<int>();
            for (int pass = 0; pass < REGION_SMOOTH_PASSES; pass++)
            {
                Color[] next = (Color[])triRegion.Clone();
                for (int t = 0; t < triCount; t++)
                {
                    if (islandOfTri[t] != bodyIsland) continue;
                    bool isPaint = triRegion[t].r > 0.5f;
                    bool isGlass = triRegion[t].g > 0.5f && triRegion[t].a > 0.5f;
                    if (!isPaint && !isGlass) continue;

                    float paintArea = 0f, glassArea = 0f;
                    seen.Clear();
                    for (int k = 0; k < 3; k++)
                    {
                        foreach (int n in trisByVertex[Key(positions[triangles[t * 3 + k]])])
                        {
                            if (n == t || !seen.Add(n)) continue;
                            Color nr = triRegion[n];
                            if (nr.r > 0.5f) paintArea += triArea[n];
                            else if (nr.g > 0.5f && nr.a > 0.5f) glassArea += triArea[n];
                        }
                    }

                    if (isPaint && glassArea > paintArea * REGION_SMOOTH_MAJORITY) next[t] = RegionDarkGlass;
                    else if (isGlass && paintArea > glassArea * REGION_SMOOTH_MAJORITY) next[t] = RegionPaint;
                }

                Array.Copy(next, triRegion, triCount);
            }
        }

        private static Mesh BuildRegionMesh(
            string meshName,
            List<Vector3> positions,
            List<Vector3> normals,
            List<Vector2> uvs,
            List<int> triangles,
            Color[] triRegion,
            Func<int, bool> includeTri,
            Vector3 origin)
        {
            Dictionary<long, int> remap = new Dictionary<long, int>();
            List<Vector3> outPos = new List<Vector3>();
            List<Vector3> outNrm = new List<Vector3>();
            List<Vector2> outUv = new List<Vector2>();
            List<Color> outCol = new List<Color>();
            List<int> outTris = new List<int>();

            int triCount = triangles.Count / 3;
            for (int t = 0; t < triCount; t++)
            {
                if (!includeTri(t)) continue;
                Color region = triRegion[t];
                long regionKey = RegionKey(region);
                for (int k = 0; k < 3; k++)
                {
                    int src = triangles[t * 3 + k];
                    long key = ((long)src << 3) | regionKey;
                    if (!remap.TryGetValue(key, out int dst))
                    {
                        dst = outPos.Count;
                        remap[key] = dst;
                        outPos.Add(positions[src] - origin);
                        outNrm.Add(normals[src]);
                        outUv.Add(uvs[src]);
                        outCol.Add(region);
                    }

                    outTris.Add(dst);
                }
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.indexFormat = outPos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(outPos);
            mesh.SetNormals(outNrm);
            mesh.SetUVs(0, outUv);
            mesh.SetColors(outCol);
            mesh.SetTriangles(outTris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static long RegionKey(Color region)
        {
            if (region.r > 0.5f) return 0;
            if (region.g > 0.5f) return region.a > 0.5f ? 2 : 1;
            return region.a > 0.5f ? 4 : 3;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }

            // Copy through the Mesh API so the GPU buffers are re-uploaded (CopySerialized leaves stale GPU data)
            existing.Clear();
            existing.indexFormat = mesh.indexFormat;
            existing.SetVertices(mesh.vertices);
            existing.SetNormals(mesh.normals);
            existing.SetUVs(0, mesh.uv);
            existing.SetColors(mesh.colors);
            existing.SetTriangles(mesh.triangles, 0);
            existing.RecalculateBounds();
            existing.name = Path.GetFileNameWithoutExtension(path);
            EditorUtility.SetDirty(existing);
            UnityEngine.Object.DestroyImmediate(mesh);
            return existing;
        }

        private static Material[] BuildColorMaterials()
        {
            Shader shader = Shader.Find(CAR_PAINT_SHADER);
            CarColorPaletteSO palette = AssetDatabase.LoadAssetAtPath<CarColorPaletteSO>(PALETTE_PATH);
            if (palette == null)
            {
                palette = ScriptableObject.CreateInstance<CarColorPaletteSO>();
                palette.PopulateDefaultGddPalette();
            }

            CarColorType[] colors = (CarColorType[])Enum.GetValues(typeof(CarColorType));
            Material[] result = new Material[colors.Length];
            foreach (CarColorType color in colors)
            {
                string path = $"{MATERIAL_DIR}/Car_{color}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, path);
                }

                mat.shader = shader;
                mat.SetColor("_PaintColor", palette.GetSwatch(color).MainBody);
                mat.enableInstancing = false;
                EditorUtility.SetDirty(mat);
                result[(int)color] = mat;
            }

            return result;
        }

        private static Mesh BuildLaunchOutlineMesh(float width, float length)
        {
            string path = $"{GENERATED_MESH_DIR}/Car_LaunchOutline.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Car_LaunchOutline" };
                AssetDatabase.CreateAsset(mesh, path);
            }

            float radius = Mathf.Min(width, length) * LAUNCH_OUTLINE_CORNER_FACTOR;
            List<Vector3> outer = BuildRoundedLoop(width * 0.5f, length * 0.5f, radius);
            List<Vector3> inner = BuildRoundedLoop(width * 0.5f - LAUNCH_OUTLINE_THICKNESS, length * 0.5f - LAUNCH_OUTLINE_THICKNESS, Mathf.Max(0.02f, radius - LAUNCH_OUTLINE_THICKNESS));
            int count = outer.Count;
            List<Vector3> vertices = new List<Vector3>(count * 2);
            vertices.AddRange(outer);
            vertices.AddRange(inner);
            List<int> triangles = new List<int>(count * 12);
            for (int i = 0; i < count; i++)
            {
                int next = (i + 1) % count;
                int o0 = i;
                int o1 = next;
                int i0 = count + i;
                int i1 = count + next;
                triangles.AddRange(new[] { o0, i0, o1, i0, i1, o1, o0, o1, i0, i0, o1, i1 });
            }

            Vector3[] normals = new Vector3[vertices.Count];
            for (int i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.up;
            }

            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.normals = normals;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static List<Vector3> BuildRoundedLoop(float halfWidth, float halfLength, float radius)
        {
            List<Vector3> loop = new List<Vector3>(LAUNCH_OUTLINE_CORNER_STEPS * 4 + 4);
            Vector2[] centers =
            {
                new Vector2(halfWidth - radius, halfLength - radius),
                new Vector2(-halfWidth + radius, halfLength - radius),
                new Vector2(-halfWidth + radius, -halfLength + radius),
                new Vector2(halfWidth - radius, -halfLength + radius)
            };

            for (int c = 0; c < centers.Length; c++)
            {
                for (int step = 0; step <= LAUNCH_OUTLINE_CORNER_STEPS; step++)
                {
                    float angle = (c + step / (float)LAUNCH_OUTLINE_CORNER_STEPS) * Mathf.PI * 0.5f;
                    loop.Add(new Vector3(centers[c].x + Mathf.Cos(angle) * radius, 0f, centers[c].y + Mathf.Sin(angle) * radius));
                }
            }

            return loop;
        }

        private static Material BuildLaunchRimMaterial()
        {
            string path = $"{MATERIAL_DIR}/Car_LaunchRim.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find(UNLIT_SHADER));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 1f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static CarEyesSheetSO BuildEyesSheet(float eyesWorldWidth)
        {
            float pixelsPerUnit = EYE_CELL_WIDTH / Mathf.Max(0.05f, eyesWorldWidth);
            Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
            foreach (KeyValuePair<string, Func<float, float, Color>> frame in CarEyeSpritePainter.GetFrames())
            {
                string path = $"{EYES_TEXTURE_DIR}/Eyes_{frame.Key}.png";
                CarEyeSpritePainter.WritePng(path, EYE_CELL_WIDTH, EYE_CELL_HEIGHT, frame.Value);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                sprites[frame.Key] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }

            CarEyesSheetSO sheet = AssetDatabase.LoadAssetAtPath<CarEyesSheetSO>(EYES_SHEET_PATH);
            if (sheet == null)
            {
                sheet = ScriptableObject.CreateInstance<CarEyesSheetSO>();
                AssetDatabase.CreateAsset(sheet, EYES_SHEET_PATH);
            }

            List<CarEyeClip> clips = new List<CarEyeClip>
            {
                MakeClip(CarEyeExpression.Open, 1f, true, sprites["Open"]),
                MakeClip(CarEyeExpression.Blink, 20f, false, sprites["Half"], sprites["Closed"], sprites["Closed"], sprites["Half"]),
                MakeClip(CarEyeExpression.LookLeft, 1f, true, sprites["LookLeft"]),
                MakeClip(CarEyeExpression.LookRight, 1f, true, sprites["LookRight"]),
                MakeClip(CarEyeExpression.Happy, 1f, true, sprites["Happy"]),
                MakeClip(CarEyeExpression.Surprised, 1f, true, sprites["Surprised"]),
                MakeClip(CarEyeExpression.Dizzy, 10f, true, sprites["DizzyA"], sprites["DizzyB"], sprites["DizzyC"])
            };
            sheet.SetClips(clips);
            EditorUtility.SetDirty(sheet);
            return sheet;
        }

        private static CarEyeClip MakeClip(CarEyeExpression expression, float fps, bool loop, params Sprite[] frames)
        {
            CarEyeClip clip = new CarEyeClip();
            clip.Configure(expression, frames, fps, loop);
            return clip;
        }

        private static CarUnit BuildPrefab(CarModelAnalysis analysis, Mesh bodyMesh, Mesh[] wheelMeshes, Material defaultMaterial, Material rimMaterial)
        {
            GameObject root = new GameObject("CarUnit_Mini");
            try
            {
                Transform modelRoot = CreateChild("ModelRoot", root.transform, Vector3.zero);
                Transform bodyPivot = CreateChild("BodyPivot", modelRoot, new Vector3(0f, analysis.AxleHeight, 0f));
                Transform body = CreateChild("Body", bodyPivot, new Vector3(0f, -analysis.AxleHeight, 0f));
                Renderer bodyRenderer = AddMesh(body.gameObject, bodyMesh, defaultMaterial);

                List<Renderer> paintRenderers = new List<Renderer> { bodyRenderer };
                Transform[] wheels = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    wheels[i] = CreateChild(WheelNames[i], modelRoot, analysis.WheelCenters[i]);
                    paintRenderers.Add(AddMesh(wheels[i].gameObject, wheelMeshes[i], defaultMaterial));
                }

                Transform eyes = CreateChild("EyesAnchor", bodyPivot, analysis.EyesPosition - new Vector3(0f, analysis.AxleHeight, 0f));
                Vector3 eyesUp = Vector3.ProjectOnPlane(Vector3.up, analysis.EyesNormal).normalized;
                eyes.localRotation = Quaternion.LookRotation(-analysis.EyesNormal, eyesUp);
                SpriteRenderer eyesSprite = eyes.gameObject.AddComponent<SpriteRenderer>();
                eyesSprite.flipX = true;
                eyesSprite.shadowCastingMode = ShadowCastingMode.Off;
                eyesSprite.receiveShadows = false;
                CarEyesAnimator eyesAnimator = eyes.gameObject.AddComponent<CarEyesAnimator>();
                SetSerialized(eyesAnimator, "_spriteRenderer", eyesSprite);

                GameObject badge = CreateChild("MysteryBadge", bodyPivot, Vector3.zero).gameObject;
                TextMeshPro text = badge.AddComponent<TextMeshPro>();
                text.rectTransform.localPosition = new Vector3(analysis.RoofCenter.x, analysis.ModelSize.y + 0.04f - analysis.AxleHeight, analysis.RoofCenter.z);
                text.rectTransform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FONT_ASSET_PATH);
                if (font != null) text.font = font;
                Material outline = AssetDatabase.LoadAssetAtPath<Material>(FONT_OUTLINE_MATERIAL_PATH);
                if (outline != null) text.fontSharedMaterial = outline;
                text.text = "?";
                text.fontSize = 8.5f;
                text.fontStyle = FontStyles.Bold;
                text.alignment = TextAlignmentOptions.Center;
                text.color = new Color(1f, 0.93f, 0.35f);
                text.rectTransform.sizeDelta = new Vector2(1.2f, 1.2f);
                badge.SetActive(false);

                Transform rim = CreateChild("LaunchRim", modelRoot, new Vector3(0f, LAUNCH_OUTLINE_Y, 0f));
                Mesh outlineMesh = BuildLaunchOutlineMesh(analysis.ModelSize.x + LAUNCH_OUTLINE_MARGIN, analysis.ModelSize.z + LAUNCH_OUTLINE_MARGIN);
                Renderer rimRenderer = AddMesh(rim.gameObject, outlineMesh, rimMaterial);
                rimRenderer.shadowCastingMode = ShadowCastingMode.Off;
                rim.gameObject.SetActive(false);

                CarMotionAnimator motion = root.AddComponent<CarMotionAnimator>();
                SetSerialized(motion, "_bodyPivot", bodyPivot);
                SetSerialized(motion, "_wheelFrontLeft", wheels[0]);
                SetSerialized(motion, "_wheelFrontRight", wheels[1]);
                SetSerialized(motion, "_wheelRearLeft", wheels[2]);
                SetSerialized(motion, "_wheelRearRight", wheels[3]);

                CarUnit unit = root.AddComponent<CarUnit>();
                SerializedObject so = new SerializedObject(unit);
                SerializedProperty renderersProp = so.FindProperty("_paintRenderers");
                renderersProp.arraySize = paintRenderers.Count;
                for (int i = 0; i < paintRenderers.Count; i++)
                {
                    renderersProp.GetArrayElementAtIndex(i).objectReferenceValue = paintRenderers[i];
                }

                so.FindProperty("_motion").objectReferenceValue = motion;
                so.FindProperty("_eyes").objectReferenceValue = eyesAnimator;
                so.FindProperty("_mysteryText").objectReferenceValue = text;
                so.FindProperty("_launchRim").objectReferenceValue = rim.gameObject;
                so.ApplyModifiedPropertiesWithoutUndo();

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, PREFAB_PATH);
                return saved.GetComponent<CarUnit>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Transform CreateChild(string childName, Transform parent, Vector3 localPosition)
        {
            Transform child = new GameObject(childName).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private static Renderer AddMesh(GameObject target, Mesh mesh, Material material)
        {
            target.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = target.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        private static void SetSerialized(UnityEngine.Object target, string propertyName, UnityEngine.Object value)
        {
            SerializedObject so = new SerializedObject(target);
            so.FindProperty(propertyName).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }
    }
}
