using System;
using System.Collections;
using System.Collections.Generic;

using DG.Tweening;

using Sirenix.OdinInspector;

using UnityEngine;
using UnityEngine.UI;

using Random = UnityEngine.Random;

public class RTSuccessView : RTObject
{
    public RTCurrencySystem coinCurrencySystem;
    public RTPopupController successPopupController;
    public Button continueButton;
    public RectTransform currencySpawnPoint;
    public int cointAmount = 100;
    public int visualCount = 10;

    [Title("Firework Properties")]
    public GameObject rtFireworkPrefab;
    public float fireworkGroupGap = 1.75f;
    public float fireworkInnerMinGap = 0.1f;
    public float fireworkInnerMaxGap = 0.25f;
    public float angleFromCamera = -120;
    public List<Color> fireworkColors = new();

    [Title("Title Animator")]
    public List<Transform> titleLetters;
    public Transform bottomTitlePartialHolder;
    public Transform randomPointsHolder;

    public Transform mainHolder;
    public float mainScaleTime = 0.2f;
    public Transform titleUpperHolder;
    public Transform titleBottomHolder;
    public AnimationCurve outBack;
    public float upperTitleTime = 0.15f;
    public float upperLetterGap = 0.05f;
    public float bottomTitleTime = ConstantManager.DEFAULT_ANIMATION_TIME;
    public float bottomTitleScale = 1.5f;
    public float delayBetweenView = ConstantManager.DEFAULT_ANIMATION_TIME * 2;
    public Transform leftCannon, rightCannon;
    public Vector3 cannonScale = new Vector3(1, 1.05f, 1);
    public float cannonUpwardTime = 0.15f, cannonSquizeeTime = 0.1f;
    public float cannonUpwardLength = 1;
    public ParticleSystem topAlwaysConfettie;
    public ParticleSystem leftConfettie, rightConfettie;
    public ParticleSystem leftCannonConfettie, rightCannonConfettie;

    public override void Awake()
    {
        base.Awake();

        mainHolder.gameObject.SetActive(false);
        continueButton.onClick.AddListener(OnContinueButtonPress);
    }

    protected override void OnGameOver(bool success)
    {
        base.OnGameOver(success);

        if (success)
        {
            welDoneHolder.transform.localPosition = welDoneHolder.transform.localPosition.RTE_ModifyThisVector(0, 500, 0);
            StartCoroutine(ShowGameTileAniamtion(() =>
            {
                successPopupController.Show_Popup(null, $"Level {gameplayData.currentLevelNumber}\nCompleted", string.Empty, string.Empty);
                StartCoroutine(ShowContinuesFireworkParticle(10, true, fireworkGroupGap));
                StartCoroutine(ShowCharacterAnimation());
                StartCoroutine(ShowGameWellDoneAnimation());
            }));
        }
        else
        {
            successPopupController.Instantly_Hide_Popup();
        }
    }

    public void OnContinueButtonPress()
    {
        if (currentGameState.Equals(RTGameState.NONE)) return;

        rtManager.ChangeGameState(RTGameState.NONE);
        ReloadLevel();
        //coinCurrencySystem.Reward(currencySpawnPoint, coinCurrencySystem.icon.rectTransform, () => ReloadLevel());
    }

    IEnumerator ShowCharacterAnimation()
    {
        if (charecterAnimator == null) yield break;

        charecterAnimator.localPosition = charecterAnimator.localPosition - charecterAnimator.InverseTransformDirection(charecterAnimator.right) * 200;
        charecterAnimator.localEulerAngles = Vector3.zero.RTE_ModifyThisVector(0, 0, 120);

        yield return new WaitForSeconds(0.15f);
        charecterAnimator.gameObject.SetActive(true);
        charecterAnimator.DOLocalMove(charecterAnimator.localPosition + charecterAnimator.InverseTransformDirection(charecterAnimator.right) * 200, charecterDelay).SetEase(outBack);
        charecterAnimator.DOLocalRotate(Vector3.zero, charecterDelay).SetEase(outBack);
    }

    IEnumerator ShowContinuesFireworkParticle(int count = 5, bool loop = true, float loopGap = 3)
    {
        yield return new WaitForSeconds(ConstantManager.ONE_HALF_TIME);
        do
        {
            Vector3 screenRandomPosition = mainCamera.transform.position + mainCamera.transform.forward.normalized * 100;
            Random.InitState(System.DateTime.Now.Millisecond);
            screenRandomPosition += new Vector3(Random.Range(-20f, 20f), 0, Random.Range(-25f, 25f));
            RTUIFireworkParticle particleSystem = null;
            for (int i = 0; i < count; i++)
            {
                particleSystem = rtTools.poolManager.Instantiate(rtFireworkPrefab, null).GetComponent<RTUIFireworkParticle>();
                particleSystem.transform.position = randomPointsHolder.GetChild(Random.Range(0, randomPointsHolder.childCount)).position;
                particleSystem.transform.eulerAngles = mainCamera.transform.eulerAngles.RTE_ModifyThisVector(angleFromCamera, 0, 0);
                particleSystem.Play(fireworkColors[Random.Range(0, fireworkColors.Count)]);
                yield return new WaitForSeconds(Random.Range(fireworkInnerMinGap, fireworkInnerMaxGap));
            }

            yield return new WaitForSeconds(loopGap);
        }
        while (loop);
    }

