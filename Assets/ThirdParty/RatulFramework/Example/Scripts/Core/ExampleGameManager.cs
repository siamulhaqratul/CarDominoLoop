using System;

using Sirenix.OdinInspector;

public class ExampleGameManager : RTManager
{
    public Action<ExampleBox> OnBoxCreate;
    public Action<ExampleBox> OnBoxDestroy;

    [Title("Game Specific Properties")]
    public RTLevelSO levelSO;

    public override void Awake()
    {
        base.Awake();

        if (rtLevelSOHolder)
        {
            levelSO = gameplayData.currentLevelSO;
        }
    }


    public override void Start()
    {
        base.Start();

        ChangeGameState(RTGameState.INITIALIZED);

    }

    public void CreateBox(ExampleBox box)
    {
        OnBoxCreate?.Invoke(box);
    }

    public void DestroyBox(ExampleBox box)
    {
        OnBoxDestroy?.Invoke(box);
    }
}
