public class ExampleBootManager : RTManager
{
    public override void Awake()
    {
        base.Awake();

        float delay = ConstantManager.DEFAULT_ANIMATION_TIME + ConstantManager.ONE_HALF_TIME;
        this.DelayCall(delay, () =>
        {
            rtTools.sceneManager.LoadNextLevel();
        });

    }

}
