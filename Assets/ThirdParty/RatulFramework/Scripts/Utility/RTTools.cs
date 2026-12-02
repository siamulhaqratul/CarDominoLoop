using UnityEngine;

namespace RatulFramework.Utility
{
    [DefaultExecutionOrder(ConstantManager.RTToolOrder)]
    public class RTTools : MonoBehaviour
    {
        public static RTTools Instance;

        public PoolManager poolManager;
        public SavefileManager savefileManager;
        public HotkeyManager hotkeyManager;
        public SceneManager sceneManager;
        public RTAudioManager audioManager;
        public RTFunctionManager rtFunctionManager;
        public RTInputManager rtInputManager;
        public RectTransform screenTopCanvas;

        GameplayData gameplayData;
        RTLevelSOHolder rtLevelSOHolder;

        #region Singleton Pattern
        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            Input.backButtonLeavesApp = true;

            rtLevelSOHolder = Resources.Load<RTLevelSOHolder>(ConstantManager.RTLevelSOHolder);
            LoadGameplayData();
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
        }

        void LoadGameplayData()
        {
            gameplayData = savefileManager.LoadGameData<GameplayData>();
            CheckVersionNumber();
        }

        void CheckVersionNumber()
        {
            if (gameplayData.Version.Equals(string.Empty))
            {
                gameplayData.Version = Application.version;
                savefileManager.SaveGameData(gameplayData);
                return;
            }
            if (gameplayData.Version.Equals(Application.version)) return;

            Debug.LogError("New Version Detected! Please Handle Gameplay Data Migration here if needed!");
            gameplayData.Version = Application.version;
            savefileManager.SaveGameData(gameplayData);
        }

        internal void Set_Scene_Manager(ref RTTools rtTools, ref GameplayData gameplayData, ref RTLevelSOHolder rtLevelSOHolder)
        {
            rtTools = Instance;
            gameplayData = this.gameplayData;
            rtLevelSOHolder = this.rtLevelSOHolder;
            if (hotkeyManager != null) hotkeyManager.OnEnable();
            if (audioManager != null) audioManager.OnEnable();
        }

        #endregion  Singleton Pattern
    }
}
