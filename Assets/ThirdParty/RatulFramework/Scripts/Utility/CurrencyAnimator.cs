using System.Collections.Generic;

using DG.Tweening;

using UnityEngine;

using System;

using Random = UnityEngine.Random;

#if ODIN_INSPECTOR
using Sirenix.OdinInspector;
#endif

public class CurrencyAnimator : RTObject
{
    [Header("References")]
    [SerializeField] private RectTransform canvas;
    [SerializeField] private GameObject coinPrefab;

    [Header("General")]
    [SerializeField] private int coinCount = 20;

    [SerializeField]
    private CoinMotionStyle motionStyle = CoinMotionStyle.ExplosionThenCollect;

    [SerializeField] private Ease collectEase = Ease.InQuad;

    [SerializeField] private float delayBetweenCoins = 0.02f;

#if ODIN_INSPECTOR
    [ShowIf(nameof(IsBurstStyle))]
#endif
    [Header("Burst")]
    [SerializeField] private float burstRadius = 180;
    [SerializeField]
    private AnimationCurve burstCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

#if ODIN_INSPECTOR
    [ShowIf(nameof(IsBurstStyle))]
#endif
    [SerializeField] private float burstDuration = 0.35f;

    [Header("Collect")]
    [SerializeField] private float collectDuration = 0.5f;


    [SerializeField]
    private AnimationCurve collectCurve =
        AnimationCurve.EaseInOut(0, 0, 1, 1);

    private readonly List<GameObject> spawnedCoins = new();

#if ODIN_INSPECTOR
    private bool IsBurstStyle =>
        motionStyle == CoinMotionStyle.ExplosionThenCollect;
#endif

    Action onComplete;
    int totalCurrencyCount;
    public void Play(Vector2 startScreenPos, Vector2 targetScreenPos, Action onComplete = null)
    {
        this.onComplete = onComplete;
        totalCurrencyCount = coinCount;
        for (int i = 0; i < coinCount; i++)
        {
            GameObject coin = rtTools.poolManager.Instantiate(coinPrefab, canvas);
            coin.transform.position = startScreenPos;
            coin.gameObject.SetActive(true);

            spawnedCoins.Add(coin);

            AnimateCoin(coin, startScreenPos, targetScreenPos, i, () => { OnCollectionComplete(ref totalCurrencyCount); });
        }
    }

    void OnCollectionComplete(ref int currencyCount)
    {
        currencyCount--;
        if (currencyCount == 0)
            onComplete?.Invoke();
    }

    void AnimateCoin(GameObject coin,
        Vector2 start,
        Vector2 target,
        int index,
        Action completeAction)
    {
        Sequence seq = DOTween.Sequence();


        switch (motionStyle)
        {
            case CoinMotionStyle.ExplosionThenCollect:
                seq.Append(CreateExplosion(coin, start))
                    .SetEase(burstCurve);
                break;
        }

        seq.AppendInterval(index * delayBetweenCoins);
        seq.Append(
            coin.transform.DOMove(target, collectDuration)
                .SetEase(collectCurve)
                .OnComplete(() =>
                {
                    completeAction?.Invoke();
                })
        );

        seq.OnComplete(() =>
        {
            Destroy(coin.gameObject);
        });
    }

    Tween CreateExplosion(GameObject coin, Vector2 start)
    {
        Vector2 end = start +
                      Random.insideUnitCircle * burstRadius;

        return coin.transform.DOMove(end, burstDuration)
            .SetEase(Ease.OutExpo);
    }
}

public enum CoinMotionStyle
{
    ExplosionThenCollect,
}
