using System;

using UnityEngine;

[Serializable]
public partial class GameplayData
{
    public int currentLevelNumber;

    [SerializeField] protected string version = string.Empty;
    [SerializeField] protected GameSettingData gameSettingData;

    [Newtonsoft.Json.JsonIgnore]
    public RTLevelSO actualLevelSO, currentLevelSO, saveLevelSO;

    public GameSettingData GameSettingData
    {
        get { return gameSettingData; }
        set { gameSettingData = value; }
    }

    partial void PartialConstructor();

    public GameplayData()
    {
        currentLevelNumber = 0;
        gameSettingData = new()
        {
            isSoundEffectOn = true,
            isBackgroundMusicOn = true,
            isHapticOn = true,
        };
        PartialConstructor();
    }

    public string Version
    {
        get { return version; }
        set { version = value; }
    }

    public void IncrementLevel()
    {
        currentLevelNumber++;
    }

    public void SetLevelAmountBy(int amount)
    {
        currentLevelNumber += amount;
    }

    public void SetLevelAmountTo(int amount)
    {
        currentLevelNumber = amount;
    }

}