    IEnumerator ShowGameTileAniamtion(Action onComplete = null)
    {
        yield return null;

        topAlwaysConfettie.Play();
        mainHolder.gameObject.SetActive(true);
        mainHolder.localScale = Vector3.zero;
        leftCannon.localScale = Vector3.zero;
        rightCannon.localScale = Vector3.zero;
        for (int i = 0; i < titleLetters.Count; i++)
        {
            titleLetters[i].localScale = Vector3.zero;
        }
        titleBottomHolder.localScale = Vector3.zero;

        mainHolder.DOScale(Vector3.one, mainScaleTime).SetEase(Ease.OutBounce);
        yield return new WaitForSeconds(mainScaleTime * 0.95f);

        leftConfettie.Play();
        yield return null;
        rightConfettie.Play();
        float d = mainScaleTime / 2f / titleLetters.Count;
        float gap = upperLetterGap;
        for (int i = 0; i < titleLetters.Count; i++)
        {
            titleLetters[i].DOScale(Vector3.one, d).OnComplete(() =>
            {
                titleLetters[i].transform.DOPunchScale(Vector3.one * bottomTitleScale, upperTitleTime, 1);
            }).SetEase(Ease.Linear);
            yield return new WaitForSeconds(gap);
        }

        leftCannon.position = leftCannon.position - leftCannon.transform.up * cannonUpwardLength;
        leftCannon.localScale = Vector3.one;
        leftCannon.DOMove(leftCannon.position + leftCannon.transform.up * cannonUpwardLength, cannonUpwardTime).OnComplete(() =>
        {
        }).SetEase(Ease.OutBack);
        yield return new WaitForSeconds(0.05f);
        rightCannon.position = rightCannon.position - rightCannon.transform.up * cannonUpwardLength;
        rightCannon.localScale = Vector3.one;
        rightCannon.DOMove(rightCannon.position + rightCannon.transform.up * cannonUpwardLength, cannonUpwardTime).OnComplete(() =>
        {
        }).SetEase(Ease.OutBack);

        //titleBottomHolder.localScale = Vector3.one;
        //bottomTitlePartialHolder.gameObject.SetActive(false);

        bottomTitlePartialHolder.DOPunchScale(Vector3.one * 0.25f, bottomTitleTime, 1);

        leftCannon.DOScale(cannonScale, cannonSquizeeTime).OnComplete(() =>
        {
            leftCannonConfettie.Play();
            leftCannon.DOScale(Vector3.one, cannonSquizeeTime).OnComplete(() =>
            {
            });
        });

        rightCannon.DOScale(cannonScale, cannonSquizeeTime).OnComplete(() =>
        {
            rightCannonConfettie.Play();
            rightCannon.DOScale(Vector3.one, cannonSquizeeTime).OnComplete(() =>
            {
            });
        });


        yield return new WaitForSeconds(delayBetweenView);
        //mainHolder.gameObject.SetActive(false);
        onComplete?.Invoke();
    }

    [Title("Well Done Animator")]
    public Transform welDoneHolder;
    public List<Transform> wellDoneLetters;
    public float gapBetweenLetters = 0.1f;
    public float loopDelay = 6;
    public Transform charecterAnimator;
    public float charecterDelay = 1.5f;

    public float wellDoneHolderTime = 0.4f;
    [Range(0f, 1f)]
    public float gameTitleGoneTime = 0.4f;
    public float gameTitleVanishTime = 0.2f;
    public Ease wellDoneHolerEase = Ease.OutBounce;
    public Vector3 wellDonePunchScale = Vector3.one * 1.25f;
    public float wellDonePunchScaleTime = 0.15f;
    public Vector3 wellDonePunchRotation = new Vector3(0, 0, -25);

    IEnumerator ShowGameWellDoneAnimation(Action onComplete = null)
    {
        WaitForSeconds wellDoneHolderTY = new WaitForSeconds(wellDoneHolderTime);
        WaitForSeconds gapBetweenLettersTY = new WaitForSeconds(gapBetweenLetters);
        WaitForSeconds loopDelayTY = new WaitForSeconds(loopDelay);

        //yield return new WaitForSeconds(ConstantManager.DEFAULT_ANIMATION_TIME);

        mainHolder.DOScale(Vector3.zero, gameTitleVanishTime).SetEase(Ease.InBack);

        DOVirtual.Float(0, 1, wellDoneHolderTime * gameTitleGoneTime, (value) => { }).OnComplete(() =>
        {
            welDoneHolder.transform.DOLocalMoveY(0, wellDoneHolderTime)
                .SetEase(wellDoneHolerEase);
        });
        yield return wellDoneHolderTY;

        while (true)
        {
            for (int i = 0; i < wellDoneLetters.Count; i++)
            {
                wellDoneLetters[i].transform.SetSiblingIndex(wellDoneLetters.Count - 1);
                wellDoneLetters[i].DOPunchScale(Vector3.one, wellDonePunchScaleTime, 1).SetEase(Ease.InOutSine);
                wellDoneLetters[i].DOPunchRotation(wellDonePunchScale, wellDonePunchScaleTime, 1).SetEase(Ease.InOutSine);
                yield return gapBetweenLettersTY;
            }
            yield return loopDelayTY;
        }
    }
}
