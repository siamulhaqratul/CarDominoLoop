using UnityEngine;

public class CustomToggleButton : RTObject
{
    public CustomToggleButton_Type type;
    public GameObject activeView, deactiveView;

    #region ALL UNITY FUNCTIONS

    // Awake is called before Start
    public override void Awake()
    {
        base.Awake();
    }

    // Start is called before the first frame update
    public override void Start()
    {
        base.Start();

        Initialize();
    }

    #endregion ALL UNITY FUNCTIONS
    //=================================   
    #region ALL OVERRIDING FUNCTIONS


    #endregion ALL OVERRIDING FUNCTIONS
    //=================================
    #region ALL SELF DECLARE FUNCTIONS

    void Initialize()
    {
        bool value = false;
        switch (type)
        {
            case CustomToggleButton_Type.SOUND:
                value = gameplayData.GameSettingData.isSoundEffectOn;
                break;
            case CustomToggleButton_Type.MUSIC:
                value = gameplayData.GameSettingData.isBackgroundMusicOn;
                break;
            case CustomToggleButton_Type.HAPTICS:
                value = gameplayData.GameSettingData.isHapticOn;
                break;
        }
        SetValue(value);
    }

    public void OnButtonPress()
    {
        bool value = false;
        switch (type)
        {
            case CustomToggleButton_Type.SOUND:
                gameplayData.GameSettingData.isSoundEffectOn = !gameplayData.GameSettingData.isSoundEffectOn;
                value = gameplayData.GameSettingData.isSoundEffectOn;
                break;
            case CustomToggleButton_Type.MUSIC:
                gameplayData.GameSettingData.isBackgroundMusicOn = !gameplayData.GameSettingData.isBackgroundMusicOn;
                value = gameplayData.GameSettingData.isBackgroundMusicOn;
                break;
            case CustomToggleButton_Type.HAPTICS:
                gameplayData.GameSettingData.isHapticOn = !gameplayData.GameSettingData.isHapticOn;
                value = gameplayData.GameSettingData.isHapticOn;
                break;
        }
        SaveGame();
        SetValue(value);
    }

    void SetValue(bool value)
    {
        activeView.SetActive(value);
        deactiveView.SetActive(!value);
    }

    #endregion ALL SELF DECLARE FUNCTIONS
}

public enum CustomToggleButton_Type
{
    SOUND,
    MUSIC,
    HAPTICS,
    GRAPHICS,
}