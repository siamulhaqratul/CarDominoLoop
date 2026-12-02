using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class CarUnit : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float BLINK_CYCLE = 4.2f;
        private const float BLINK_START = 4.06f;
        private const float DEFAULT_CAR_HEIGHT = 0.56f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private int _carId;
        private CarColorType _trueColor;
        private bool _isMystery;
        private bool _showEyes;
        private bool _launchable;
        private float _revealFlash;

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;

        private Transform _visualRoot;
        private Renderer _bodyRenderer;
        private Renderer _roofRenderer;
        private Renderer _chassisRenderer;
        private Renderer _mirrorLeftRenderer;
        private Renderer _mirrorRightRenderer;
        private GameObject _eyesGroup;
        private Transform _leftEyeSclera;
        private Transform _rightEyeSclera;
        private GameObject _glareGroup;
        private GameObject _launchRimObj;
        private TextMeshPro _mysteryText;
        private MaterialPropertyBlock _flashBlock;

        // ========================= PUBLIC METHODS ========================

        public void BuildVisuals(CarColorPaletteSO palette, MaterialFactory materials)
        {
            _palette = palette;
            _materials = materials;
            _flashBlock = new MaterialPropertyBlock();

            if (_visualRoot != null)
            {
                return;
            }

            _visualRoot = new GameObject("VisualRoot").transform;
            _visualRoot.SetParent(transform, false);

            Material tireMat = _materials.GetLitMaterial("Car_Tire", new Color(0.137f, 0.157f, 0.259f), 0.25f);
            Material windshieldMat = _materials.GetLitMaterial("Car_Windshield", new Color(0.12f, 0.15f, 0.27f), 0.85f);
            Material headlightMat = _materials.GetUnlitMaterial("Car_Headlight", new Color(1f, 0.969f, 0.722f));
            Material whiteMat = _materials.GetUnlitMaterial("Car_EyeWhite", Color.white);
            Material pupilMat = _materials.GetUnlitMaterial("Car_EyePupil", new Color(0.094f, 0.106f, 0.18f));
            Material glareMat = _materials.GetTransparentUnlitMaterial("Car_Glare", new Color(0.65f, 0.88f, 1f, 0.35f));
            Material rimMat = _materials.GetUnlitMaterial("Car_LaunchRim", new Color(1f, 1f, 1f, 0.95f));

            // 4 peeking dark rubber tires
            CreateBox("Tire_FL", new Vector3(-0.46f, 0.14f, 0.30f), new Vector3(0.18f, 0.26f, 0.28f), tireMat);
            CreateBox("Tire_FR", new Vector3(0.46f, 0.14f, 0.30f), new Vector3(0.18f, 0.26f, 0.28f), tireMat);
            CreateBox("Tire_RL", new Vector3(-0.46f, 0.14f, -0.30f), new Vector3(0.18f, 0.26f, 0.28f), tireMat);
            CreateBox("Tire_RR", new Vector3(0.46f, 0.14f, -0.30f), new Vector3(0.18f, 0.26f, 0.28f), tireMat);

            // Lower 3D chassis bevel
            _chassisRenderer = CreateBox("Chassis", new Vector3(0f, 0.18f, 0f), new Vector3(0.92f, 0.24f, 1.12f), tireMat);

            // Launchable rim halo under chassis
            Renderer rimRend = CreateBox("LaunchRim", new Vector3(0f, 0.05f, 0f), new Vector3(1.02f, 0.04f, 1.22f), rimMat);
            _launchRimObj = rimRend.gameObject;
            _launchRimObj.SetActive(false);

            // Main chubby car body (1 : 1.18 aspect in X:Z)
            _bodyRenderer = CreateBox("Body", new Vector3(0f, 0.36f, 0f), new Vector3(0.88f, 0.32f, 1.08f), tireMat);

            // Side mirrors
            _mirrorLeftRenderer = CreateBox("Mirror_L", new Vector3(-0.48f, 0.38f, 0.14f), new Vector3(0.12f, 0.09f, 0.12f), tireMat);
            _mirrorRightRenderer = CreateBox("Mirror_R", new Vector3(0.48f, 0.38f, 0.14f), new Vector3(0.12f, 0.09f, 0.12f), tireMat);

            // Candy roof highlight cap
            _roofRenderer = CreateBox("Roof", new Vector3(0f, 0.56f, -0.09f), new Vector3(0.68f, 0.16f, 0.50f), tireMat);

            // Front grille & round headlights (+Z is car forward)
            CreateBox("Grille", new Vector3(0f, 0.24f, 0.54f), new Vector3(0.32f, 0.10f, 0.05f), tireMat);
            CreateSphere("Headlight_L", new Vector3(-0.27f, 0.28f, 0.53f), new Vector3(0.16f, 0.14f, 0.08f), headlightMat);
            CreateSphere("Headlight_R", new Vector3(0.27f, 0.28f, 0.53f), new Vector3(0.16f, 0.14f, 0.08f), headlightMat);

            // Front windshield + rear window
            CreateBox("Windshield", new Vector3(0f, 0.50f, 0.25f), new Vector3(0.68f, 0.14f, 0.30f), windshieldMat);
            CreateBox("RearWindow", new Vector3(0f, 0.49f, -0.40f), new Vector3(0.54f, 0.10f, 0.16f), windshieldMat);

            // Expressive Cartoon Eyes (shown only on front-line & moving cars)
            _eyesGroup = new GameObject("EyesGroup");
            _eyesGroup.transform.SetParent(_visualRoot, false);
            _eyesGroup.transform.localPosition = new Vector3(0f, 0.58f, 0.26f);

            _leftEyeSclera = CreateEyeUnit("Eye_L", new Vector3(-0.15f, 0f, 0f), whiteMat, pupilMat);
            _rightEyeSclera = CreateEyeUnit("Eye_R", new Vector3(0.15f, 0f, 0f), whiteMat, pupilMat);

            // Tinted windshield glare strip (shown when eyes are hidden)
            _glareGroup = new GameObject("GlareGroup");
            _glareGroup.transform.SetParent(_visualRoot, false);
            Renderer glareBar = CreateBox("GlareBar", new Vector3(-0.08f, 0.58f, 0.25f), new Vector3(0.36f, 0.02f, 0.09f), glareMat);
            glareBar.transform.SetParent(_glareGroup.transform, true);

            // Mystery '?' roof badge
            GameObject badgeObj = new GameObject("MysteryBadge");
            badgeObj.transform.SetParent(_visualRoot, false);
            badgeObj.transform.localPosition = new Vector3(0f, 0.68f, -0.09f);
            badgeObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            _mysteryText = badgeObj.AddComponent<TextMeshPro>();
            _mysteryText.text = "?";
            _mysteryText.fontSize = 5.4f;
            _mysteryText.fontStyle = FontStyles.Bold;
            _mysteryText.alignment = TextAlignmentOptions.Center;
            _mysteryText.color = new Color(1f, 0.882f, 0.302f);
            _mysteryText.outlineWidth = 0.24f;
            _mysteryText.outlineColor = new Color32(35, 40, 66, 255);
            _mysteryText.rectTransform.sizeDelta = new Vector2(1.2f, 1.2f);
            _mysteryText.gameObject.SetActive(false);
        }

        public void ConfigureState(
            int carId,
            CarColorType trueColor,
            bool isMystery,
            bool showEyes,
            bool launchable,
            float width,
            float length,
            float revealFlash,
            float time)
        {
            _carId = carId;
            _trueColor = trueColor;
            _isMystery = isMystery;
            _showEyes = showEyes;
            _launchable = launchable;
            _revealFlash = revealFlash;

            transform.localScale = new Vector3(width, DEFAULT_CAR_HEIGHT, length / 1.18f);

            CarColorType visualKey = isMystery ? CarColorType.Mystery : trueColor;
            CarColorSwatch swatch = _palette.GetSwatch(visualKey);

            _bodyRenderer.sharedMaterial = _materials.GetLitMaterial($"Car_Main_{visualKey}", swatch.MainBody, 0.65f);
            _roofRenderer.sharedMaterial = _materials.GetLitMaterial($"Car_Top_{visualKey}", swatch.TopHighlight, 0.78f);
            _chassisRenderer.sharedMaterial = _materials.GetLitMaterial($"Car_Dark_{visualKey}", swatch.DarkChassis, 0.4f);
            _mirrorLeftRenderer.sharedMaterial = _bodyRenderer.sharedMaterial;
            _mirrorRightRenderer.sharedMaterial = _bodyRenderer.sharedMaterial;

            if (_revealFlash > 0.02f)
            {
                _flashBlock.SetColor("_EmissionColor", swatch.TopHighlight * (_revealFlash * 1.6f));
                _bodyRenderer.SetPropertyBlock(_flashBlock);
                _roofRenderer.SetPropertyBlock(_flashBlock);
            }
            else
            {
                _bodyRenderer.SetPropertyBlock(null);
                _roofRenderer.SetPropertyBlock(null);
            }

            _launchRimObj.SetActive(launchable);
            _eyesGroup.SetActive(showEyes);
            _glareGroup.SetActive(!showEyes);
            _mysteryText.gameObject.SetActive(isMystery);

            if (isMystery)
            {
                // Keep '?' upright relative to screen/world Z regardless of car yaw
                _mysteryText.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }

            if (showEyes)
            {
                UpdateBlink(time);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void UpdateBlink(float time)
        {
            float blinkCycle = (time + _carId * 1.37f) % BLINK_CYCLE;
            bool isBlinking = blinkCycle > BLINK_START;
            float zScale = isBlinking ? 0.18f : 1f;

            _leftEyeSclera.localScale = new Vector3(0.16f, 0.04f, 0.18f * zScale);
            _rightEyeSclera.localScale = new Vector3(0.16f, 0.04f, 0.18f * zScale);
        }

        private Transform CreateEyeUnit(string eyeName, Vector3 localPos, Material whiteMat, Material pupilMat)
        {
            Renderer sclera = CreateSphere(eyeName, localPos, new Vector3(0.16f, 0.04f, 0.18f), whiteMat);
            sclera.transform.SetParent(_eyesGroup.transform, false);

            Renderer pupil = CreateSphere("Pupil", new Vector3(0f, 0.35f, 0.08f), new Vector3(0.56f, 0.6f, 0.62f), pupilMat);
            pupil.transform.SetParent(sclera.transform, false);

            Renderer catchlight = CreateSphere("Catchlight", new Vector3(-0.22f, 0.55f, 0.22f), new Vector3(0.24f, 0.3f, 0.24f), whiteMat);
            catchlight.transform.SetParent(sclera.transform, false);

            return sclera.transform;
        }

        private Renderer CreateBox(string partName, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            go.transform.SetParent(_visualRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            return rend;
        }

        private Renderer CreateSphere(string partName, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = partName;
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Destroy(col);
            }

            go.transform.SetParent(_visualRoot, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return rend;
        }
    }
}
