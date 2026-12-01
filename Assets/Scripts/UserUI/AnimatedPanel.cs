using UnityEngine;
using UnityEngine.Events;
using DG.Tweening;

[RequireComponent(typeof(CanvasGroup))]
public class AnimatedPanel : MonoBehaviour
{
    [Header("Events")]
    public UnityEvent onShowComplete;
    public UnityEvent onHideComplete;

    [Header("Targets")]
    private CanvasGroup canvasGroup;
    public CanvasGroup canvasAnimGroup; // Optional override
    public GameObject objectAnim;       // Optional override

    [Header("Animation Settings")]
    public float delayBeforeAnimate = 0f;
    public float fadeDuration = 0.25f;
    public float scaleDuration = 0.3f;
    public Ease fadeEase = Ease.OutSine;
    public Ease scaleEase = Ease.OutBack;
    public Vector3 hiddenScale = new Vector3(0.85f, 0.85f, 1f);
    public bool disableOnClose = true;
    public bool autoAnimateOnEnable = true;

    [Header("Sound")]
    // public SFX sfxOpen = SFX.PanelOpen;
    // public SFX sfxClose = SFX.PanelClose;

    private Tween fadeTween, scaleTween;
    private bool initialized;

    void Awake()
    {
        if (initialized) return;
        initialized = true;

        canvasGroup = GetComponent<CanvasGroup>();
        if (!canvasAnimGroup) canvasAnimGroup = canvasGroup;
        if (!objectAnim) objectAnim = gameObject;

        InitPanelState();
    }

    private void InitPanelState()
    {
        fadeTween?.Kill();
        scaleTween?.Kill();

        canvasAnimGroup.alpha = 0f;
        objectAnim.transform.localScale = hiddenScale;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    void OnEnable()
    {
        if (autoAnimateOnEnable)
            _AnimateIn();
    }

    public void _AnimateIn()
    {
        gameObject.SetActive(true);

        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        fadeTween?.Kill();
        scaleTween?.Kill();

        canvasAnimGroup.alpha = disableOnClose ? 0f : 1f;
        objectAnim.transform.localScale = hiddenScale;

        fadeTween = canvasAnimGroup
            .DOFade(1f, fadeDuration)
            .SetEase(fadeEase)
            .SetDelay(delayBeforeAnimate)
            .SetUpdate(true)
            .SetAutoKill(true);

        scaleTween = objectAnim.transform
            .DOScale(Vector3.one, scaleDuration)
            .SetEase(scaleEase)
            .SetDelay(delayBeforeAnimate)
            .SetUpdate(true)
            .SetAutoKill(true)
            .OnComplete(() =>
            {
                canvasGroup.interactable = true;
                canvasGroup.blocksRaycasts = true;
                onShowComplete?.Invoke();
            });

        // SoundManager.Instance?.PlaySound(sfxOpen);
    }

    public void _AnimateOut()
    {
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;

        fadeTween?.Kill();
        scaleTween?.Kill();

        Vector3 targetScale = disableOnClose ? hiddenScale : Vector3.one;

        fadeTween = canvasAnimGroup
            .DOFade(disableOnClose ? 0f : 1f, fadeDuration)
            .SetEase(fadeEase)
            .SetUpdate(true)
            .SetAutoKill(true);

        scaleTween = objectAnim.transform
            .DOScale(targetScale, scaleDuration)
            .SetEase(Ease.InBack)
            .SetUpdate(true)
            .SetAutoKill(true)
            .OnComplete(() =>
            {
                onHideComplete?.Invoke();
                if (disableOnClose)
                    gameObject.SetActive(false);
            });

        // SoundManager.Instance?.PlaySound(sfxClose);
    }

    public void Toggle()
    {
        if (gameObject.activeSelf && canvasGroup.interactable)
            _AnimateOut();
        else
            _AnimateIn();
    }

    public void InstantClose()
    {
        fadeTween?.Kill();
        scaleTween?.Kill();
        InitPanelState();
        if (disableOnClose)
            gameObject.SetActive(false);
    }
}
