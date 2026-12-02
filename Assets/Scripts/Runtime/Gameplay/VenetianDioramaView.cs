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

            Material plazaMat = _materials.GetLitMaterial("Diorama_Plaza", new Color(0.588f, 0.557f, 0.769f), 0.15f);
            Material waterMat = _materials.GetLitMaterial("Diorama_Water", new Color(0.06f, 0.72f, 0.94f), 0.85f);
            Material waveMat = _materials.GetUnlitMaterial("Diorama_Wave", new Color(1f, 1f, 1f, 0.45f));
            Material stoneMat = _materials.GetLitMaterial("Diorama_Stone", new Color(0.969f, 0.906f, 0.859f), 0.3f);
            Material stoneTrimMat = _materials.GetLitMaterial("Diorama_StoneTrim", new Color(0.878f, 0.780f, 0.725f), 0.25f);
            Material cafeMat = _materials.GetLitMaterial("Diorama_Cafe", new Color(0.969f, 0.678f, 0.137f), 0.4f);
            Material cafeDarkMat = _materials.GetLitMaterial("Diorama_CafeDark", new Color(0.851f, 0.525f, 0.051f), 0.35f);
            Material villaMat = _materials.GetLitMaterial("Diorama_Villa", new Color(0.949f, 0.455f, 0.231f), 0.4f);
            Material villaDarkMat = _materials.GetLitMaterial("Diorama_VillaDark", new Color(0.788f, 0.318f, 0.122f), 0.35f);
            Material redMat = _materials.GetLitMaterial("Diorama_AwningRed", new Color(1f, 0.349f, 0.310f), 0.4f);
            Material whiteMat = _materials.GetLitMaterial("Diorama_White", Color.white, 0.4f);
            Material cyanGlassMat = _materials.GetLitMaterial("Diorama_Glass", new Color(0.420f, 0.831f, 1f), 0.8f);
            Material archDoorMat = _materials.GetLitMaterial("Diorama_Door", new Color(0.169f, 0.380f, 0.722f), 0.5f);
            Material bushMat = _materials.GetLitMaterial("Diorama_Bush", new Color(0.278f, 0.839f, 0.310f), 0.3f);
            Material grassMat = _materials.GetLitMaterial("Diorama_Grass", new Color(0.525f, 0.839f, 0.227f), 0.2f);
            Material flowerGoldMat = _materials.GetLitMaterial("Diorama_FlowerGold", new Color(1f, 0.824f, 0.157f), 0.35f);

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

            // Bottom Sidewalk & Grass Islands with Flowers flanking the launch queue
            float qHalf = (layout.QueueSpacing * numQueueLanes) * 0.5f + 0.45f;
            float islandWidth = Mathf.Max(2.2f, 10.5f - qHalf);
            float leftCenterX = -qHalf - islandWidth * 0.5f;
            float rightCenterX = qHalf + islandWidth * 0.5f;
            float queueSpanZ = Mathf.Max(4.2f, Mathf.Max(0, layout.MaxQueueDepth - 1) * layout.QueueRowStep + layout.QueueCarLength + 1.8f);
            float islandLength = Mathf.Max(7.4f, queueSpanZ + 1.2f);
            float islandTopZ = layout.QueueTopZ + layout.QueueCarLength * 0.6f + 0.25f;
            float islandZ = islandTopZ - islandLength * 0.5f;

            BuildSidewalkIsland("LeftIsland", leftCenterX, -qHalf - 0.65f, islandZ, islandWidth, islandLength, stoneMat, stoneTrimMat, grassMat, whiteMat, flowerGoldMat);
            BuildSidewalkIsland("RightIsland", rightCenterX, qHalf + 0.65f, islandZ, islandWidth, islandLength, stoneMat, stoneTrimMat, grassMat, whiteMat, flowerGoldMat);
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
            float flowerAnchorX,
            float cz,
            float width,
            float length,
            Material stoneMat,
            Material trimMat,
            Material grassMat,
            Material whiteMat,
            Material goldMat)
        {
            CreateBox($"{islandName}_Trim", new Vector3(cx, 0.05f, cz - 0.06f), new Vector3(width, 0.10f, length), trimMat);
            CreateBox($"{islandName}_Curb", new Vector3(cx, 0.12f, cz), new Vector3(width, 0.10f, length), stoneMat);
            CreateBox($"{islandName}_Grass", new Vector3(cx, 0.18f, cz), new Vector3(Mathf.Max(0.8f, width - 0.36f), 0.06f, length - 0.36f), grassMat);

            for (int f = 0; f < 3; f++)
            {
                float fz = cz + 1.6f - f * 1.4f;
                float fx = flowerAnchorX + (f % 2 == 0 ? 0.15f : -0.15f);
                CreateSphere($"{islandName}_FlowerPetals_{f}", new Vector3(fx, 0.23f, fz), new Vector3(0.22f, 0.08f, 0.22f), whiteMat);
                CreateSphere($"{islandName}_FlowerCore_{f}", new Vector3(fx, 0.26f, fz), new Vector3(0.10f, 0.08f, 0.10f), goldMat);
            }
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
