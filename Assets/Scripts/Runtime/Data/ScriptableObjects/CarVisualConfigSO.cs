using UnityEngine;

namespace CarDominoLoop
{
    [CreateAssetMenu(fileName = "CarVisualConfig", menuName = "Ratul/Car Domino Loop/Car Visual Config")]
    public class CarVisualConfigSO : ScriptableObject
    {
        // =========================== CONSTANTS ===========================

        private const int COLOR_COUNT = 9;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Prefab & Materials")]
        [SerializeField] private CarUnit _carPrefab;
        [SerializeField] private Material[] _colorMaterials = new Material[COLOR_COUNT];
        [SerializeField] private Material _launchRimMaterial;

        [Header("Model Metrics (written by Build Car Visual Assets)")]
        [SerializeField] private Vector3 _modelSize = new Vector3(1.04f, 1.01f, 1.31f);
        [SerializeField] private float _wheelRadius = 0.187f;
        [SerializeField, Range(0.5f, 1f)] private float _footprintFill = 0.95f;

        [Header("Eyes")]
        [SerializeField] private CarEyesSheetSO _eyesSheet;

        [Header("Motion")]
        [SerializeField] private CarMotionSettings _motion = new CarMotionSettings();

        [Header("Pooling")]
        [SerializeField] private int _prewarmCount = 60;

        // =========================== PROPERTIES ==========================

        public CarUnit CarPrefab => _carPrefab;
        public Material LaunchRimMaterial => _launchRimMaterial;
        public Vector3 ModelSize => _modelSize;
        public float WheelRadius => _wheelRadius;
        public float FootprintFill => _footprintFill;
        public CarEyesSheetSO EyesSheet => _eyesSheet;
        public CarMotionSettings Motion => _motion;
        public int PrewarmCount => _prewarmCount;

        // ========================= PUBLIC METHODS ========================

        public Material GetColorMaterial(CarColorType colorType)
        {
            int index = (int)colorType;
            if (_colorMaterials == null || index < 0 || index >= _colorMaterials.Length)
            {
                return null;
            }

            return _colorMaterials[index];
        }

        public float GetUniformScale(float slotWidth, float slotLength)
        {
            float byWidth = slotWidth * _footprintFill / Mathf.Max(0.01f, _modelSize.x);
            float byLength = slotLength * _footprintFill / Mathf.Max(0.01f, _modelSize.z);
            return Mathf.Min(byWidth, byLength);
        }

        public void SetGeneratedData(CarUnit prefab, Material[] colorMaterials, Material launchRimMaterial, Vector3 modelSize, float wheelRadius, CarEyesSheetSO eyesSheet)
        {
            _carPrefab = prefab;
            _colorMaterials = colorMaterials;
            _launchRimMaterial = launchRimMaterial;
            _modelSize = modelSize;
            _wheelRadius = wheelRadius;
            _eyesSheet = eyesSheet;
        }
    }
}
