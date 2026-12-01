using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;
using Mapbox.Unity.Map;
using Mapbox.Utils;

public class MapCamera2 : MonoBehaviour
{
    [Header("Navigation Follow")]

    [SerializeField] private bool navigationMode;

    [SerializeField] private Transform playerMarker;

    [SerializeField] private float followDistance = 15f;

    [SerializeField] private float followHeight = 18f;

    [SerializeField] private float followSmooth = 5f;

    [SerializeField] private float rotationSmooth = 5f;

    [SerializeField]
    private float forwardLookDistance = 10f;

    private float currentYaw;

    [Header("Zoom Settings")]
    [Tooltip("How fast the camera zooms per pinch pixel")]
    public float zoomSpeed = 0.05f;

    [Tooltip("Smoothness of zoom interpolation (higher = snappier)")]
    [Range(1f, 20f)]
    public float zoomSmoothness = 8f;

    [Tooltip("Minimum forward distance the camera can zoom in to")]
    public float minZoomDistance = 2f;

    [Tooltip("Maximum forward distance the camera can zoom out to")]
    public float maxZoomDistance = 50f;

    [Header("Drag Settings")]
    [Tooltip("Speed multiplier for drag panning")]
    public float dragSpeed = 0.02f;

    [Tooltip("Smoothness of drag interpolation (higher = snappier)")]
    [Range(1f, 20f)]
    public float dragSmoothness = 12f;

    // ── zoom state ───────────────────────────────────────────────────
    private float _targetZoomOffset = 0f;
    private float _currentZoomOffset = 0f;

    // ── drag state ───────────────────────────────────────────────────
    private Vector3 _targetPosition;
    private bool _isDragging = false;
    private Vector2 _lastDragPos;

    // ── pinch state ──────────────────────────────────────────────────
    private bool _isPinching = false;
    private float _lastPinchDistance = 0f;
    private int _lastTouchCount = 0;

    private Transform _t;
    private bool _pointerDownOnUI;
    private static readonly List<RaycastResult> _uiHits = new List<RaycastResult>();

    public float CurrentZoomOffset => _currentZoomOffset;

    private Camera _camera;
    private UniversalAdditionalCameraData _cameraData;

    // ── map bounds restriction ───────────────────────────────────────
    [Header("Map Bounds")]
    [Tooltip("ON: map movement stays inside the Abstract Map's area. OFF: unrestricted movement (previous behavior).")]
    public bool enableMapBoundaryRestriction = true;

    [Tooltip("Map whose tile extent limits panning. Found automatically if empty.")]
    [SerializeField] private AbstractMap boundsMap;

    private bool _hasMapBounds;
    private float _boundsMinX, _boundsMaxX, _boundsMinZ, _boundsMaxZ, _boundsGroundY;
    private int _boundsTileCount = -1;
    private float _nextBoundsRefresh;
    private static readonly Vector2[] _viewportSamples =
    {
        new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f),
        new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(1f, 0.5f),
        new Vector2(0.5f, 0.5f)
    };

    // ────────────────────────────────────────────────────────────────
    void Awake()
    {
        _t = transform;
        _targetPosition = _t.position;

        _camera = GetComponent<Camera>();
        if (_camera != null)
        {
            _cameraData = _camera.GetComponent<UniversalAdditionalCameraData>();
        }
    }
    void Update()
    {
        if (navigationMode)
        {
            FollowPlayer();
            return;
        }

        HandleTouchInput();
        HandleMouseInput();
        ApplySmoothing();
    }

    // ================================================================
    //  MOUSE — editor / standalone only
    // ================================================================
    void HandleMouseInput()
    {
#if UNITY_EDITOR || (!UNITY_IOS && !UNITY_ANDROID)
        if (Input.GetMouseButtonDown(0))
        {
            _pointerDownOnUI = IsPointerOverUI(Input.mousePosition);
            if (_pointerDownOnUI)
            {
                _isDragging = false;
            }
            else
            {
                _isDragging = true;
                _lastDragPos = Input.mousePosition;
            }
        }

        if (Input.GetMouseButtonUp(0))
            _pointerDownOnUI = false;

        if (_pointerDownOnUI)
            return;

        // Scroll wheel zoom — skip when the cursor is over a scroller / UI
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.001f && !IsPointerOverUI(Input.mousePosition))
            ApplyZoomDelta(scroll * 500f * zoomSpeed);

        if (_isDragging)
        {
            if (Input.GetMouseButton(0))
            {
                Vector2 delta = (Vector2)Input.mousePosition - _lastDragPos;
                ApplyDragDelta(delta);
                _lastDragPos = Input.mousePosition;
            }
            else
            {
                _isDragging = false;
            }
        }
