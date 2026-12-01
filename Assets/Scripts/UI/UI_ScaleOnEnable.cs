
using DG.Tweening;
using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_ScaleOnEnable : MonoBehaviour
    {
        [Header("Animation Settings")]
        [Tooltip("How long to wait before the animation starts.")]
        public float delay = 0f;

        [Tooltip("How long the scale animation takes.")]
        public float duration = 0.5f;

        [Header("Scale")]
        public Vector3 fromScale = Vector3.zero;
        public Vector3 toScale = Vector3.one;

        [Header("Ease")]
        public Ease easeType = Ease.OutBack;

        private RectTransform rectTransform;
        private Tween scaleTween;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();

            if (rectTransform == null)
            {
                Debug.LogError("UI_ScaleOnEnable requires a RectTransform.");
            }
        }

        // Automatically called when GameObject becomes enabled
        private void OnEnable()
        {
            EnableAnimation();
        }

        // Automatically called when GameObject becomes disabled
        private void OnDisable()
        {
            DisableAnimation();
        }

        // --------------------------------------------------
        // ENABLE ANIMATION
        // --------------------------------------------------

        public void EnableAnimation()
        {
            if (rectTransform == null)
                return;

            // Kill previous tween
            scaleTween?.Kill();

            // Set starting scale
            rectTransform.localScale = fromScale;

            // Play scale animation
            scaleTween = rectTransform
                .DOScale(toScale, duration)
                .SetDelay(delay)
                .SetEase(easeType);
        }

        // --------------------------------------------------
        // DISABLE ANIMATION
        // --------------------------------------------------

        public void DisableAnimation()
        {
            if (rectTransform == null)
                return;

            // Kill current tween
            scaleTween?.Kill();

            // Reset to starting scale
            rectTransform.localScale = fromScale;
        }

        // --------------------------------------------------
        // MANUAL PLAY
        // --------------------------------------------------

        public void PlayAnimation()
        {
            EnableAnimation();
        }

        // --------------------------------------------------
        // MANUAL STOP
        // --------------------------------------------------

        public void StopAnimation()
        {
            DisableAnimation();
        }

        private void OnDestroy()
        {
            scaleTween?.Kill();
        }
    }
}

