using DG.Tweening;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

public class RTUIPanelAnimator : MonoBehaviour
{
    public RectTransform viewHolder;
    public RectTransform leftHolder;
    public RectTransform rightHolder;
    public RectTransform upHolder;
    public RectTransform downHolder;
    public float transitionTime = ConstantManager.ONE_FORTH_TIME;
    public bool showInitilly = false;

    [Space]
    public bool useBackground;
    [ShowIf("useBackground", true)]
    public Image background;
    [ShowIf("useBackground", true)]
    public Color backgroundTintColor = new Color32(0x35, 0x11, 0x11, 0xFA);


    RectTransform parentCanvas;
    RectTransform ParentCanvas
    {
        get
        {
            if (parentCanvas == null)
            {
                parentCanvas = gameObject.GetComponentInParent<Canvas>().GetComponent<RectTransform>();
            }
            return parentCanvas;
        }
    }
    Color hideColor;

    private void Awake()
    {
        if (background)
        {
            hideColor = backgroundTintColor;
            hideColor.a = 0;
            background.color = backgroundTintColor;
            background.enabled = useBackground;
        }
    }

    void Start()
    {
        Set_Visual(showInitilly, 0);
    }

    public void Set_Visual(bool value, float animationSpeed = -1)
    {
        animationSpeed = animationSpeed == -1 ? transitionTime : animationSpeed;

        showInitilly = value;
        if (showInitilly)
        {
            viewHolder.gameObject.SetActive(true);
            leftHolder.transform.DOLocalMove(Vector2.zero, animationSpeed);
            rightHolder.transform.DOLocalMove(Vector2.zero, animationSpeed);
            upHolder.transform.DOLocalMove(Vector2.zero, animationSpeed);
            downHolder.transform.DOLocalMove(Vector2.zero, animationSpeed);

            if (background)
            {
                if (useBackground)
                {
                    background.enabled = true;
                    background.DOColor(backgroundTintColor, animationSpeed);
                }
                else
                {
                    background.enabled = false;
                }
            }
        }
        else
        {
            leftHolder.transform.DOLocalMove(new Vector2(-ParentCanvas.sizeDelta.x, 0), animationSpeed);
            rightHolder.transform.DOLocalMove(new Vector2(ParentCanvas.sizeDelta.x, 0), animationSpeed);
            upHolder.transform.DOLocalMove(new Vector2(0, ParentCanvas.sizeDelta.y), animationSpeed);
            downHolder.transform.DOLocalMove(new Vector2(0, -ParentCanvas.sizeDelta.y), animationSpeed)
                .OnComplete(() =>
                {
                    viewHolder.gameObject.SetActive(false);
                });

            if (background)
            {
                if (useBackground)
                {
                    background.DOColor(hideColor, animationSpeed).OnComplete(() => { background.enabled = false; });
                }
                else
                {
                    background.enabled = false;
                }
            }
        }
    }

    [Button("Flip View", ButtonHeight = 25), HideInEditorMode]
    public void FlipView()
    {
        Set_Visual(!showInitilly);
    }
}
