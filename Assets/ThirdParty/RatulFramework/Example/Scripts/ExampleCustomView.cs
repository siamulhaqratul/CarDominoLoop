using TMPro;

public class ExampleCustomView : RTObject
{
    public TMP_Text levelText;

    public override void Awake()
    {
        base.Awake();

        levelText.text = $"Level {gameplayData.currentLevelNumber + 1}";
    }
}
