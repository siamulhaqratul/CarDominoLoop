using CarDominoLoop.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Tests
{
    public class CarVisualTests
    {
        // =========================== CONSTANTS ===========================

        private const string CONFIG_PATH = "Assets/Resources/CarVisualConfig.asset";

        // ========================= PUBLIC METHODS ========================

        [Test]
        public void AnalyzeModel_SplitsBodyAndFourWheels()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CarVisualAssetBuilder.FBX_PATH);
            Assert.IsNotNull(model, "Mini_Car.fbx missing");

            CarModelAnalysis analysis = CarVisualAssetBuilder.AnalyzeModel(model);

            Assert.IsTrue(analysis.IsValid, analysis.Error);
            Assert.AreEqual(9, analysis.IslandCount);
            Assert.AreEqual(1.04f, analysis.ModelSize.x, 0.02f);
            Assert.AreEqual(1.01f, analysis.ModelSize.y, 0.02f);
            Assert.AreEqual(1.31f, analysis.ModelSize.z, 0.02f);
            Assert.AreEqual(0.187f, analysis.WheelRadius, 0.01f);

            Vector3[] wheels = analysis.WheelCenters;
            Assert.Less(wheels[0].x, 0f, "FL should be on the left");
            Assert.Greater(wheels[0].z, 0f, "FL should be at the front");
            Assert.Greater(wheels[1].x, 0f, "FR should be on the right");
            Assert.Less(wheels[2].z, 0f, "RL should be at the rear");
            Assert.Greater(wheels[3].x, 0f, "RR should be on the right");
            Assert.AreEqual(analysis.WheelRadius, wheels[0].y, 0.01f, "Wheel hubs should sit one radius above ground");
        }

        [Test]
        public void AnalyzeModel_WindshieldFacesForward()
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(CarVisualAssetBuilder.FBX_PATH);
            CarModelAnalysis analysis = CarVisualAssetBuilder.AnalyzeModel(model);

            Assert.Greater(analysis.EyesPosition.z, 0f, "Eyes should sit on the front half of the car");
            Assert.Greater(analysis.EyesNormal.z, 0.1f, "Eyes should face forward");
            Assert.Greater(analysis.EyesNormal.y, 0.1f, "Eyes should tilt up toward the camera");
        }

        [Test]
        public void UniformScale_KeepsProportionsAndFitsSlot()
        {
            CarVisualConfigSO config = ScriptableObject.CreateInstance<CarVisualConfigSO>();
            float slotWidth = 1.015f;
            float slotLength = 1.198f;

            float scale = config.GetUniformScale(slotWidth, slotLength);

            Assert.LessOrEqual(config.ModelSize.x * scale, slotWidth + 0.0001f);
            Assert.LessOrEqual(config.ModelSize.z * scale, slotLength + 0.0001f);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void MotionAnimator_SpinsWheelsWithDistanceAndIgnoresTeleport()
        {
            GameObject root = new GameObject("MotionTest");
            Transform wheel = new GameObject("Wheel").transform;
            wheel.SetParent(root.transform, false);
            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);

            CarMotionAnimator motion = root.AddComponent<CarMotionAnimator>();
            SerializedObject so = new SerializedObject(motion);
            so.FindProperty("_bodyPivot").objectReferenceValue = body;
            so.FindProperty("_wheelRearLeft").objectReferenceValue = wheel;
            so.ApplyModifiedPropertiesWithoutUndo();

            const float wheelRadius = 0.2f;
            motion.Initialize(new CarMotionSettings(), wheelRadius);
            motion.Tick(0.016f, false);

            root.transform.position += Vector3.forward * 50f;
            motion.Tick(0.016f, false);
            Assert.AreEqual(0f, Quaternion.Angle(Quaternion.identity, wheel.localRotation), 0.01f, "Teleport must not spin the wheels");

            float distance = 0.1f;
            root.transform.position += Vector3.forward * distance;
            motion.Tick(0.016f, false);
            float expected = distance / wheelRadius * Mathf.Rad2Deg;
            Assert.AreEqual(expected, Quaternion.Angle(Quaternion.identity, wheel.localRotation), 0.5f);

            Object.DestroyImmediate(root);
        }

        [Test]
        public void CarUnit_ResetForReuseClearsContext()
        {
            CarVisualConfigSO config = AssetDatabase.LoadAssetAtPath<CarVisualConfigSO>(CONFIG_PATH);
            Assert.IsNotNull(config, "Run Build Car Visual Assets first");
            Assert.IsNotNull(config.CarPrefab);

            CarUnit unit = Object.Instantiate(config.CarPrefab);
            CarColorPaletteSO palette = ScriptableObject.CreateInstance<CarColorPaletteSO>();
            palette.PopulateDefaultGddPalette();
            unit.Initialize(config, palette, 1);
            unit.SetContext(CarViewContext.Track);
            unit.ConfigureState(5, CarColorType.Red, false, true, false, 1f, 1.2f, 0f, 0f);

            unit.ResetForReuse();

            Assert.AreEqual(CarViewContext.None, unit.Context);
            Assert.AreEqual(-1, unit.CarId);
            Object.DestroyImmediate(unit.gameObject);
            Object.DestroyImmediate(palette);
        }

        [Test]
        public void ConfigAssets_HaveMaterialsEyesAndEffects()
        {
            CarVisualConfigSO config = AssetDatabase.LoadAssetAtPath<CarVisualConfigSO>(CONFIG_PATH);
            Assert.IsNotNull(config);
            foreach (CarColorType color in System.Enum.GetValues(typeof(CarColorType)))
            {
                Assert.IsNotNull(config.GetColorMaterial(color), $"Missing material for {color}");
            }

            Assert.IsNotNull(config.EyesSheet);
            foreach (CarEyeExpression expression in System.Enum.GetValues(typeof(CarEyeExpression)))
            {
                CarEyeClip clip = config.EyesSheet.GetClip(expression);
                Assert.IsNotNull(clip, $"Missing eye clip {expression}");
                Assert.Greater(clip.Frames.Length, 0);
            }

            CarDominoVfxLibrarySO library = AssetDatabase.LoadAssetAtPath<CarDominoVfxLibrarySO>("Assets/Resources/CarDominoVfxLibrary.asset");
            Assert.IsNotNull(library);
            foreach (CarDominoVfxEntry entry in library.Entries)
            {
                Assert.IsNotNull(entry.Prefab, $"Missing VFX prefab for {entry.Type}");
            }
        }
    }
}
