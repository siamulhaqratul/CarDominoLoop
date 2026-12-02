using UnityEngine.UI;

public class ExampleGameplayView : RTObject
{
    public Button settingsButton;
    public Button restartButton;

    public override void Awake()
    {
        base.Awake();

        settingsButton.onClick.AddListener(OnSettingsButtonPress);
        restartButton.onClick.AddListener(OnRestartButtonPress);
    }

    public override void Start()
    {
        base.Start();

    }

    private void OnRestartButtonPress()
    {
        ReloadLevel();
    }

    private void OnSettingsButtonPress()
    {

    }
}
