using UnityEngine.UI;

public class ExampleMainMenu : RTObject
{
    public Button playButton;

    public override void Awake()
    {
        base.Awake();

        playButton.onClick.AddListener(OnPlayButtonPress);
    }

    private void OnPlayButtonPress()
    {
        rtManager.ChangeGameState(RTGameState.PLAYING);
    }
}
