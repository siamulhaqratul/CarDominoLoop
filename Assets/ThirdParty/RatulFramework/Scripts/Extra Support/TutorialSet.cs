using TMPro;
using UnityEngine;

public class TutorialSet : RTObject
{
    public RectTransform tutorialSpeechHolder, hand;
    public TMP_Text tutorialSpeechText;
    public Color maskColor = Color.white;

    [Header("Info to show on Speech Bubble/Board")]
    [TextArea(5, 10)]
    public string bodyText;

    #region ALL UNITY FUNCTIONS

    // Awake is called before Start
    public override void Awake()
    {
        base.Awake();

        //tutorialSpeechHolder.gameObject.SetActive(false);
    }

    // Start is called before the first frame update
    public override void Start()
    {
        base.Start();

        //SetBodyText(bodyText);
    }

    #endregion ALL UNITY FUNCTIONS
    //=================================   
    #region ALL OVERRIDING FUNCTIONS


    #endregion ALL OVERRIDING FUNCTIONS
    //=================================
    #region ALL SELF DECLARE FUNCTIONS

    public void SetBodyText(string speechText)
    {
        tutorialSpeechText.text = speechText;
    }

    public void SetHandPosition(Vector3 screenPosition)
    {
        hand.position = screenPosition;
        tutorialSpeechHolder.gameObject.SetActive(true);
        SetHandVisibility(true);
    }

    public void SetHandVisibility(bool value)
    {
        hand.gameObject.SetActive(value);
    }


    #endregion ALL SELF DECLARE FUNCTIONS
}
