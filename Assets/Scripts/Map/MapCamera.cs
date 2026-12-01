using System.Collections;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace DashingDuck
{
    [RequireComponent(typeof(Camera))]
    public class MapCamera : MonoBehaviour
    {
        [Header("Zoom Settings")] 
        [Tooltip("How sensitive zoom is to pinch or scroll input")]
        public float ZoomSpeed = 0.15f;

        public float ZoomSmoothness = 8f;

        [Header("Pan / Drag Settings")] 
        public float DragSpeed = 0.015f;
        public float MoveLerpSpeed = 8f;
        public float DesktopDragSpeed = 10f;
        public bool EnableRotation = false;
        public float RotationSpeed = 3f;

        private Camera _camera;
        private Vector3 _startPosition;
        private Vector3 _targetPosition;

        private bool _isPinching = false;
        private float _lastPinchDistance = 0f;
        private bool _isDraggingMouse;
        private Vector3 _dragOrigin;

        // Zoom limits (adjustable from the editor)
        [Header("Zoom Limits")]
        [SerializeField] private float _maxZoomOutDistance = 50f;
        [SerializeField] private float _maxZoomInDistance = 5f;

        private async void Start()
        {
            await UniTask.WaitUntil(() => InputManager.Instance != null);
            _camera = GetComponent<Camera>();
            _startPosition = transform.position;
            _targetPosition = transform.position;

            // Calculate zoom limits only if not set in the inspector
            if (_maxZoomOutDistance == 50f && _maxZoomInDistance == 5f) 
            {
                CalculateZoomLimits();  // Only calculate if values are at defaults
            }

            InputManager.Instance.ZoomChangedEvent += OnZoomChanged;
            InputManager.Instance.ZoomIdleEvent += OnZoomIdle;
        }

        private void CalculateZoomLimits()
        {
            // Get the camera's local forward direction
            Vector3 forward = transform.forward;
            forward.y = 0; // Ignore vertical movement

            // Calculate max zoom out and max zoom in based on camera's initial position
            _maxZoomOutDistance = Vector3.Distance(_startPosition, _startPosition + forward * 50f); // Adjustable
            _maxZoomInDistance = Vector3.Distance(_startPosition, _startPosition - forward * 10f); // Adjustable
        }

        private void Update()
        {
            if (_camera == null) return;

            // Smooth position lerp
            transform.position = Vector3.Lerp(transform.position, _targetPosition, Time.deltaTime * ZoomSmoothness);
        }

        // -------------------------------
        // 📱 TOUCH INPUT (Mobile)
        // -------------------------------
        private void HandleTouchInput()
        {
            // 🟢 One Finger: Drag
            if (Input.touchCount == 1 && !_isPinching)
            {
                Touch t0 = Input.GetTouch(0);

                if (t0.phase == TouchPhase.Moved)
                {
                    // Simple, direct drag movement
                    Vector3 move = GetDragDelta(t0.deltaPosition, DragSpeed);
                    transform.position += move;
                }
            }
            // 🔵 Two Fingers: Pinch Zoom
            else if (Input.touchCount == 2)
            {
                Touch t0 = Input.GetTouch(0);
                Touch t1 = Input.GetTouch(1);

                float currentDist = Vector2.Distance(t0.position, t1.position);

                if (!_isPinching)
                {
                    _isPinching = true;
                    _lastPinchDistance = currentDist;
                }
                else
                {
                    // Simple direct zoom (no smoothness)
                    float delta = currentDist - _lastPinchDistance;
                    ApplyZoom(delta * ZoomSpeed * 0.1f); // Adjust the zoom scale here
                    _lastPinchDistance = currentDist;
                }
            }
            else
            {
                _isPinching = false; // Reset pinch flag when touch ends
            }
        }

        // Apply zoom by moving the camera along its local forward direction
        private void ApplyZoom(float zoomStep)
        {
            // Positive zoomStep = zoom in, negative = zoom out
            Vector3 direction = zoomStep > 0
                ? transform.forward * zoomStep
                : -transform.forward * Mathf.Abs(zoomStep);

            Vector3 proposedPosition = _targetPosition + direction;

            // Clamp the zoom position to the calculated limits
            float distanceFromStart = Vector3.Distance(_startPosition, proposedPosition);

            // Prevent moving beyond zoom limits
            if (distanceFromStart > _maxZoomOutDistance || distanceFromStart < _maxZoomInDistance)
            {
                return; // Prevent moving beyond zoom limits
            }

            _targetPosition = proposedPosition;
        }

        private Vector3 GetDragDelta(Vector2 inputDelta, float dragSpeed)
        {
            Vector3 forward = transform.forward;
            forward.y = 0;
            forward.Normalize();
            Vector3 right = transform.right;
            right.y = 0;
            right.Normalize();
            // Keep drag speed feeling consistent
            return (-inputDelta.y * forward + -inputDelta.x * right) * dragSpeed;
        }

        // -------------------------------
        // 🖱️ MOUSE INPUT (Editor/Desktop)
        // -------------------------------
        private void HandleMouseInput()
        {
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.001f)
            {
                ApplyZoom(scroll * ZoomSpeed * 10f);
            }

            // Left mouse drag pan
            if (Input.GetMouseButtonDown(0))
            {
                _dragOrigin = Input.mousePosition;
                _isDraggingMouse = true;
            }

            if (Input.GetMouseButtonUp(0)) _isDraggingMouse = false;

            if (_isDraggingMouse)
            {
                Vector3 diff = Input.mousePosition - _dragOrigin;
                Vector3 move = GetDragDelta(diff, DesktopDragSpeed * Time.deltaTime);
                _targetPosition += move;
                transform.position += move;
                _dragOrigin = Input.mousePosition;
            }

            if (EnableRotation && Input.GetMouseButton(1))
            {
                float yaw = Input.GetAxis("Mouse X") * RotationSpeed;
                float pitch = -Input.GetAxis("Mouse Y") * RotationSpeed;
                transform.Rotate(Vector3.up, yaw, Space.World);
                transform.Rotate(Vector3.right, pitch, Space.Self);
            }
        }

        // -------------------------------
        // Move-to-Location Coroutine
        // -------------------------------
        public void MoveCameraToLocation(Transform target)
        {
            StopAllCoroutines();
            StartCoroutine(CameraLocationCoroutine(target));
        }

        private IEnumerator CameraLocationCoroutine(Transform target)
        {
            float duration = 0.6f;
            float timer = 0f;
            Vector3 start = transform.position;
            Vector3 end = target.position;

            while (timer < duration)
            {
                float t = Mathf.SmoothStep(0f, 1f, timer / duration);
                _targetPosition = Vector3.Lerp(start, end, t);
                timer += Time.deltaTime;
                yield return null;
            }

            _targetPosition = end;
        }

        // -------------------------------
        // Supabase Input Manager Events
        // -------------------------------
        private void OnZoomChanged(float delta)
        {
            ApplyZoom(delta * ZoomSpeed);
        }

        private void OnZoomIdle()
        {
        }

        private void OnDisable() => Unsubscribe();
        private void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (InputManager.Instance == null) return;
            InputManager.Instance.ZoomChangedEvent -= OnZoomChanged;
            InputManager.Instance.ZoomIdleEvent -= OnZoomIdle;
        }
    }
}