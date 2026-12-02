using System;
using System.Collections;

using DG.Tweening;

using Sirenix.OdinInspector;

using TMPro;

using UnityEngine;
using UnityEngine.UI;

public class RTPopupController : RTObject
{
    [SerializeField] Transform viewHolder;
    [SerializeField] Transform popUpBody;
    [SerializeField] GameObject titleBG;
    [SerializeField] TMP_Text titleText, bodyInfoText, buttonText;
    [SerializeField] Image icon;

    [SerializeField] bool showCancelButtonAnimation;
    [SerializeField] Button closeButton;
    [SerializeField] Transform buttonsHolder;

    [Space]
    [SerializeField] bool useBackground;
    [ShowIf("useBackground", true)][SerializeField] Image backgroundImage;
    [ShowIf("useBackground", true)][SerializeField] Color zeroColor = Color.white, viewColor = Color.white;

    Vector3 titleBgPosition = Vector3.zero;

    public override void Awake()
    {
        base.Awake();

        titleBgPosition = titleBG.transform.localPosition;
        if (closeButton)
        {
            closeButton.onClick.AddListener(Instantly_Hide_Popup);
        }
        StartCoroutine(Hide_Popup_Panel(0));
    }

    public void Instantly_Show_Popup()
    {
        StartCoroutine(Show_Center_Panel(0));
    }

    public void Instantly_Hide_Popup()
    {
        StartCoroutine(Hide_Popup_Panel(0));
    }

    public void Show_Popup(Sprite iconSprite, string title, string bodyText, string buttonInfo, Action onTransidionDone = null, Action<bool> onConfirm = null)
    {
        if (currentGameState.Equals(RTGameState.PAUSED)) return;

        rtManager.ChangeGameState(RTGameState.PAUSED);
        gameObject.SetActive(true);

        if (this.icon && iconSprite)
            this.icon.sprite = iconSprite;
        if (!title.Equals(string.Empty) && titleText)
            titleText.text = title;
        if (!bodyText.Equals(string.Empty) && bodyInfoText != null)
            bodyInfoText.text = bodyText;
        if (!buttonInfo.Equals(string.Empty) && buttonText)
            buttonText.text = buttonInfo;

        StartCoroutine(Show_Center_Panel(ConstantManager.ONE_HALF_TIME, onTransidionDone));
    }

    public void Hide_Popup()
    {
        StartCoroutine(Hide_Popup_Panel());
    }

    IEnumerator Hide_Popup_Panel(float duration = ConstantManager.ONE_FORTH_TIME)
    {
        if (backgroundImage) backgroundImage.DOColor(zeroColor, duration);
        popUpBody.DOScale(Vector3.zero, duration).OnComplete(() =>
        {
            viewHolder.gameObject.SetActive(false);
            if (!currentGameState.Equals(RTGameState.PAUSED)) return;
            rtManager.ChangeGameState(RTGameState.UNPAUSED);
        });
        yield return null;
    }

    IEnumerator Show_Center_Panel(float duration = ConstantManager.ONE_HALF_TIME, Action action = null)
    {
        viewHolder.gameObject.SetActive(true);
        if (backgroundImage)
        {
            backgroundImage.color = zeroColor;
            backgroundImage.DOColor(viewColor, duration / 2f);
        }

        popUpBody.localScale = Vector3.one;
        popUpBody.gameObject.SetActive(true);

        if (closeButton && showCancelButtonAnimation)
            closeButton.transform.localScale = Vector3.zero;

        if (icon)
        {
            icon.transform.localScale = Vector3.zero;
            icon.transform.localEulerAngles = new Vector3(0, 0, -45);
        }
        buttonsHolder.transform.localScale = Vector3.zero;


        titleBG.transform.localPosition = titleBgPosition.RTE_ModifyThisVector(0, 50, 0);
        titleBG.transform.DOLocalMove(titleBgPosition, duration / 2f).SetEase(Ease.Linear);
        yield return new WaitForSeconds(0.1f);

        if (icon)
        {
            icon.transform.DOLocalRotate(Vector3.zero, duration).SetEase(Ease.OutBack);
            icon.transform.DOScale(Vector3.one, duration).SetEase(Ease.OutBack);
            yield return new WaitForSeconds(0.1f);
        }
        buttonsHolder.transform.DOScale(Vector3.one, duration).SetEase(Ease.OutBack).OnComplete(() =>
        {
            if (closeButton && showCancelButtonAnimation)
            {
                closeButton.transform.DOScale(Vector3.one, duration).SetEase(Ease.OutBack).OnComplete(() =>
                {
                    action?.Invoke();
                }).SetLink(gameObject);
            }
            else
            {
                action?.Invoke();
            }
        }).SetLink(gameObject);
    }
}
