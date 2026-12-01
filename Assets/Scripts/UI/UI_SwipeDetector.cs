using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;

namespace DashingDuck.UI
{
    public class UI_SwipeDetector : MonoBehaviour, IDragHandler, IBeginDragHandler, IEndDragHandler
    {
        [SerializeField] private float _swipeThreshold = 50f;
        
        public UnityEvent OnSwipeUp;
        public UnityEvent OnSwipeDown;
        public UnityEvent OnSwipeLeft;
        public UnityEvent OnSwipeRight;

        private Vector2 _dragStartPos;

        public void OnBeginDrag(PointerEventData eventData)
        {
            _dragStartPos = eventData.position;
        }

        public void OnDrag(PointerEventData eventData) { }

        public void OnEndDrag(PointerEventData eventData)
        {
            var delta = eventData.position - _dragStartPos;
            bool isVertical = Mathf.Abs(delta.y) > Mathf.Abs(delta.x);

            if (delta.magnitude < _swipeThreshold) return;

            if (isVertical)
            {
                if (delta.y > 0) OnSwipeUp?.Invoke();
                else OnSwipeDown?.Invoke();
            }
            else
            {
                if (delta.x > 0) OnSwipeRight?.Invoke();
                else OnSwipeLeft?.Invoke();
            }
        }
    }
}