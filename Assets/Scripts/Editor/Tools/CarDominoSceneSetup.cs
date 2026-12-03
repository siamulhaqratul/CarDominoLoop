using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CarDominoLoop.Editor
{
    public static class CarDominoSceneSetup
    {
        // =========================== CONSTANTS ===========================

        private const string GAMEPLAY_SCENE_PATH = "Assets/Scenes/Gameplay.unity";
        private const string GAME_CONFIG_PATH = "Assets/Resources/GameConfig.asset";
        private const string RT_COLOR_SO_PATH = "Assets/Resources/RTColorSO.asset";
        private const string CAR_PALETTE_PATH = "Assets/Resources/CarColorPalette.asset";
        private const string UI_ROOT_PREFAB_PATH = "Assets/GameAssets/Prefabs/UI/UI_Root.prefab";
        private const string UI_THEME_PATH = "Assets/Resources/UI/UITheme.asset";

        // ========================= STATIC METHODS ========================

        [MenuItem("RTTools/Car Domino Loop/Setup Gameplay Scene", false, 12)]
        public static void SetupGameplayScene()
        {
            EditorSceneManager.OpenScene(GAMEPLAY_SCENE_PATH, OpenSceneMode.Single);

            RemoveObjectIfExists("Player");
            RemoveObjectIfExists("Enemy");
            RemoveObjectIfExists("Environment");
            RemoveObjectIfExists("RT_Canvas");
            RemoveObjectIfExists("Manager");
            RemoveObjectIfExists("GameplayWorld");
            RemoveObjectIfExists("CarDominoAudioController");
            RemoveObjectIfExists("CarDominoUIManager");

            // Ensure Camera
            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                mainCam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            mainCam.orthographic = false;
            mainCam.fieldOfView = 42f;
            mainCam.transform.position = new Vector3(0f, 22.8f, -6.2f);
            mainCam.transform.LookAt(new Vector3(0f, 0f, -0.55f), Vector3.up);
            mainCam.backgroundColor = new Color(0.11f, 0.13f, 0.25f);
            mainCam.clearFlags = CameraClearFlags.SolidColor;

            // Ensure Directional Light
            Light dirLight = Object.FindObjectOfType<Light>();
            if (dirLight == null)
            {
                GameObject lightObj = new GameObject("Directional Light");
                dirLight = lightObj.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }

            dirLight.transform.rotation = Quaternion.Euler(58f, -25f, 0f);
            dirLight.intensity = 1.15f;
            dirLight.color = new Color(1f, 0.98f, 0.94f);
            dirLight.shadows = LightShadows.Soft;

            // Ensure EventSystem
            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<EventSystem>();
                esObj.AddComponent<StandaloneInputModule>();
            }

            // World views
            GameObject worldRoot = new GameObject("GameplayWorld");
            ConveyorTrackView trackView = CreateChild<ConveyorTrackView>(worldRoot.transform, "ConveyorTrackView");
            ParkingLotView parkingLotView = CreateChild<ParkingLotView>(worldRoot.transform, "ParkingLotView");
            ShutterLaneView shutterView = CreateChild<ShutterLaneView>(worldRoot.transform, "ShutterLaneView");
            LinkRodView linkRodView = CreateChild<LinkRodView>(worldRoot.transform, "LinkRodView");
            VenetianDioramaView dioramaView = CreateChild<VenetianDioramaView>(worldRoot.transform, "VenetianDioramaView");
            CarDominoEffectsView effectsView = CreateChild<CarDominoEffectsView>(worldRoot.transform, "CarDominoEffectsView");

            // Audio controller + Dummy Clips
            GameObject audioObj = new GameObject("CarDominoAudioController");
            CarDominoAudioController audioController = audioObj.AddComponent<CarDominoAudioController>();
            SerializedObject audioSo = new SerializedObject(audioController);
            AssignClip(audioSo, "_singleLaunchClip", "Assets/Resources/Audio/sfx_launch_single.wav");
            AssignClip(audioSo, "_linkedLaunchClip", "Assets/Resources/Audio/sfx_launch_linked.wav");
            AssignClip(audioSo, "_popOutClip", "Assets/Resources/Audio/sfx_pop_out.wav");
            AssignClip(audioSo, "_mysteryRevealClip", "Assets/Resources/Audio/sfx_mystery_reveal.wav");
            AssignClip(audioSo, "_powerupUnlockClip", "Assets/Resources/Audio/sfx_powerup_unlock.wav");
            AssignClip(audioSo, "_carEnterClip", "Assets/Resources/Audio/sfx_car_enter.wav");
            AssignClip(audioSo, "_laneClearClip", "Assets/Resources/Audio/sfx_lane_clear.wav");
            AssignClip(audioSo, "_blockedClip", "Assets/Resources/Audio/sfx_blocked.wav");
            AssignClip(audioSo, "_winClip", "Assets/Resources/Audio/sfx_win.wav");
            AssignClip(audioSo, "_loseClip", "Assets/Resources/Audio/sfx_lose.wav");
            AssignClip(audioSo, "_bgmClip", "Assets/Resources/Audio/bgm_venetian_loop.wav");
            audioSo.ApplyModifiedPropertiesWithoutUndo();

            // UI Manager
            GameObject uiObj = new GameObject("CarDominoUIManager");
            CarDominoUIManager uiManager = uiObj.AddComponent<CarDominoUIManager>();
            SerializedObject uiSo = new SerializedObject(uiManager);
            uiSo.FindProperty("_uiRootPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UIRootView>(UI_ROOT_PREFAB_PATH);
            uiSo.FindProperty("_theme").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UIThemeSO>(UI_THEME_PATH);
            uiSo.ApplyModifiedPropertiesWithoutUndo();

            // Game Manager
            GameObject managerObj = new GameObject("Manager");
            CarDominoGameManager gameManager = managerObj.AddComponent<CarDominoGameManager>();
            SerializedObject gmSo = new SerializedObject(gameManager);
            gmSo.FindProperty("gameConfig").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameConfig>(GAME_CONFIG_PATH);
            gmSo.FindProperty("centralColorSO").objectReferenceValue = AssetDatabase.LoadAssetAtPath<RTColorSO>(RT_COLOR_SO_PATH);
            gmSo.FindProperty("_colorPalette").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CarColorPaletteSO>(CAR_PALETTE_PATH);
            gmSo.FindProperty("_trackView").objectReferenceValue = trackView;
            gmSo.FindProperty("_parkingLotView").objectReferenceValue = parkingLotView;
            gmSo.FindProperty("_shutterView").objectReferenceValue = shutterView;
            gmSo.FindProperty("_linkRodView").objectReferenceValue = linkRodView;
            gmSo.FindProperty("_dioramaView").objectReferenceValue = dioramaView;
            gmSo.FindProperty("_effectsView").objectReferenceValue = effectsView;
            gmSo.FindProperty("_audioController").objectReferenceValue = audioController;
            gmSo.FindProperty("_uiManager").objectReferenceValue = uiManager;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), GAMEPLAY_SCENE_PATH);
            Debug.Log("[CarDominoSceneSetup] Gameplay scene configured and saved.");
        }

        // ========================= PRIVATE METHODS =======================

        private static T CreateChild<T>(Transform parent, string childName) where T : Component
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(parent, false);
            return go.AddComponent<T>();
        }

        private static void AssignClip(SerializedObject so, string propName, string clipPath)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(clipPath);
            if (clip != null)
            {
                so.FindProperty(propName).objectReferenceValue = clip;
            }
        }

        private static void RemoveObjectIfExists(string objName)
        {
            GameObject obj = GameObject.Find(objName);
            if (obj != null)
            {
                Object.DestroyImmediate(obj);
            }
        }
    }
}
