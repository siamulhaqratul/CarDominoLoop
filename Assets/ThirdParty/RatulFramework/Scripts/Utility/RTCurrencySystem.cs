using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CurrencyAnimator))]
public class RTCurrencySystem : RTObject
{
    public Image icon;
    public TMP_Text currencyText;

    protected RTCurrencyData currencyData;

    CurrencyAnimator collector;

    public override void Awake()
    {
        base.Awake();

        rtTools.poolManager.PrePopulateItem(icon.gameObject, 15);
        collector = GetComponent<CurrencyAnimator>();
    }

    public void Reward(RectTransform spawnRect, RectTransform targetRect, Action onComplete = null)
    {
        collector.Play(spawnRect.position, targetRect.position, onComplete);
    }
}
