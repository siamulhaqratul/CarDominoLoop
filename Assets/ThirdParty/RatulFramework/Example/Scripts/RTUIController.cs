using UnityEngine;

public class RTUIController : RTObject
{
    public RTUIPanelAnimator preGameplayView;
    public RTUIPanelAnimator gameplayView;
    public RTUIPanelAnimator gameSuccessView;
    public RTUIPanelAnimator gameFailView;
    public RTUIPanelAnimator customView;

    CanvasGroup _canvasGroup;
    float canvasGroupAlpha = 1;
    bool gameFailed = false;

    public override void Awake()
    {
        base.Awake();

        rtManager.rtUIController = this;
        _canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public override void Start()
    {
        base.Start();

        if (debugModeOn)
        {
            Instantiate(Resources.Load<DebugLevelJumper>("DebugLevelJumper"), transform);
        }
    }

    private void Update()
    {
        TryRemovingGameoverUI();
    }

    protected override void OnGameInitializing()
    {
        base.OnGameInitializing();

        //preGameplayView.Set_Visual(true);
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

        gameFailed = !success;
        canvasGroupAlpha = _canvasGroup.alpha;

        preGameplayView.Set_Visual(false);
        gameplayView.Set_Visual(false);
        //customView.Set_Visual(false);
        if (success)
        {
            gameFailView.Set_Visual(false);
            gameSuccessView.Set_Visual(true);
            customView.Set_Visual(false);
        }
        else
        {
            gameSuccessView.Set_Visual(false);
            gameFailView.Set_Visual(true);
        }
    }

    protected override void OnPlayerInputFinished()
    {
        base.OnPlayerInputFinished();

        gameplayView.Set_Visual(false);
        customView.Set_Visual(false);
    }

    private void TryRemovingGameoverUI()
    {
        if (!gameFailed) return;

        if (Input.GetMouseButtonDown(0))
            canvasGroupAlpha = _canvasGroup.alpha;

        if (Input.GetMouseButton(0) && canvasGroupAlpha > 0)
        {
            canvasGroupAlpha = Mathf.Clamp01(Mathf.Lerp(canvasGroupAlpha, 0, 0.15f));
            _canvasGroup.alpha = canvasGroupAlpha;
        }
        else if (canvasGroupAlpha < 1)
        {
            canvasGroupAlpha = Mathf.Clamp01(Mathf.Lerp(canvasGroupAlpha, 1, 0.15f));
            _canvasGroup.alpha = canvasGroupAlpha;
        }
    }

}
