using UnityEngine;

public class TutorialView : RTObject
{
    public Transform tutorialHolder;

    [Space]
    public TutorialSet basicTutorialSet;

    [Space]
    public TutorialSet bufferTraySet;

    [Space]
    public TutorialSet bufferTrayExpandSet;

    [Space]
    public GameObject boosterTurotialShadow;

    [Space]
    public GameObject magnetTutorialHolder;
    public GameObject magnetBooster;

    [Space]
    public GameObject hammerTutorialHolder;
    public GameObject hammerBooster;

    [Space]
    public GameObject dockTutorialHolder;
    public GameObject dockBooster;

    [Space]
    [Header("Nut Match Properties")]
    public GameObject topLevelTextHolder;

    Coroutine bufferTrayCoroutine;

    float distanceCrossed = 3;
    bool isValidScrewTapped = false;
    bool isReadyForNextGuide = false;
    bool showBufferTrayTutorial = false;
    bool nutPuttedToBufferTray = false;
    bool showBufferTrayExpandTutorial = false;
    bool bufferTrayExpanded = false;

    #region ALL UNITY FUNCTIONS

    // Awake is called before Start
    public override void Awake()
    {
        base.Awake();

        rtManager.tutorialView = this;

        basicTutorialSet.gameObject.SetActive(false);
        bufferTraySet.gameObject.SetActive(false);
        bufferTrayExpandSet.gameObject.SetActive(false);

        magnetTutorialHolder.SetActive(false);
    }

    // Start is called before the first frame update
    public override void Start()
    {
        base.Start();
    }

    #endregion ALL UNITY FUNCTIONS
    //=================================   
    #region ALL OVERRIDING FUNCTIONS


    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        gameObject.SetActive(false);
    }

    #endregion ALL OVERRIDING FUNCTIONS
    //=================================
    #region ALL SELF DECLARE FUNCTIONS

    public void StartGameOrTutorial()
    {

    }

    #endregion ALL SELF DECLARE FUNCTIONS
}
