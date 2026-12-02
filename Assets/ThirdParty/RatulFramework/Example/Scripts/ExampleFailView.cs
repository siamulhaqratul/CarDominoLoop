using UnityEngine.UI;

public class ExampleFailView : RTObject
{
    public RTPopupController failPopupController;
    public Button retryButton;

    public override void Awake()
    {
        base.Awake();

        retryButton.onClick.AddListener(OnContinueButtonPress);
    }

    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        if (!success)
        {
            this.DelayCall(ConstantManager.DEFAULT_ANIMATION_TIME, () =>
            {
                failPopupController.Show_Popup(null, $"Level {gameplayData.currentLevelNumber + 1}\nWasted", string.Empty, string.Empty);
            });
        }
        else
        {
            failPopupController.Instantly_Hide_Popup();
        }
    }

    public void OnContinueButtonPress()
    {
        if (currentGameState.Equals(RTGameState.NONE)) return;

        rtManager.ChangeGameState(RTGameState.NONE);
        ReloadLevel();
    }
}
