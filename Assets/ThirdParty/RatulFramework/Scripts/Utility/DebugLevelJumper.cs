using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DebugLevelJumper : RTObject
{
    public GameObject levelButtonPrefab;

    public Button debugButton;
    public Button closeButton;
    public Button levelStatsButton;
    public Button nextLevelButton, previousLevelButton;

    public GameObject debugView;
    public Transform contentHolder;

    #region ALL UNITY FUNCTIONS

    // Awake is called before Start
    public override void Awake()
    {
        base.Awake();

        Initialize();
    }

    // Start is called before the first frame update
    public override void Start()
    {
        base.Start();
    }

    #endregion ALL UNITY FUNCTIONS
    //=================================   

    #region ALL OVERRIDING FUNCTIONS


    #endregion ALL OVERRIDING FUNCTIONS
    //=================================

    #region ALL SELF DECLARE FUNCTIONS
    void Initialize()
    {
        debugButton.onClick.RemoveAllListeners();
        debugButton.onClick.AddListener(Show);

        closeButton.onClick.RemoveAllListeners();
        closeButton.onClick.AddListener(Hide);

        nextLevelButton.onClick.RemoveAllListeners();
        nextLevelButton.onClick.AddListener(Load_Next_Level);

        previousLevelButton.onClick.RemoveAllListeners();
        previousLevelButton.onClick.AddListener(Load_Previous_Level);

        levelStatsButton.onClick.RemoveAllListeners();
        levelStatsButton.onClick.AddListener(Load_Level_Stats);

        for (int i = 0; i < rtManager.rtLevelSOHolder.levels.Count; i++)
        {
            GameObject go = Instantiate(levelButtonPrefab, contentHolder);
            go.name = $"{i + 1}";
            go.transform.GetChild(0).GetComponent<TMP_Text>().text = $"{i + 1}";
            go.GetComponent<Button>().onClick.AddListener(() =>
            {
                int index = int.Parse(go.name);
                Load_Now(index - 1);
            });
        }

        debugView.SetActive(false);
    }

    void Load_Level_Stats()
    {
        //LevelStatDisplayPanel.Instance.Appear();
    }

    void Load_Now(int index)
    {
        gameplayData.saveLevelSO = null;
        gameplayData.SetLevelAmountTo(index);
        SaveGame();
#if PUBLISHER_SDK_INSTALLED
        index++;
#endif
        //foxTools.sceneManager.LoadLevel(index + 1);
        rtManager.ReloadLevel();
    }

    private void Load_Previous_Level()
    {
        if (gameplayData.currentLevelNumber == 0)
            return;

        Load_Now(gameplayData.currentLevelNumber - 1);
    }

    private void Load_Next_Level()
    {
        if (gameplayData.currentLevelNumber > rtManager.rtLevelSOHolder.levels.Count - 2)
            return;

        Load_Now(gameplayData.currentLevelNumber + 1);
    }

    void Show()
    {
        rtManager.ChangeGameState(RTGameState.PAUSED);
        debugView.SetActive(true);

    }

    void Hide()
    {
        rtManager.ChangeGameState(RTGameState.UNPAUSED);
        debugView.SetActive(false);
    }


    #endregion ALL SELF DECLARE FUNCTIONS
}
