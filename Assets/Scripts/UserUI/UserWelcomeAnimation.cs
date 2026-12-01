using UnityEngine;
using DG.Tweening;
using TMPro;
using UnityEngine.UI;

public class UserWelcomeAnimation : MonoBehaviour
{
    [Header("UI Elements")]
    public CanvasGroup panelGroup;              // whole panel for fade
    public TextMeshProUGUI titleText;           // "Welcome to Quack Quest!"
    public TextMeshProUGUI subtitleText;        // "Where every quack..."
    public Button startButton;                  // "Lets Get Started"
    public RectTransform duckImage;             // duck mascot

    private void Start()
    {
        PlayIntroAnimation();
    }

    private void PlayIntroAnimation()
    {
        // Reset states
        panelGroup.alpha = 0;
        titleText.transform.localScale = Vector3.zero;
        subtitleText.transform.localPosition -= new Vector3(0, 100, 0);
        startButton.transform.localScale = Vector3.one;
        duckImage.anchoredPosition -= new Vector2(0, 30);

        Sequence seq = DOTween.Sequence();

        // 1. Fade in panel
        seq.Append(panelGroup.DOFade(1, 0.8f));

        // 2. Title bounce
        seq.Append(titleText.transform.DOScale(1f, 0.8f).SetEase(Ease.OutBack));

        // 3. Subtitle slide
        seq.Append(subtitleText.transform.DOLocalMoveY(
            subtitleText.transform.localPosition.y + 100, 0.6f).SetEase(Ease.OutCubic));

        // 4. Button pulse (loop)
        startButton.transform.DOScale(1.1f, 0.6f).SetLoops(-1, LoopType.Yoyo);

        // 5. Duck mascot bobbing (loop)
        duckImage.DOAnchorPosY(duckImage.anchoredPosition.y + 30, 1.2f)
                 .SetEase(Ease.InOutSine)
                 .SetLoops(-1, LoopType.Yoyo);
    }
}
