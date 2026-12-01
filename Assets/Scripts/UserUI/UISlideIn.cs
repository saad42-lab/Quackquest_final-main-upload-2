using UnityEngine;
using UnityEngine.UI; // Needed for Image
using TMPro;          // Needed if using TextMeshPro
using DG.Tweening;

public class UISlideIn : MonoBehaviour
{
    [Header("References")]
    public RectTransform duckImage;
    public Image bgImage;               // background (UI Image)
    public TextMeshProUGUI textElement; // or use Text if not TMP

    [Header("Animation Settings")]
    public float slideDuration = 0.6f;
    public float fadeDuration = 0.6f;
    public float delayBetween = 0.3f;
    public float delayBetweenBubble = 0.3f;
    public float delayBetweenText = 0.3f;

    public float offsetX = 800f; // how far off-screen duck starts

    void OnEnable()
    {
        PlayAnimation();
    }

    private void PlayAnimation()
    {
        // Kill any old tweens so they don't stack
        DOTween.Kill(duckImage);
        DOTween.Kill(bgImage);
        DOTween.Kill(textElement);

        // --- Duck Slide ---
        Vector2 duckTarget = duckImage.anchoredPosition;
        duckImage.anchoredPosition = duckTarget + new Vector2(offsetX, 0);
        duckImage.DOAnchorPos(duckTarget, slideDuration).SetEase(Ease.OutBack);

        // --- Background Fade ---
        if (bgImage != null)
        {
            Color bgColor = bgImage.color;
            bgImage.color = new Color(bgColor.r, bgColor.g, bgColor.b, 0);
            bgImage.DOFade(1f, fadeDuration).SetDelay(delayBetweenBubble);
        }

        // --- Text Fade ---
        if (textElement != null)
        {
            Color txtColor = textElement.color;
            textElement.color = new Color(txtColor.r, txtColor.g, txtColor.b, 0);
            textElement.DOFade(1f, fadeDuration).SetDelay(delayBetweenText + 0.2f);
        }
    }
}