#endif
    }

    // ================================================================
    //  TOUCH — mobile
    // ================================================================
    void HandleTouchInput()
    {
        int touchCount = Input.touchCount;

        // ── 2+ fingers → PINCH ZOOM ──────────────────────────────────
        if (touchCount >= 2)
        {
            // Kill any active drag the moment a second finger lands
            _isDragging = false;

            Touch t0 = Input.GetTouch(0);
            Touch t1 = Input.GetTouch(1);

            if (IsPointerOverUI(t0.position, t0.fingerId) || IsPointerOverUI(t1.position, t1.fingerId))
            {
                _isPinching = false;
                _pointerDownOnUI = true;
                _lastTouchCount = touchCount;
                return;
            }

            float currentDist = Vector2.Distance(t0.position, t1.position);

            // Re-baseline whenever the second finger was just placed
            // OR we are transitioning from a non-pinch state
            if (t1.phase == TouchPhase.Began || !_isPinching)
            {
                _lastPinchDistance = currentDist;
                _isPinching = true;
                _lastTouchCount = touchCount;
                return; // consume this frame as a baseline frame — zoom starts next frame
            }

            // Both fingers already tracked — safe to compute delta
            float delta = currentDist - _lastPinchDistance;
            ApplyZoomDelta(delta);
            _lastPinchDistance = currentDist;
        }

        // ── 1 finger → DRAG ─────────────────────────────────────────
        else if (touchCount == 1)
        {
            // Coming off a pinch — skip one frame to avoid a position jump
            // from whichever finger lifted last
            if (_isPinching || _lastTouchCount >= 2)
            {
                _isPinching = false;
                _isDragging = false;
                _lastTouchCount = 1;
                return;
            }

            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                _pointerDownOnUI = IsPointerOverUI(touch.position, touch.fingerId);
                if (_pointerDownOnUI)
                {
                    _isDragging = false;
                }
                else
                {
                    _isDragging = true;
                    _lastDragPos = touch.position;
                }
            }
            else if (touch.phase == TouchPhase.Moved && _isDragging && !_pointerDownOnUI)
            {
                Vector2 delta = touch.position - _lastDragPos;
                ApplyDragDelta(delta);
                _lastDragPos = touch.position;
            }
            else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                _isDragging = false;
                _pointerDownOnUI = false;
            }
        }

        // ── 0 fingers → reset touch state (keep mouse drag if still held)
        else
        {
            _isPinching = false;
            if (!Input.GetMouseButton(0))
            {
                _isDragging = false;
                _pointerDownOnUI = false;
            }
        }

        _lastTouchCount = touchCount;
    }

    bool IsPointerOverUI(Vector2 screenPos, int pointerId = -1)
    {
        EventSystem es = EventSystem.current;
        if (es == null)
            return false;

        var eventData = new PointerEventData(es)
        {
            position = screenPos,
            pointerId = pointerId
        };

        _uiHits.Clear();
        es.RaycastAll(eventData, _uiHits);

        for (int i = 0; i < _uiHits.Count; i++)
        {
            if (_uiHits[i].module is GraphicRaycaster && _uiHits[i].gameObject != null)
                return true;
        }

        return false;
    }

    // ================================================================
    //  ZOOM — along local forward axis
    //  +delta = zoom IN  (+forward)
    //  -delta = zoom OUT (-forward)
    // ================================================================
    void ApplyZoomDelta(float delta)
    {
        float proposed = _targetZoomOffset + delta * zoomSpeed;
        _targetZoomOffset = Mathf.Clamp(proposed, -maxZoomDistance, maxZoomDistance);
    }

    // ================================================================
    //  DRAG — pan along local right / up
    // ================================================================
    void ApplyDragDelta(Vector2 screenDelta)
    {
        // Flatten local axes onto world XZ so drag never changes world Y
        Vector3 flatRight = new Vector3(_t.right.x, 0f, _t.right.z).normalized;
        Vector3 flatForward = new Vector3(_t.forward.x, 0f, _t.forward.z).normalized;

        Vector3 worldDelta = (-flatRight * screenDelta.x
                            + -flatForward * screenDelta.y)
                            * dragSpeed;

        _targetPosition += worldDelta;
    }

    // ================================================================
    //  SMOOTHING
    // ================================================================
    void ApplySmoothing()
    {
        float dt = Time.deltaTime;
        float zoomT = 1f - Mathf.Exp(-zoomSmoothness * dt);
        float dragT = 1f - Mathf.Exp(-dragSmoothness * dt);

        // Keep the visible area inside the Abstract Map's tile extent
        ClampTargetToMapBounds();

        // Smooth zoom offset
        _currentZoomOffset = Mathf.Lerp(_currentZoomOffset, _targetZoomOffset, zoomT);

        // Smooth drag base (strip zoom, lerp, reapply)
        Vector3 basePos = _t.position - _t.forward * _currentZoomOffset;
        basePos = Vector3.Lerp(basePos, _targetPosition, dragT);

        _t.position = basePos + _t.forward * _currentZoomOffset;
    }

    // ================================================================
    //  MAP BOUNDS — keep the camera view inside the Abstract Map's area
    // ================================================================

    /// <summary>
    /// Reads the map's current tile extent (the tiles the Abstract Map loads from its
    /// extent options) and converts its lat/lon edges to world space.
    /// </summary>
    bool RefreshMapBounds()
    {
        if (boundsMap == null)
            boundsMap = FindFirstObjectByType<AbstractMap>();
        if (boundsMap == null || boundsMap.MapVisualizer == null)
            return false;

        var tiles = boundsMap.MapVisualizer.ActiveTiles;
        if (tiles == null || tiles.Count == 0)
            return false;

        if (_hasMapBounds && tiles.Count == _boundsTileCount && Time.unscaledTime < _nextBoundsRefresh)
            return true;

        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue, z = 0;
        foreach (var id in tiles.Keys)
        {
            z = id.Z;
            if (id.X < minX) minX = id.X;
            if (id.X > maxX) maxX = id.X;
            if (id.Y < minY) minY = id.Y;
            if (id.Y > maxY) maxY = id.Y;
        }

        try
        {
            // North-west and south-east corners of the tile extent
            Vector3 nw = boundsMap.GeoToWorldPosition(TileCornerToLatLon(minX, minY, z), false);
            Vector3 se = boundsMap.GeoToWorldPosition(TileCornerToLatLon(maxX + 1, maxY + 1, z), false);

            _boundsMinX = Mathf.Min(nw.x, se.x);
            _boundsMaxX = Mathf.Max(nw.x, se.x);
            _boundsMinZ = Mathf.Min(nw.z, se.z);
            _boundsMaxZ = Mathf.Max(nw.z, se.z);
            _boundsGroundY = boundsMap.transform.position.y;
        }
        catch
        {
            return false; // map not ready yet
        }

        _hasMapBounds = _boundsMaxX > _boundsMinX && _boundsMaxZ > _boundsMinZ;
        _boundsTileCount = tiles.Count;
        _nextBoundsRefresh = Time.unscaledTime + 1f;
        return _hasMapBounds;
    }

    static Vector2d TileCornerToLatLon(int x, int y, int z)
    {
        double n = System.Math.Pow(2.0, z);
        double lon = x / n * 360.0 - 180.0;
        double lat = System.Math.Atan(System.Math.Sinh(System.Math.PI * (1.0 - 2.0 * y / n))) * 180.0 / System.Math.PI;
        return new Vector2d(lat, lon);
    }

    /// <summary>
    /// Shifts the drag target so the ground area seen by the camera stays inside the map.
    /// If the view is wider than the map on an axis, the view is centred on that axis.
    /// </summary>
    void ClampTargetToMapBounds()
    {
        if (!enableMapBoundaryRestriction)
            return;

        if (_camera == null || !RefreshMapBounds())
            return;

        Vector3 camPos = _targetPosition + _t.forward * _targetZoomOffset;

        float minX = float.MaxValue, maxX = float.MinValue, minZ = float.MaxValue, maxZ = float.MinValue;
        bool any = false;

        for (int i = 0; i < _viewportSamples.Length; i++)
        {
            Vector3 dir = _camera.ViewportPointToRay(_viewportSamples[i]).direction;
            if (dir.y > -0.05f)
                continue; // ray reaches the horizon, no ground point

            float dist = (_boundsGroundY - camPos.y) / dir.y;
            if (dist <= 0f)
                continue;

            Vector3 p = camPos + dir * dist;
            if (p.x < minX) minX = p.x;
            if (p.x > maxX) maxX = p.x;
            if (p.z < minZ) minZ = p.z;
            if (p.z > maxZ) maxZ = p.z;
            any = true;
        }

        if (!any)
            return;

        float shiftX = AxisShift(minX, maxX, _boundsMinX, _boundsMaxX);
        float shiftZ = AxisShift(minZ, maxZ, _boundsMinZ, _boundsMaxZ);

        if (shiftX != 0f || shiftZ != 0f)
            _targetPosition += new Vector3(shiftX, 0f, shiftZ);
    }

    static float AxisShift(float viewMin, float viewMax, float boundsMin, float boundsMax)
    {
        if (viewMax - viewMin >= boundsMax - boundsMin)
            return (boundsMin + boundsMax) * 0.5f - (viewMin + viewMax) * 0.5f;
        if (viewMin < boundsMin)
            return boundsMin - viewMin;
        if (viewMax > boundsMax)
            return boundsMax - viewMax;
        return 0f;
    }

    // ================================================================
    //  PUBLIC HELPERS
    // ================================================================

    /// <summary>Instantly snap camera to a world position, clearing all offsets.</summary>
    public void SnapTo(Vector3 worldPosition)
    {
        _t.position = worldPosition;
        _targetPosition = worldPosition;
        _currentZoomOffset = 0f;
        _targetZoomOffset = 0f;
    }

    /// <summary>
    /// Moves the camera sideways (same height, angle and zoom) so the given world point
    /// is in the middle of the screen. Map boundary restriction still applies afterwards.
    /// </summary>
    public void CenterOn(Vector3 worldPoint)
    {
        if (_t == null) _t = transform;
        if (_camera == null) _camera = GetComponent<Camera>();

        // where the middle of the screen will look at (ground plane at the point's height)
        Vector3 camPos = _targetPosition + _t.forward * _targetZoomOffset;
        Vector3 dir = _camera != null
            ? _camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)).direction
            : _t.forward;

        Vector3 lookPoint;
        if (dir.y < -0.0001f)
            lookPoint = camPos + dir * ((worldPoint.y - camPos.y) / dir.y);
        else
            lookPoint = new Vector3(camPos.x, worldPoint.y, camPos.z);

        Vector3 delta = new Vector3(worldPoint.x - lookPoint.x, 0f, worldPoint.z - lookPoint.z);

        // jump there right away (no slow pan)
        _targetPosition += delta;
        _t.position += delta;
        _isDragging = false;
        _isPinching = false;
    }

    /// <summary>Programmatically zoom in/out by world units.</summary>
    public void ZoomBy(float worldUnits)
    {
        _targetZoomOffset = Mathf.Clamp(
            _targetZoomOffset + worldUnits,
            -maxZoomDistance, maxZoomDistance
        );
    }
    public void EnableNavigation()
    {
        navigationMode = true;

        _isDragging = false;
        _isPinching = false;
        _pointerDownOnUI = false;

        currentYaw = transform.eulerAngles.y;

        if (_cameraData != null)
            _cameraData.renderPostProcessing = true;
    }

    public void DisableNavigation()
    {
        navigationMode = false;

        if (_cameraData != null)
            _cameraData.renderPostProcessing = false;
    }
    private void FollowPlayer()
    {
        if (playerMarker == null)
            return;

        float targetYaw = playerMarker.eulerAngles.y;

        currentYaw = Mathf.LerpAngle(
            currentYaw,
            targetYaw,
            rotationSmooth * Time.deltaTime);

        Quaternion rotation =
            Quaternion.Euler(45f, currentYaw, 0f);

        Vector3 offset =
            rotation * new Vector3(0, 0, -followDistance);

        Vector3 desiredPosition =
            playerMarker.position
            + playerMarker.forward * forwardLookDistance
            + Vector3.up * followHeight
            + offset;

        transform.position =
            Vector3.Lerp(
                transform.position,
                desiredPosition,
                followSmooth * Time.deltaTime);

        transform.rotation = rotation;
    }
    public void RestoreCamera(Vector3 pos, Quaternion rot)
    {
        navigationMode = false;

        transform.position = pos;
        transform.rotation = rot;

        _targetPosition = pos;

        _isDragging = false;
        _isPinching = false;
        _pointerDownOnUI = false;

        if (_cameraData != null)
            _cameraData.renderPostProcessing = false;
    }
}