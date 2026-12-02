public class ExampleUIController : RTObject
{
    public RTUIPanelAnimator preGameplayView;
    public RTUIPanelAnimator gameplayView;
    public RTUIPanelAnimator gameSuccessView;
    public RTUIPanelAnimator gameFailView;
    public RTUIPanelAnimator customView;

    protected override void OnGameInitializing()
    {
        base.OnGameInitializing();

        preGameplayView.Set_Visual(true);
    }

    protected override void OnGameStart()
    {
        base.OnGameStart();

        preGameplayView.Set_Visual(false);
        gameplayView.Set_Visual(true);
        customView.Set_Visual(true);
    }

    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        gameplayView.Set_Visual(false);
        customView.Set_Visual(false);
        if (success)
        {
            gameFailView.Set_Visual(false);
            gameSuccessView.Set_Visual(true);
        }
        else
        {
            gameSuccessView.Set_Visual(false);
            gameFailView.Set_Visual(true);
        }
    }
}
