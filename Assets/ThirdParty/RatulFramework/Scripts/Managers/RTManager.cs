using System;

using DG.Tweening;

using RatulFramework.Utility;

using Sirenix.OdinInspector;

using UnityEngine;

[DefaultExecutionOrder(ConstantManager.RTManagerOrder)]
public class RTManager : MonoBehaviour
{
    public static Action<RTObject> OnAddRTObject;

    public event Action OnGameInitialize;
    public event Action OnGameStart;
    public event Action<bool> OnGameOver;
    public event Action OnPauseGamePlay;
    public event Action OnUnPauseGamePlay;
    public event Action OnReviveGame;
    public event Action OnPlayerInputFinished;
    public event Action OnNoMovePossible;
    public event Action<bool> OnGameOverWarning;
    public event Action<RTGameState> OnChangeGameState;
    public event Action<CustomToggleButton_Type, bool> OnCustomToogleButonChanged;


    [ReadOnly, SerializeField] protected RTGameState currentGameState;
    [ReadOnly, SerializeField] protected GameplayData gameplayData = null;
    [ReadOnly, SerializeField] protected RTTools rtTools;
    [ReadOnly, SerializeField] protected Camera mainCamera;

    protected RTGameState previousState;

    [ReadOnly] public RTAudioManager audioManager => rtTools.audioManager;
    [ReadOnly] public GameplayData GamePlayData => gameplayData;
    [ReadOnly] public RTUIController rtUIController;
    [ReadOnly] public HardLevelVisuals hardLevelVisuals;
    [ReadOnly] public TutorialView tutorialView;
    [ReadOnly] public RTLevelSOHolder rtLevelSOHolder;

    [Title("Base Manager Properties")]
    [SerializeField] protected bool debugModeOn;
    [ShowIf("debugModeOn", true)]
    [SerializeField] protected RTLevelSO debugLevelSO;
    [SerializeField] protected GameConfig gameConfig;
    public RTColorSO centralColorSO;

    Tweener fasterTweenr;
    float currentTimeScale;
    float currentCameraSize;
    float targetCameraSize;

    public virtual void Awake()
    {
        DOTween.ClearCachedTweens();
        OnAddRTObject += InitializeStateToRTObject;
        mainCamera = Camera.main;
        RTTools.Instance.Set_Scene_Manager(ref rtTools, ref gameplayData, ref rtLevelSOHolder);

        LoadLastlevelData();
    }

    private void LoadLastlevelData()
    {
        gameplayData.actualLevelSO = (RTLevelSO)rtLevelSOHolder.levels[GetModedLevelNumber()];
        gameplayData.currentLevelSO = gameplayData.actualLevelSO.ExtractData();
        gameplayData.saveLevelSO = gameplayData.currentLevelSO.ExtractData();

        if (!Application.isMobilePlatform && debugModeOn && debugLevelSO != null)
        {
            gameplayData.actualLevelSO = debugLevelSO;
            gameplayData.currentLevelSO = gameplayData.actualLevelSO.ExtractData();
            gameplayData.saveLevelSO = gameplayData.currentLevelSO;
        }
        else
        {
            if (gameplayData.saveLevelSO != null)
            {
                gameplayData.currentLevelSO = gameplayData.saveLevelSO;
            }
            else
            {
                gameplayData.saveLevelSO = gameplayData.currentLevelSO;
                SaveGame();
            }
        }
    }

    private void OnDisable()
    {
        OnAddRTObject -= InitializeStateToRTObject;
    }

    public virtual void Start()
    {
        currentCameraSize = mainCamera.orthographicSize;
    }

    public virtual void ChangeGameState(RTGameState currentGameState, object param = null)
    {
        switch (currentGameState)
        {
            case RTGameState.NONE:
                break;
            case RTGameState.INITIALIZED:
                GameInitialize();
                break;
            case RTGameState.PLAYING:
                GameStart();
                break;
            case RTGameState.GAMEOVER:
                GameOver((bool)param);
                break;
            case RTGameState.PAUSED:
                PauseGamePlay();
                break;
            case RTGameState.UNPAUSED:
                currentGameState = UnPauseGame(currentGameState);
                break;
        }
        this.currentGameState = currentGameState;
        OnChangeGameState?.Invoke(currentGameState);
    }

    public virtual void GameInitialize()
    {
        OnGameInitialize?.Invoke();
    }

    public virtual void GameStart()
    {
        OnGameStart?.Invoke();
    }

    public virtual void PauseGamePlay()
    {
        previousState = currentGameState;
        OnPauseGamePlay?.Invoke();
    }

    public virtual RTGameState UnPauseGame(RTGameState currentGameState)
    {
        currentGameState = previousState;
        OnUnPauseGamePlay?.Invoke();
        return currentGameState;
    }

    public void InitializeStateToRTObject(RTObject rtObject)
    {
        rtObject.OnGameManagerInitialize(
            this,
            currentGameState,
            mainCamera,
            gameplayData,
            rtTools,
            debugModeOn,
            gameConfig);
    }

    public virtual void ReloadLevel()
    {
        rtTools.sceneManager.ReloadLevel();
    }

    public virtual void GameOver(bool success)
    {
        if (fasterTweenr != null && fasterTweenr.IsPlaying())
        {
            fasterTweenr.Kill();
            fasterTweenr = null;
        }
        Time.timeScale = 1;
        mainCamera.orthographicSize = currentCameraSize;
        if (success)
        {
            gameplayData.IncrementLevel();
            SaveGame();
        }
        OnGameOver?.Invoke(success);
    }

    public virtual void PlayerInputFinished()
    {
        OnPlayerInputFinished?.Invoke();

        currentTimeScale = Time.timeScale;
        currentCameraSize = mainCamera.orthographicSize;
        targetCameraSize = currentCameraSize - 3f;
        fasterTweenr = DOVirtual.Float(currentTimeScale, gameConfig.gameoverSpeedValue, gameConfig.gameoverSpeedTime, (value) =>
        {
            Time.timeScale = value;
        });

        DOVirtual.Float(0, 1, gameConfig.gameoverSpeedTime, (value) =>
        {
            mainCamera.orthographicSize = Mathf.Lerp(currentCameraSize, targetCameraSize, value);
        });
    }

    public void NoMovePossible()
    {
        OnNoMovePossible?.Invoke();
    }

    public virtual void NextLevel()
    {
        ReloadLevel();
    }

    public virtual void SaveGame()
    {
        rtTools.savefileManager.SaveGameData(gameplayData);
    }

    public virtual void GameOverWarningSet(bool waningOn)
    {
        OnGameOverWarning?.Invoke(waningOn);
    }

    public int GetModedLevelNumber()
    {
        return (int)gameplayData.currentLevelNumber % rtLevelSOHolder.levels.Count;
    }
}
