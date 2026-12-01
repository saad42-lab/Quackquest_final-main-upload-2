using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public class LoginPanelAnimation : MonoBehaviour
{
    private RectTransform rect;
    private CanvasGroup canvasGroup;

    void Awake()
    {
        rect = GetComponent<RectTransform>();
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
        canvasGroup.alpha = 0; // start hidden
    } 

    void OnEnable()
    {
        // Reset state
        rect.localScale = Vector3.one * 0.7f;
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -200);
        canvasGroup.alpha = 0;

        // Animate in
        Sequence s = DOTween.Sequence();
        s.Append(canvasGroup.DOFade(1, 0.5f));
        s.Join(rect.DOScale(1f, 0.6f).SetEase(Ease.OutBack));
        s.Join(rect.DOAnchorPosY(0, 0.6f).SetEase(Ease.OutCubic));
    }

    public void HidePanel()
    {
        Sequence s = DOTween.Sequence();
        s.Append(canvasGroup.DOFade(0, 0.4f));
        s.Join(rect.DOScale(0.7f, 0.4f).SetEase(Ease.InBack));
        s.Join(rect.DOAnchorPosY(-200, 0.4f).SetEase(Ease.InCubic))
         .OnComplete(() => gameObject.SetActive(false));
    }
}
