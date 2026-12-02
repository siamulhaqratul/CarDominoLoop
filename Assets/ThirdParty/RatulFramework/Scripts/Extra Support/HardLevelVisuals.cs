using System;
using System.Collections;

using DG.Tweening;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

public class HardLevelVisuals : RTObject
{
    public GameObject miniSkullView, fullSkullView;
    public Transform initialPos, activePos, endPos;
    public Image background, bigSkull, miniSkull;
    public TMP_Text hardLevelBigText, hardLevelSmallText;
    public Color zeroColor, viewColor;


    #region ALL UNITY FUNCTIONS

    // Awake is called before Start
    public override void Awake()
    {
        base.Awake();

        miniSkullView.SetActive(false);
        fullSkullView.SetActive(false);

        rtManager.hardLevelVisuals = this;
    }

    // Start is called before the first frame update
    public override void Start()
    {
        base.Start();
        string pascalCase = string.Empty;
        switch (gameplayData.actualLevelSO.difficulty_Type)
        {
            case RTLevelDifficulty.EASY:
            case RTLevelDifficulty.MEDIUM:
                break;
            case RTLevelDifficulty.HARD:

                pascalCase = $"{gameplayData.currentLevelSO.difficulty_Type.ToString().Replace("_", " ")} Level";
                pascalCase = pascalCase.RTE_GetPascalCase();
                hardLevelBigText.text = hardLevelSmallText.text = pascalCase;
                break;
            case RTLevelDifficulty.SUPER_HARD:
            case RTLevelDifficulty.NIGHTMARE:
                pascalCase = $"{gameplayData.currentLevelSO.difficulty_Type.ToString().Replace("_", " ")}";
                pascalCase = pascalCase.RTE_GetPascalCase();
                hardLevelBigText.text = hardLevelSmallText.text = pascalCase;
                break;
        }
    }

    #endregion ALL UNITY FUNCTIONS
    //=================================   
    #region ALL OVERRIDING FUNCTIONS

    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        miniSkullView.SetActive(false);
    }

    #endregion ALL OVERRIDING FUNCTIONS
    //=================================
    #region ALL SELF DECLARE FUNCTIONS

    public void Show_Hard_Level_Alarm(Action action = null)
    {
        StartCoroutine(Show_Alarm(action));
    }

    IEnumerator Show_Alarm(Action action = null)
    {
        fullSkullView.SetActive(true);
        bigSkull.transform.localScale = Vector3.zero;
        background.color = zeroColor;
        hardLevelBigText.transform.position = initialPos.position;

        background.DOColor(viewColor, ConstantManager.ONE_FORTH_TIME);
        bigSkull.transform.DOScale(Vector3.one, ConstantManager.ONE_FORTH_TIME);
        hardLevelBigText.transform.DOMove(activePos.position, ConstantManager.ONE_FORTH_TIME);
        yield return new WaitForSeconds(ConstantManager.ONE_FORTH_TIME);

        hardLevelBigText.rectTransform.DOSizeDelta(Vector3.zero, ConstantManager.ONE_FORTH_TIME);
        hardLevelBigText.rectTransform.DOMove(bigSkull.rectTransform.position, ConstantManager.ONE_FORTH_TIME).SetEase(Ease.InBack)
            .OnComplete(() =>
            {
                hardLevelBigText.gameObject.SetActive(false);
                bigSkull.transform.DOPunchScale(new Vector3(-0.2f, 0.4f, 0f), ConstantManager.ONE_FORTH_TIME, 5)
                .OnComplete(() =>
                {
                    background.DOColor(zeroColor, ConstantManager.ONE_HALF_TIME + ConstantManager.ONE_FORTH_TIME);

                    SkullUITransition(action);
                });
            });
    }

    void SkullUITransition(Action action)
    {
        float time = ConstantManager.ONE_HALF_TIME;
        bigSkull.transform.DOScale(Vector3.one, time).SetEase(Ease.InBack);
        bigSkull.transform.DOMove(miniSkull.transform.position, time).SetEase(Ease.InBack);
        bigSkull.rectTransform.DOSizeDelta(miniSkull.rectTransform.sizeDelta, time).OnComplete(() =>
        {
            action?.Invoke();
            fullSkullView.SetActive(false);
            miniSkullView.SetActive(true);
        });
    }

    #endregion ALL SELF DECLARE FUNCTIONS
}
