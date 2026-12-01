using System;
using UnityEngine;

namespace DashingDuck
{
    public class InputManager : MonoBehaviour
    {
        public static InputManager Instance { get; private set; }

        public event Action<float> ZoomChangedEvent; // +ve = zoom out, -ve = zoom in
        public event Action ZoomIdleEvent;

        private bool _isZooming;

        private void Awake()
        {
            Instance = this;
        }

        private void Update()
        {
#if UNITY_EDITOR
            HandleMouseZoom();
#else
            HandleTouchZoom();
#endif
        }

        private void HandleMouseZoom()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                _isZooming = true;
                ZoomChangedEvent?.Invoke(-scroll); // invert for natural feel
            }
            else if (_isZooming)
            {
                _isZooming = false;
                ZoomIdleEvent?.Invoke();
            }
        }

        private void HandleTouchZoom()
        {
            if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                Vector2 t0Prev = t0.position - t0.deltaPosition;
                Vector2 t1Prev = t1.position - t1.deltaPosition;

                float prevDist = Vector2.Distance(t0Prev, t1Prev);
                float currDist = Vector2.Distance(t0.position, t1.position);
                float delta = currDist - prevDist;

                if (Mathf.Abs(delta) > 0.01f)
                {
                    _isZooming = true;
                    ZoomChangedEvent?.Invoke(-delta * 0.01f); // scale down the delta
                }
            }
            else if (_isZooming)
            {
                _isZooming = false;
                ZoomIdleEvent?.Invoke();
            }
        }
    }
}
