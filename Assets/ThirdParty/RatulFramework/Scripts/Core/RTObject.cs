using RatulFramework.Utility;

using Sirenix.OdinInspector;

using UnityEngine;

[DefaultExecutionOrder(ConstantManager.RTObject)]
public class RTObject : MonoBehaviour
{
    [ReadOnly, SerializeField] protected RTGameState currentGameState;
    protected RTManager rtManager;
    protected GameplayData gameplayData;
    protected RTTools rtTools;
    protected Camera mainCamera;

    protected bool debugModeOn;

    protected RTAudioManager audioManager => rtTools.audioManager;

    GameConfig _gameConfig;
    protected GameConfig GameConfig
    {
        get
        {
            if (_gameConfig == null)
            {
                _gameConfig = Resources.Load<GameConfig>("GameConfig");
            }
            return _gameConfig;
        }
    }

    public virtual void Awake()
    {
        RTManager.OnAddRTObject?.Invoke(this);

    }

    public virtual void Start()
    {

    }

    public virtual void OnEnable()
    {
        RTManager.OnAddRTObject?.Invoke(this);
        if (rtManager == null) return;

        rtManager.OnGameInitialize += OnGameInitializing;
        rtManager.OnGameStart += OnGameStart;
        rtManager.OnGameOver += OnGameOver;
        rtManager.OnPauseGamePlay += OnPauseGamePlay;
        rtManager.OnUnPauseGamePlay += OnUnPauseGamePlay;
        rtManager.OnChangeGameState += OnChangeGameState;
        rtManager.OnReviveGame += OnReviveGame;
        rtManager.OnPlayerInputFinished += OnPlayerInputFinished;
        rtManager.OnNoMovePossible += OnNoMovePossible;
        rtManager.OnGameOverWarning += OnGameOverWarning;
    }

    public virtual void OnDisable()
    {
        if (rtManager == null) return;

        rtManager.OnGameInitialize -= OnGameInitializing;
        rtManager.OnGameStart -= OnGameStart;
        rtManager.OnGameOver -= OnGameOver;
        rtManager.OnPauseGamePlay -= OnPauseGamePlay;
        rtManager.OnUnPauseGamePlay -= OnUnPauseGamePlay;
        rtManager.OnChangeGameState -= OnChangeGameState;
        rtManager.OnReviveGame -= OnReviveGame;
        rtManager.OnPlayerInputFinished -= OnPlayerInputFinished;
        rtManager.OnNoMovePossible -= OnNoMovePossible;
        rtManager.OnGameOverWarning -= OnGameOverWarning;
    }

    public void OnGameManagerInitialize(
        RTManager rtManager,
        RTGameState currentGameState,
        Camera mainCamera,
        GameplayData gameplayData,
        RTTools rtTools,
        bool debugModeOn,
        GameConfig gameConfig)
    {
        this.rtManager = rtManager;
        this.mainCamera = mainCamera;
        this.gameplayData = gameplayData;
        this.rtTools = rtTools;
        this.debugModeOn = debugModeOn;
        this.currentGameState = currentGameState;
        this._gameConfig = gameConfig;
    }

    protected virtual void OnGameInitializing() { }
    protected virtual void OnGameStart() { }
    protected virtual void OnGameOver(bool success) { }
    protected virtual void OnPauseGamePlay() { }
    protected virtual void OnUnPauseGamePlay() { }
    protected virtual void OnReviveGame() { }
    protected virtual void OnPlayerInputFinished() { }
    protected virtual void OnNoMovePossible() { }
    protected virtual void OnGameOverWarning(bool warningOn) { }

    protected virtual RTColorData GetRTColorData(int colorIndex)
    {
        return rtManager.centralColorSO.GetCentralColorData(colorIndex);
    }

    protected virtual RTColorData GetRTColorData(string colorName)
    {
        return rtManager.centralColorSO.GetCentralColorData(colorName);
    }

    protected virtual void OnChangeGameState(RTGameState currentGameState)
    {
        this.currentGameState = currentGameState;
    }

    protected virtual void ReloadLevel()
    {
        rtManager.ReloadLevel();
    }

    protected virtual void SaveGame()
    {
        rtManager.SaveGame();
    }
}

