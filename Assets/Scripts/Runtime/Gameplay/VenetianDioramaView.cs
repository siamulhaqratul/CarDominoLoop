using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class VenetianDioramaView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const int WAVE_COUNT = 14;
        private const float WORLD_SPAN_X = 56f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private MaterialFactory _materials;
        private Transform _root;
        private readonly List<Transform> _waves = new List<Transform>();
        private readonly List<float> _waveSpeeds = new List<float>();

        // ========================= PUBLIC METHODS ========================

        public void BuildEnvironment(DominoWorldLayout layout, int numQueueLanes, MaterialFactory materials)
        {
            _materials = materials;

            if (_root != null)
            {
                Destroy(_root.gameObject);
            }

            _waves.Clear();
            _waveSpeeds.Clear();

            _root = new GameObject("VenetianDiorama").transform;
            _root.SetParent(transform, false);

            Material plazaMat = _materials.GetLitMaterial("Diorama_Plaza", new Color(0.660f, 0.645f, 0.760f), 0.15f);
            Material waterMat = _materials.GetLitMaterial("Diorama_Water", new Color(0.291f, 0.743f, 0.893f), 0.85f);
            Material waveMat = _materials.GetTransparentUnlitMaterial("Diorama_Wave", new Color(1f, 1f, 1f, 0.45f));
            Material stoneMat = _materials.GetLitMaterial("Diorama_Stone", new Color(0.969f, 0.906f, 0.859f), 0.3f);
            Material stoneTrimMat = _materials.GetLitMaterial("Diorama_StoneTrim", new Color(0.878f, 0.780f, 0.725f), 0.25f);
            Material cafeMat = _materials.GetLitMaterial("Diorama_Cafe", new Color(0.940f, 0.728f, 0.335f), 0.4f);
            Material cafeDarkMat = _materials.GetLitMaterial("Diorama_CafeDark", new Color(0.808f, 0.576f, 0.238f), 0.35f);
            Material villaMat = _materials.GetLitMaterial("Diorama_Villa", new Color(0.921f, 0.561f, 0.398f), 0.4f);
            Material villaDarkMat = _materials.GetLitMaterial("Diorama_VillaDark", new Color(0.749f, 0.414f, 0.274f), 0.35f);
            Material redMat = _materials.GetLitMaterial("Diorama_AwningRed", new Color(0.970f, 0.465f, 0.435f), 0.4f);
            Material whiteMat = _materials.GetLitMaterial("Diorama_White", Color.white, 0.4f);
            Material cyanGlassMat = _materials.GetLitMaterial("Diorama_Glass", new Color(0.564f, 0.838f, 0.950f), 0.8f);
            Material archDoorMat = _materials.GetLitMaterial("Diorama_Door", new Color(0.307f, 0.465f, 0.722f), 0.5f);
            Material bushMat = _materials.GetLitMaterial("Diorama_Bush", new Color(0.393f, 0.738f, 0.412f), 0.3f);
            Material grassMat = _materials.GetLitMaterial("Diorama_Grass", new Color(0.580f, 0.755f, 0.414f), 0.2f);
            Material flowerGoldMat = _materials.GetLitMaterial("Diorama_FlowerGold", new Color(1.000f, 0.859f, 0.326f), 0.35f);
            Material trunkMat = _materials.GetLitMaterial("Diorama_Trunk", new Color(0.49f, 0.34f, 0.24f), 0.2f);
            Material lampPostMat = _materials.GetLitMaterial("Diorama_LampIron", new Color(0.18f, 0.21f, 0.34f), 0.5f);
            Material lampGlowMat = _materials.GetUnlitMaterial("Diorama_LampGlow", new Color(1f, 0.92f, 0.56f));

            // Plaza Floor (extended in X and -Z for tall portrait & wide landscape viewports)
            CreateBox("PlazaFloor", new Vector3(0f, -0.05f, -5.5f), new Vector3(WORLD_SPAN_X, 0.10f, 26.5f), plazaMat);

            // Seawall separating canal from plaza
            float seawallZ = 6.25f;
            CreateBox("SeawallMain", new Vector3(0f, 0.16f, seawallZ), new Vector3(WORLD_SPAN_X, 0.34f, 0.42f), stoneMat);
            CreateBox("SeawallTrim", new Vector3(0f, 0.06f, seawallZ - 0.22f), new Vector3(WORLD_SPAN_X, 0.14f, 0.08f), stoneTrimMat);

            // Turquoise Venetian Canal
            CreateBox("VenetianCanal", new Vector3(0f, -0.10f, 12.2f), new Vector3(WORLD_SPAN_X, 0.10f, 12.0f), waterMat);

            // Animated wave ripples
            for (int i = 0; i < WAVE_COUNT; i++)
            {
                float wz = 6.95f + (i % 3) * 0.85f;
                float wx = -13.0f + i * 2.0f;
                Transform wave = CreateBox($"Wave_{i}", new Vector3(wx, -0.04f, wz), new Vector3(0.65f + (i % 3) * 0.25f, 0.02f, 0.08f), waveMat).transform;
                _waves.Add(wave);
                _waveSpeeds.Add(0.55f + (i % 3) * 0.2f);
            }

            // Left Dock & Golden Striped-Awning Cafe
            CreateBox("LeftDock", new Vector3(-3.35f, 0.18f, 8.05f), new Vector3(4.3f, 0.36f, 2.35f), stoneMat);
            CreateBox("LeftDockTrim", new Vector3(-3.35f, 0.06f, 6.86f), new Vector3(4.3f, 0.14f, 0.10f), stoneTrimMat);
            CreateBox("CafeBody", new Vector3(-3.25f, 0.85f, 8.20f), new Vector3(3.3f, 1.0f, 1.75f), cafeMat);
            CreateBox("CafeRoofTrim", new Vector3(-3.25f, 1.38f, 8.20f), new Vector3(3.45f, 0.12f, 1.85f), cafeDarkMat);

            for (int s = 0; s < 6; s++)
            {
                float sx = -4.62f + s * 0.55f;
                Renderer aw = CreateBox($"CafeAwning_{s}", new Vector3(sx, 0.72f, 7.18f), new Vector3(0.55f, 0.16f, 0.52f), s % 2 == 0 ? redMat : whiteMat);
                aw.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            }

            CreateBox("CafeWindowL", new Vector3(-3.95f, 0.96f, 7.31f), new Vector3(0.65f, 0.42f, 0.06f), cyanGlassMat);
            CreateBox("CafeWindowR", new Vector3(-2.55f, 0.96f, 7.31f), new Vector3(0.65f, 0.42f, 0.06f), cyanGlassMat);
            CreatePottedBush("LeftBush", new Vector3(-1.45f, 0.38f, 7.12f), villaDarkMat, bushMat);

            // Right Dock & Terracotta Arched Villa
            CreateBox("RightDock", new Vector3(3.35f, 0.18f, 8.05f), new Vector3(4.3f, 0.36f, 2.35f), stoneMat);
            CreateBox("RightDockTrim", new Vector3(3.35f, 0.06f, 6.86f), new Vector3(4.3f, 0.14f, 0.10f), stoneTrimMat);
            CreateBox("VillaBody", new Vector3(3.25f, 0.90f, 8.20f), new Vector3(3.3f, 1.1f, 1.75f), villaMat);
            CreateBox("VillaRoofTrim", new Vector3(3.25f, 1.48f, 8.20f), new Vector3(3.45f, 0.12f, 1.85f), villaDarkMat);
            CreateBox("VillaPillarL", new Vector3(2.25f, 0.72f, 7.31f), new Vector3(0.24f, 0.72f, 0.14f), stoneMat);
            CreateBox("VillaPillarR", new Vector3(4.25f, 0.72f, 7.31f), new Vector3(0.24f, 0.72f, 0.14f), stoneMat);
            CreateBox("VillaArchDoor", new Vector3(3.25f, 0.68f, 7.31f), new Vector3(0.75f, 0.64f, 0.08f), archDoorMat);
            CreatePottedBush("RightBush", new Vector3(1.45f, 0.38f, 7.12f), villaDarkMat, bushMat);

            // Seawall lamps flanking the buildings
            CreateLampPost("SeawallLampL", new Vector3(-5.35f, 0.32f, seawallZ - 0.1f), 1f, lampPostMat, lampGlowMat);
            CreateLampPost("SeawallLampR", new Vector3(5.35f, 0.32f, seawallZ - 0.1f), -1f, lampPostMat, lampGlowMat);

            // Bottom Sidewalk & Grass Islands with Flowers, Bushes, Trees and Lamps flanking the launch queue
            float qHalf = (layout.QueueSpacing * numQueueLanes) * 0.5f + 0.45f;
            float islandWidth = Mathf.Max(2.2f, 10.5f - qHalf);
            float leftCenterX = -qHalf - islandWidth * 0.5f;
            float rightCenterX = qHalf + islandWidth * 0.5f;
            float queueSpanZ = Mathf.Max(4.2f, Mathf.Max(0, layout.MaxQueueDepth - 1) * layout.QueueRowStep + layout.QueueCarLength + 1.8f);
            float islandLength = Mathf.Max(7.4f, queueSpanZ + 0.6f);
            float islandTopZ = layout.QueueTopZ + layout.QueueCarLength * 0.24f;
            float islandZ = islandTopZ - islandLength * 0.5f;

            BuildSidewalkIsland("LeftIsland", leftCenterX, -qHalf, -1f, islandZ, islandTopZ, islandWidth, islandLength,
                stoneMat, stoneTrimMat, grassMat, bushMat, trunkMat, lampPostMat, lampGlowMat, whiteMat, flowerGoldMat);
            BuildSidewalkIsland("RightIsland", rightCenterX, qHalf, 1f, islandZ, islandTopZ, islandWidth, islandLength,
                stoneMat, stoneTrimMat, grassMat, bushMat, trunkMat, lampPostMat, lampGlowMat, whiteMat, flowerGoldMat);
        }

        public void UpdateWaves(float dt)
        {
            for (int i = 0; i < _waves.Count; i++)
            {
                Transform wave = _waves[i];
                if (wave == null)
                {
                    continue;
                }

                Vector3 pos = wave.position;
                pos.x += _waveSpeeds[i] * dt;
                if (pos.x > 13.5f)
                {
                    pos.x = -13.5f;
                }

                wave.position = pos;
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildSidewalkIsland(
            string islandName,
            float cx,
            float innerEdgeX,
            float sideSign,
            float cz,
            float topZ,
            float width,
            float length,
            Material stoneMat,
            Material trimMat,
            Material grassMat,
            Material bushMat,
            Material trunkMat,
            Material lampPostMat,
            Material lampGlowMat,
            Material whiteMat,
            Material goldMat)
        {
            CreateBox($"{islandName}_Trim", new Vector3(cx, 0.05f, cz - 0.06f), new Vector3(width, 0.10f, length), trimMat);
            CreateBox($"{islandName}_Curb", new Vector3(cx, 0.12f, cz), new Vector3(width, 0.10f, length), stoneMat);
            CreateBox($"{islandName}_Grass", new Vector3(cx, 0.18f, cz), new Vector3(Mathf.Max(0.8f, width - 0.36f), 0.06f, length - 0.36f), grassMat);

            float flowerAnchorX = innerEdgeX + sideSign * 0.58f;
            for (int f = 0; f < 4; f++)
            {
                float fz = topZ - 1.1f - f * 1.45f;
                float fx = flowerAnchorX + (f % 2 == 0 ? 0.12f : -0.12f);
                CreateSphere($"{islandName}_FlowerPetals_{f}", new Vector3(fx, 0.23f, fz), new Vector3(0.22f, 0.08f, 0.22f), whiteMat);
                CreateSphere($"{islandName}_FlowerCore_{f}", new Vector3(fx, 0.26f, fz), new Vector3(0.10f, 0.08f, 0.10f), goldMat);
            }

            // Bushes hugging the inner grass border
            CreateBushCluster($"{islandName}_BushTop", new Vector3(innerEdgeX + sideSign * 0.65f, 0.20f, topZ - 0.55f), 0.85f, bushMat, grassMat);
            CreateBushCluster($"{islandName}_BushMid", new Vector3(innerEdgeX + sideSign * 0.72f, 0.20f, topZ - 3.35f), 1.0f, bushMat, grassMat);
            CreateBushCluster($"{islandName}_BushLow", new Vector3(innerEdgeX + sideSign * 0.65f, 0.20f, topZ - 5.90f), 0.80f, bushMat, grassMat);

            // Stylized trees set back slightly so they frame the queue without obscuring cars
            CreateStylizedTree($"{islandName}_TreeTop", new Vector3(innerEdgeX + sideSign * 1.35f, 0.20f, topZ - 1.85f), 1.0f, trunkMat, bushMat, grassMat);
            CreateStylizedTree($"{islandName}_TreeLow", new Vector3(innerEdgeX + sideSign * 1.50f, 0.20f, topZ - 4.85f), 0.88f, trunkMat, bushMat, grassMat);

            // Street lamps along the sidewalk curb
            CreateLampPost($"{islandName}_LampTop", new Vector3(innerEdgeX + sideSign * 0.26f, 0.17f, topZ - 2.35f), -sideSign, lampPostMat, lampGlowMat);
            CreateLampPost($"{islandName}_LampLow", new Vector3(innerEdgeX + sideSign * 0.26f, 0.17f, topZ - 5.25f), -sideSign, lampPostMat, lampGlowMat);
        }

        private void CreateBushCluster(string clusterName, Vector3 basePos, float scale, Material bushMat, Material grassMat)
        {
            CreateSphere($"{clusterName}_A", basePos + new Vector3(0f, 0.16f * scale, 0f), new Vector3(0.54f, 0.40f, 0.54f) * scale, bushMat);
            CreateSphere($"{clusterName}_B", basePos + new Vector3(0.22f * scale, 0.12f * scale, -0.14f * scale), new Vector3(0.38f, 0.30f, 0.38f) * scale, grassMat);
            CreateSphere($"{clusterName}_C", basePos + new Vector3(-0.20f * scale, 0.11f * scale, 0.14f * scale), new Vector3(0.36f, 0.28f, 0.36f) * scale, bushMat);
        }

        private void CreateStylizedTree(string treeName, Vector3 basePos, float scale, Material trunkMat, Material bushMat, Material crownMat)
        {
            CreateCylinder($"{treeName}_Trunk", basePos + Vector3.up * (0.34f * scale), new Vector3(0.16f, 0.34f, 0.16f) * scale, trunkMat);
            CreateSphere($"{treeName}_CanopyA", basePos + Vector3.up * (0.86f * scale), new Vector3(0.86f, 0.68f, 0.86f) * scale, bushMat);
            CreateSphere($"{treeName}_CanopyB", basePos + new Vector3(0.10f * scale, 1.12f * scale, -0.06f * scale), new Vector3(0.62f, 0.52f, 0.62f) * scale, crownMat);
        }

        private void CreateLampPost(string lampName, Vector3 basePos, float armDirX, Material postMat, Material glowMat)
        {
            CreateCylinder($"{lampName}_Base", basePos + Vector3.up * 0.06f, new Vector3(0.18f, 0.06f, 0.18f), postMat);
            CreateCylinder($"{lampName}_Pole", basePos + Vector3.up * 0.58f, new Vector3(0.07f, 0.52f, 0.07f), postMat);
            CreateBox($"{lampName}_Arm", basePos + new Vector3(armDirX * 0.13f, 1.05f, 0f), new Vector3(0.30f, 0.06f, 0.07f), postMat);
            CreateSphere($"{lampName}_Lantern", basePos + new Vector3(armDirX * 0.24f, 1.04f, 0f), new Vector3(0.22f, 0.22f, 0.22f), glowMat);
            CreateCylinder($"{lampName}_Cap", basePos + new Vector3(armDirX * 0.24f, 1.15f, 0f), new Vector3(0.12f, 0.025f, 0.12f), postMat);
        }

        private void CreatePottedBush(string bushName, Vector3 pos, Material potMat, Material leafMat)
        {
            CreateBox($"{bushName}_Pot", pos, new Vector3(0.28f, 0.22f, 0.28f), potMat);
            CreateSphere($"{bushName}_Leaves", pos + Vector3.up * 0.20f, new Vector3(0.42f, 0.36f, 0.42f), leafMat);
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

        private Renderer CreateCylinder(string objName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(_root, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            return rend;
        }

        private Renderer CreateSphere(string objName, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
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
