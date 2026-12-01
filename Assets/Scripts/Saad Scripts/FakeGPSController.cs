using UnityEngine;
using Mapbox.Utils;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class FakeGPSController : MonoBehaviour
{
#if UNITY_EDITOR

    [Header("Movement")]
    [SerializeField] private double walkSpeed = 0.00002;
    [SerializeField] private double runSpeed = 0.00008;

    private double startLat;
    private double startLon;

    private GPSManager gps;

    private bool autoWalk = false;

    [SerializeField]
    private double autoWalkSpeed = 0.00002;

    private int currentRouteIndex = 0;

    [SerializeField]
    private Transform playerMarker;

    [SerializeField]
    private float rotationSpeed = 8f;

    static FakeGPSController _instance;

    /// <summary>Editor testing: walk along the current navigation route (same as pressing L).</summary>
    public static void StartAutoWalkForTesting()
    {
        if (_instance == null) _instance = FindFirstObjectByType<FakeGPSController>();
        if (_instance == null || _instance.gps == null || !_instance.gps.UsingTestLocation)
        {
            Debug.Log("[FakeGPS] Auto walk not started (turn on GPSManager 'Use Test Location'). Use W/A/S/D or L.");
            return;
        }
        _instance.StopAllCoroutines();
        _instance.StartCoroutine(_instance.WalkWhenRouteReady());
    }

    // wait for the road route (Mapbox answer) so the duck walks along the roads, not straight through buildings
    private System.Collections.IEnumerator WalkWhenRouteReady()
    {
        autoWalk = false;
        float waited = 0f;
        var nav = TreasureNavigationManager.Instance;
        while (waited < 10f && nav != null && nav.IsNavigating && !nav.HasRoute())
        {
            waited += Time.deltaTime;
            yield return null;
        }

        if (nav == null || !nav.IsNavigating) yield break;

        currentRouteIndex = 0;
        autoWalk = true;
    }

    void Start()
    {
        _instance = this;
        gps = GPSManager.Instance;

        if (gps == null)
        {
            Debug.LogError("GPSManager not found.");
            enabled = false;
            return;
        }

        startLat = gps.TestLatitude;
        startLon = gps.TestLongitude;
    }

    void Update()
    {
        if (gps == null)
            gps = GPSManager.Instance;

        if (gps == null || !gps.UsingTestLocation)
            return;

        double speed = IsShiftHeld()
            ? runSpeed
            : walkSpeed;

        // -------------------
        // WASD Movement
        // -------------------

        if (IsKeyHeld(KeyCode.W))
            gps.TestLatitude += speed;

        if (IsKeyHeld(KeyCode.S))
            gps.TestLatitude -= speed;

        if (IsKeyHeld(KeyCode.D))
            gps.TestLongitude += speed;

        if (IsKeyHeld(KeyCode.A))
            gps.TestLongitude -= speed;

        // -------------------
        // Reset
        // -------------------

        if (WasKeyPressed(KeyCode.R))
        {
            gps.TestLatitude = startLat;
            gps.TestLongitude = startLon;
            Debug.Log("Fake GPS Reset");
        }

        if (WasKeyPressed(KeyCode.L))
        {
            autoWalk = !autoWalk;
            currentRouteIndex = 0;

            var nav = TreasureNavigationManager.Instance;
            Debug.Log(
                $"[FakeGPS] Auto Walk = {autoWalk} | " +
                $"NavNull={nav == null} | " +
                $"HasRoute={nav != null && nav.HasRoute()} | " +
                $"IsNavigating={nav != null && nav.IsNavigating} | " +
                $"Treasure={(nav != null && nav.CurrentTreasure != null ? nav.CurrentTreasure.TreasureName : "null")}");
        }

        if (autoWalk)
        {
            var nav = TreasureNavigationManager.Instance;
            if (nav == null || !nav.IsNavigating)
            {
                autoWalk = false;
                return;
            }

            AutoWalk();
        }
    }

    private void AutoWalk()
    {
        var nav = TreasureNavigationManager.Instance;

        if (nav == null)
            return;

        // Prefer walking along Mapbox route points
        if (nav.HasRoute())
        {
            AutoWalkAlongRoute(nav);
            return;
        }

        // Fallback: walk straight to treasure if route not ready yet
        if (nav.CurrentTreasure != null)
        {
            WalkToward(nav.CurrentTreasure.Latitude, nav.CurrentTreasure.Longitude);
            return;
        }
    }

    private void AutoWalkAlongRoute(TreasureNavigationManager nav)
    {
        var route = nav.CurrentRouteGPS;
        if (route == null || route.Count == 0)
            return;

        if (currentRouteIndex >= route.Count)
            currentRouteIndex = Mathf.Max(0, route.Count - 1);

        Vector2d target = route[currentRouteIndex];

        // Mapbox geometry: x = latitude, y = longitude
        bool reached = WalkToward(target.x, target.y);

        if (reached)
        {
            if (currentRouteIndex < route.Count - 1)
            {
                currentRouteIndex++;
            }
            else
            {
                autoWalk = false;
                Debug.Log("[FakeGPS] Auto Walk finished (end of route)");
            }
        }
    }

    /// <summary>
    /// Moves test GPS toward target lat/lon. Returns true when close enough.
    /// </summary>
    private bool WalkToward(double targetLat, double targetLon)
    {
        double lat = gps.TestLatitude;
        double lon = gps.TestLongitude;

        double dLat = targetLat - lat;
        double dLon = targetLon - lon;

        double distance = System.Math.Sqrt(dLat * dLat + dLon * dLon);

        if (distance < autoWalkSpeed)
            return true;

        dLat /= distance;
        dLon /= distance;

        gps.TestLatitude += dLat * autoWalkSpeed;
        gps.TestLongitude += dLon * autoWalkSpeed;

        var marker = gps.PlayerMarker;
        if (marker != null)
        {
            Vector3 moveDirection = new Vector3((float)dLon, 0f, (float)dLat);
            if (moveDirection.sqrMagnitude > 0.000001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                marker.rotation = Quaternion.Slerp(
                    marker.rotation,
                    targetRotation,
                    rotationSpeed * Time.deltaTime);
            }
        }

        return false;
    }

    private static bool WasKeyPressed(KeyCode key)
    {
        if (Input.GetKeyDown(key))
            return true;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        if (key == KeyCode.L) return Keyboard.current.lKey.wasPressedThisFrame;
        if (key == KeyCode.R) return Keyboard.current.rKey.wasPressedThisFrame;
#endif
        return false;
    }

    private static bool IsKeyHeld(KeyCode key)
    {
        if (Input.GetKey(key))
            return true;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current == null) return false;
        if (key == KeyCode.W) return Keyboard.current.wKey.isPressed;
        if (key == KeyCode.A) return Keyboard.current.aKey.isPressed;
        if (key == KeyCode.S) return Keyboard.current.sKey.isPressed;
        if (key == KeyCode.D) return Keyboard.current.dKey.isPressed;
#endif
        return false;
    }

    private static bool IsShiftHeld()
    {
        if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            return true;

#if ENABLE_INPUT_SYSTEM
        if (Keyboard.current != null &&
            (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed))
            return true;
#endif
        return false;
    }

#endif
}
