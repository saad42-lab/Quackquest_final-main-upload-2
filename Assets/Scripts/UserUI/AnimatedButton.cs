using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using DG.Tweening;

public enum ButtonAnimationType
{
    PunchScale,
    ScaleBounce,
    Rotate,
    Fade,
    CustomSequence
}

[RequireComponent(typeof(Button))]
public class AnimatedButton : MonoBehaviour
{
    public UnityEvent onClick;
   // public SFX sfx = SFX.Click;
    public ButtonAnimationType animationType = ButtonAnimationType.PunchScale;
   // public bool EnableHaptic = false;

    [Header("Common Settings")]
    public float duration = 0.2f;
    public Ease ease = Ease.OutBack;

    [Header("Punch Settings")]
    public Vector3 punchScale = new Vector3(0.4f, 0.4f, 0.4f);
    public int vibrato = 2;

    [Header("Rotate Settings")]
    public float rotationAmount = 15f;

    [Header("Fade Settings")]
    public CanvasGroup fadeGroup;
    public float fadeTarget = 0.5f;

    [Header("Custom Sequence")]
    public bool customSequenceEnabled = false;

    [HideInInspector] public Button button;
    private Tween currentTween;
    private Sequence customSequence;

    void Awake()
    {
        button = GetComponent<Button>();

        button.onClick.RemoveListener(Animate); // Avoid duplicates in editor
        button.onClick.AddListener(Animate);
    }

    private void Animate()
    {
        if (!button.interactable) return;

        button.interactable = false;

        // if (EnableHaptic)
        //     VibrationManager.Vibrate();

        // Kill any active tweens
        currentTween?.Kill();
        customSequence?.Kill();
        transform.localScale = Vector3.one;

        switch (animationType)
        {
            case ButtonAnimationType.PunchScale:
                currentTween = transform.DOPunchScale(punchScale, duration, vibrato)
                    .SetEase(ease)
                    .SetUpdate(true)
                    .OnComplete(() =>
                    {
                        transform.localScale = Vector3.one;
                        Finish();
                    });
                break;

            case ButtonAnimationType.ScaleBounce:
                currentTween = transform.DOScale(0.9f, duration / 2f).SetEase(Ease.InOutCubic)
                    .SetUpdate(true)
                    .OnComplete(() =>
                        transform.DOScale(1f, duration / 2f)
                        .SetEase(ease)
                        .SetUpdate(true)
                        .OnComplete(Finish));
                break;

            case ButtonAnimationType.Rotate:
                currentTween = transform.DOLocalRotate(new Vector3(0, 0, rotationAmount), duration / 2f, RotateMode.LocalAxisAdd)
                    .SetEase(ease)
                    .SetUpdate(true)
                    .OnComplete(() =>
                        transform.DOLocalRotate(Vector3.zero, duration / 2f)
                        .SetEase(Ease.InBack)
                        .SetUpdate(true)
                        .OnComplete(Finish));
                break;

            case ButtonAnimationType.Fade:
                if (fadeGroup)
                {
                    currentTween = fadeGroup.DOFade(fadeTarget, duration / 2f)
                        .SetUpdate(true)
                        .OnComplete(() =>
                            fadeGroup.DOFade(1f, duration / 2f)
                            .SetUpdate(true)
                            .OnComplete(Finish));
                }
                else
                {
                    Debug.LogWarning("FadeGroup not assigned on AnimatedButton.");
                    Finish();
                }
                break;

            case ButtonAnimationType.CustomSequence:
                if (customSequenceEnabled)
                {
                    customSequence = DOTween.Sequence();
                    customSequence.SetUpdate(true);
                    customSequence.Append(transform.DOScale(1.1f, 0.1f));
                    customSequence.Append(transform.DORotate(new Vector3(0, 0, 10f), 0.1f));
                    customSequence.Append(transform.DOScale(1f, 0.1f));
                    customSequence.Append(transform.DORotate(Vector3.zero, 0.1f));
                    customSequence.OnComplete(Finish);
                }
                else
                {
                    Finish();
                }
                break;

            default:
                Finish();
                break;
        }

        // SoundManager.Instance?.PlaySound(sfx);
        //HapticService.Instance?.LightTap();
    }

    private void Finish()
    {
        button.interactable = true;
        onClick?.Invoke();
    }

    void OnDisable()
    {
        currentTween?.Kill();
        customSequence?.Kill();
        transform.localScale = Vector3.one;
        if (button != null) button.interactable = true;
    }
}
