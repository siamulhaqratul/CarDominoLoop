public class ExampleGameBehaviour : RTObject
{
    ExampleGameManager _exampleGameManager;
    public ExampleGameManager exampleGameManager
    {
        get
        {
            if (_exampleGameManager == null)
                _exampleGameManager = rtManager as ExampleGameManager;
            return _exampleGameManager;
        }
    }

    public override void OnEnable()
    {
        base.OnEnable();

        exampleGameManager.OnBoxCreate += OnBoxCreate;
        exampleGameManager.OnBoxDestroy += OnBoxDestroy;
    }

    public override void OnDisable()
    {
        base.OnDisable();

        exampleGameManager.OnBoxCreate -= OnBoxCreate;
        exampleGameManager.OnBoxDestroy -= OnBoxDestroy;
    }

    public virtual void OnBoxDestroy(ExampleBox box) { }

    public virtual void OnBoxCreate(ExampleBox box) { }
}
