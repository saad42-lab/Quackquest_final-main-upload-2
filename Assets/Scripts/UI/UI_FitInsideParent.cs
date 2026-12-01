using UnityEngine;

namespace DashingDuck.UI
{
    /// <summary>
    /// Shrinks this RectTransform uniformly (never enlarges) so it always fits inside its parent
    /// on any screen size. Layout, spacing and sizes stay the same — only the overall scale changes,
    /// and only when the screen is too small for the original layout.
    /// Used on the Coin Purchase "CoinPacks" grid so no package goes off-screen.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class UI_FitInsideParent : MonoBehaviour
    {
        [Tooltip("Free space kept on the left and right of the screen (canvas units).")]
        [SerializeField] private float horizontalMargin = 24f;

        [Tooltip("Free space kept below this object (canvas units).")]
        [SerializeField] private float bottomMargin = 24f;

        [Tooltip("Also shrink when the content is taller than the space below its top edge.")]
        [SerializeField] private bool fitHeight = true;

        private RectTransform _rt;
        private RectTransform _parent;
        private Vector2 _lastParentSize = new Vector2(-1f, -1f);

        private void Awake()
        {
            _rt = (RectTransform)transform;
            _parent = _rt.parent as RectTransform;
        }

        private void OnEnable()
        {
            _lastParentSize = new Vector2(-1f, -1f);
            Fit();
        }

        private void LateUpdate()
        {
            if (_parent != null && _parent.rect.size != _lastParentSize)
                Fit();
        }

        private void Fit()
        {
            if (_rt == null || _parent == null) return;

            Vector2 parentSize = _parent.rect.size;
            _lastParentSize = parentSize;

            Vector2 size = _rt.rect.size;
            if (size.x <= 0f || size.y <= 0f || parentSize.x <= 0f || parentSize.y <= 0f) return;

            float scale = 1f;

            // width: the whole grid must fit between the screen edges
            float availableWidth = parentSize.x - horizontalMargin * 2f;
            scale = Mathf.Min(scale, availableWidth / size.x);

            if (fitHeight)
            {
                // height: from this object's top edge down to the parent's bottom
                // top edge stays fixed (scaling happens around the pivot), so measure from it
                float myTopInParent = _rt.localPosition.y + _rt.rect.yMax * _rt.localScale.y;
                float availableHeight = (myTopInParent - _parent.rect.yMin) - bottomMargin;
                if (availableHeight > 0f)
                    scale = Mathf.Min(scale, availableHeight / size.y);
            }

            scale = Mathf.Clamp(scale, 0.1f, 1f);
            _rt.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
