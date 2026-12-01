using UnityEngine;
using Mapbox.Directions;
using Mapbox.Unity;
using Mapbox.Unity.Map;
using Mapbox.Unity.Utilities;
using Mapbox.Unity.MeshGeneration.Data;
using Mapbox.Utils;
using DashingDuck;
using DashingDuck.UI;
using System.Collections;
using TMPro;

public class TreasureNavigationManager : MonoBehaviour
{
    public static TreasureNavigationManager Instance;

    [SerializeField] private AbstractMap map;

    private Directions directions;

    private LineRenderer line;

    private List<Vector3> currentRoute = new List<Vector3>();

    private List<Vector2d> currentRouteGPS = new List<Vector2d>();

    public List<Vector2d> CurrentRouteGPS => currentRouteGPS;

    private TreasureInfo currentTreasure;

    private bool isNavigating;

    private Coroutine navigationCoroutine;

    private Vector2d lastRoutePosition;

    [SerializeField]
    private double rerouteDistance = 10; // meters

    [SerializeField]
    private float arrivalDistance = 20f;

    public MapCamera2 mapCamera;

    [SerializeField] private GameObject stopNavigationBtn;
    [SerializeField] private GameObject distanceTextParent;
    [SerializeField] private GameObject etaTextParent;
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text etaText;

    [SerializeField] private GameObject destinationMarkerPrefab;

    [Tooltip("World scale for destination pin on the Mapbox map.")]
    [SerializeField] private float destinationMarkerScale = 0.022f;

    [SerializeField] private float destinationMarkerHeightOffset = 0.02f;

    private GameObject currentMarker;

    [SerializeField]
    private float offRouteDistance = 25f;

    private UI_TreasureHuntInfo currentTreasureUI;

    // meters the user really walked during this navigation (landmark distance for the leaderboard)
    private double walkedMeters;
    private Vector2d lastWalkGPS;

    // Distance tracking for leaderboard (meters covered to claim)
    private Vector2d navigationStartGPS;
    private double initialRouteDistanceMeters;
    private bool hasInitialRouteDistance;
    private int routeRetryCount; // Mapbox sometimes fails once: ask again before drawing a straight line
    private string pendingClaimTreasureId;

    //Save Camera Pos and Rotation
    private Vector3 savedCameraPosition;
    private Quaternion savedCameraRotation;
    private float savedZoomOffset;
    private void Awake()
    {
        Instance = this;

        directions = MapboxAccess.Instance.Directions;

        line = GetComponent<LineRenderer>();

        if (line == null)
            line = gameObject.AddComponent<LineRenderer>();

        line.startWidth = 0.20f;
        line.endWidth = 0.20f;
        line.useWorldSpace = true;

        // historic trail: gold line of the path the user has walked
        TrailPathRenderer.Ensure(map);

        //saad
     /*   var routeColor = new Color(0.82f, 0.66f, 0.32f, 1f);
        line.startColor = routeColor;
        line.endColor = routeColor;
        line.colorGradient = MakeSolidGradient(routeColor);

        if (line.material != null)
        {
            line.material.color = routeColor;
            if (line.material.HasProperty("_BaseColor"))
                line.material.SetColor("_BaseColor", routeColor);
            if (line.material.HasProperty("_Color"))
                line.material.SetColor("_Color", routeColor);
            if (line.material.HasProperty("_EmissionColor"))
            {
                var glowColor = routeColor * 4.0f;
                glowColor.a = 1f;
                line.material.EnableKeyword("_EMISSION");
                line.material.SetColor("_EmissionColor", glowColor);
                line.material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }*/
    }

    static Gradient MakeSolidGradient(Color color)
    {
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return gradient;
    }

    void Update()
    {
        if (!isNavigating)
            return;

        TrackWalkedDistance();
        DrawRemainingRoute();
        UpdateRemainingDistanceUI();
    }

    public void StartNavigation(TreasureInfo treasure, UI_TreasureHuntInfo ui)
    {
        // some saved coins have lat/lon swapped -> fix so the route, pin and arrival all use the right place
        if (treasure != null)
        {
            var fixedLatLon = TargetLatLon(treasure);
            treasure.Latitude = fixedLatLon.x;
            treasure.Longitude = fixedLatLon.y;
        }

        currentTreasureUI = ui;

        // Save current camera transform
        savedCameraPosition = Camera.main.transform.position;
        savedCameraRotation = Camera.main.transform.rotation;
       // savedZoomOffset = mapCamera.CurrentZoomOffset;

        if (isNavigating)
        {
            currentTreasure = treasure;
            // Switch focus to the new target treasure only
            if (CitySimulatorUIManager.Instance != null && treasure != null)
                CitySimulatorUIManager.Instance.SetTreasureFocusForNavigation(treasure.TreasureID);
            return;
        }

        currentTreasure = treasure;

        navigationStartGPS = new Vector2d(
            GPSManager.Instance.CurrentLatitude,
            GPSManager.Instance.CurrentLongitude);

        lastRoutePosition = navigationStartGPS;

        walkedMeters = 0;
        lastWalkGPS = navigationStartGPS;

        pendingClaimTreasureId = treasure != null ? treasure.TreasureID : null;
        initialRouteDistanceMeters = 0;
        hasInitialRouteDistance = false;
        routeRetryCount = 0;

        // Live tracking: hide all other treasures until arrive/stop
        if (CitySimulatorUIManager.Instance != null && treasure != null)
            CitySimulatorUIManager.Instance.SetTreasureFocusForNavigation(treasure.TreasureID);

        SpawnDestinationMarker(currentTreasure);

       //saad distanceTextParent.SetActive(true);
        stopNavigationBtn.SetActive(true);

        // First route immediately
        RequestRoute(currentTreasure);

        // Camera goes to navigation view BEFORE the routine starts: if the user is already at the coin
        // (2nd coin at the same place) the routine arrives at once and restores the map view,
        // so turning navigation on after it would leave the camera stuck in navigation view.
        mapCamera.EnableNavigation();

        navigationCoroutine = StartCoroutine(NavigationRoutine());
    }

    /// <summary>
    /// Returns meters covered for this treasure claim (Mapbox walking route, else straight-line),
    /// then clears pending navigation distance so it is only used once.
    /// </summary>
    public double GetAndClearClaimDistance(string treasureId)
    {
        if (string.IsNullOrEmpty(treasureId) ||
            string.IsNullOrEmpty(pendingClaimTreasureId) ||
            pendingClaimTreasureId != treasureId)
        {
            return 0;
        }

        double distance = initialRouteDistanceMeters;

        if (distance <= 0 && currentTreasure != null)
        {
            distance = DistanceInMeters(
                navigationStartGPS.x,
                navigationStartGPS.y,
                currentTreasure.Latitude,
                currentTreasure.Longitude);
        }

        pendingClaimTreasureId = null;
        hasInitialRouteDistance = false;
        initialRouteDistanceMeters = 0;

        return distance;
    }
    private void SpawnDestinationMarker(TreasureInfo treasure)
    {
        if (currentMarker != null)
            Destroy(currentMarker);

        Vector3 worldPos =
            map.GeoToWorldPosition(
                new Vector2d(
                    treasure.Latitude,
                    treasure.Longitude),
                true);

        worldPos.y += destinationMarkerHeightOffset;

        currentMarker =
            Instantiate(
                destinationMarkerPrefab,
                worldPos,
                Quaternion.identity);

        currentMarker.transform.localScale =
            Vector3.one * destinationMarkerScale;

        // Billboard so pin always faces camera during navigation
        if (currentMarker.GetComponent<DestinationPinMarker>() == null)
            currentMarker.AddComponent<DestinationPinMarker>();
    }
    private void HandleResponse(DirectionsResponse response)
    {
        if (!isNavigating)
            return;

        if (response == null)
        {
            Debug.LogError("Response NULL");
            return;
        }

        if (response.Routes == null || response.Routes.Count == 0)
        {
            // a road route is already on screen (re-route failed) -> keep it
            if (HasRoute() && currentRouteGPS.Count > 2)
                return;

            if (routeRetryCount < 3 && currentTreasure != null)
            {
                routeRetryCount++;
                Debug.LogWarning($"[Nav] No route yet (Mapbox code: '{response.Code}'), asking again ({routeRetryCount}/3)...");
                StartCoroutine(RetryRouteAfter(1f));
                return;
            }

            Debug.LogError($"No Route Found (Mapbox code: '{response.Code}') -> drawing a straight line to the target");
            DrawStraightFallbackRoute();
            return;
        }

        routeRetryCount = 0;

        // ==========================
        // Distance & ETA
        // ==========================

        double distance = response.Routes[0].Distance;
        double duration = response.Routes[0].Duration;

        // Keep the FIRST full walking-route distance for leaderboard claim scoring
        if (!hasInitialRouteDistance && distance > 0)
        {
            initialRouteDistanceMeters = distance;
            hasInitialRouteDistance = true;
        }

        if (distance >= 1000)
            distanceText.text = $"{distance / 1000f:0.0} km";
        else
            distanceText.text = $"{distance:0} m";

        int minutes = Mathf.CeilToInt((float)(duration / 60));
        etaText.text = $"{minutes} min";

        // ==========================
        // Route Points
        // Build into temp lists first so FakeGPS auto-walk never sees an empty route mid-frame.
        // ==========================

        var newRoute = new List<Vector3>();
        var newRouteGPS = new List<Vector2d>();

        foreach (Vector2d point in response.Routes[0].Geometry)
        {
            newRouteGPS.Add(point);

            Vector3 world =
                Conversions.GeoToWorldPosition(
                    point.x,
                    point.y,
                    map.CenterMercator,
                    map.WorldRelativeScale)
                .ToVector3xz();

            newRoute.Add(world);
        }

        currentRoute = newRoute;
        currentRouteGPS = newRouteGPS;

        DrawRemainingRoute();
        UpdateRemainingDistanceUI();

        //Start ma player Rotation Line ki trf ho
      //  RotatePlayerToRoute();

        // FocusCameraOnRoute();
    }

    /// <summary>Coin's lat/lon (some saved coins have them swapped).</summary>
    private Vector2d TargetLatLon(TreasureInfo treasure)
    {
        double lat = treasure.Latitude, lon = treasure.Longitude;

        // e.g. saved as (-81.31, 29.88) instead of (29.88, -81.31): both look "valid",
        // so pick the order that is near the player (coins are always in the player's town)
        bool swap = System.Math.Abs(lat) > 90 && System.Math.Abs(lon) <= 90;
        if (!swap && System.Math.Abs(lon) <= 90 && GPSManager.Instance != null)
        {
            var user = new Vector2d(GPSManager.Instance.CurrentLatitude, GPSManager.Instance.CurrentLongitude);
            swap = DistanceInMeters(user, new Vector2d(lon, lat)) < DistanceInMeters(user, new Vector2d(lat, lon));
        }

        if (swap)
        {
            double t = lat; lat = lon; lon = t;
        }
        return new Vector2d(lat, lon);
    }

    private IEnumerator RetryRouteAfter(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        if (isNavigating && currentTreasure != null)
            RequestRoute(currentTreasure);
    }

    /// <summary>Mapbox found no walking road: draw a straight line from the user to the coin instead.</summary>
    private void DrawStraightFallbackRoute()
    {
        if (currentTreasure == null || GPSManager.Instance == null)
            return;

        var from = new Vector2d(GPSManager.Instance.CurrentLatitude, GPSManager.Instance.CurrentLongitude);
        var to = TargetLatLon(currentTreasure);

        double meters = DistanceInMeters(from, to);
        if (meters > 50000) // more than 50 km: user's location is somewhere else (real GPS?), don't draw
        {
            Debug.LogWarning($"[Nav] Coin is {meters / 1000:0} km away from your location ({from.x}, {from.y}) - check GPSManager 'Use Test Location'.");
            return;
        }

        var newRouteGPS = new List<Vector2d> { from, to };
        var newRoute = new List<Vector3>();
        foreach (var point in newRouteGPS)
        {
            newRoute.Add(Conversions.GeoToWorldPosition(point.x, point.y, map.CenterMercator, map.WorldRelativeScale)
                .ToVector3xz());
        }

        if (!hasInitialRouteDistance)
        {
            initialRouteDistanceMeters = meters;
            hasInitialRouteDistance = true;
        }

        if (distanceText != null)
            distanceText.text = meters >= 1000 ? $"{meters / 1000f:0.0} km" : $"{meters:0} m";

        currentRoute = newRoute;
        currentRouteGPS = newRouteGPS;

        DrawRemainingRoute();
        UpdateRemainingDistanceUI();
    }

    private void DrawRoute(List<Vector3> points)
    {
        if (line == null || points == null || points.Count < 2)
            return;

        line.positionCount = points.Count;

        for (int i = 0; i < points.Count; i++)
            line.SetPosition(i, points[i]);
    }

    private void DrawRemainingRoute()
    {
        if (line == null || currentRoute == null || currentRoute.Count < 2)
            return;

        if (GPSManager.Instance == null)
        {
            DrawRoute(currentRoute);
            return;
        }

        Vector3 userPos = Conversions.GeoToWorldPosition(
                GPSManager.Instance.CurrentLatitude,
                GPSManager.Instance.CurrentLongitude,
                map.CenterMercator,
                map.WorldRelativeScale)
            .ToVector3xz();

        int closestIndex = 0;
        float closestDist = float.MaxValue;
        Vector3 closestPoint = currentRoute[0];

        for (int i = 0; i < currentRoute.Count - 1; i++)
        {
            Vector3 a = currentRoute[i];
            Vector3 b = currentRoute[i + 1];
            Vector3 ab = b - a;
            float mag = ab.sqrMagnitude;
            float t = mag > 0.0001f ? Mathf.Clamp01(Vector3.Dot(userPos - a, ab) / mag) : 0f;
            Vector3 pointOnSegment = a + ab * t;
            float d = Vector3.Distance(userPos, pointOnSegment);

            if (d < closestDist)
            {
                closestDist = d;
                closestIndex = i;
                closestPoint = pointOnSegment;
            }
        }

        var remaining = new List<Vector3> { closestPoint };
        for (int i = closestIndex + 1; i < currentRoute.Count; i++)
            remaining.Add(currentRoute[i]);

        if (remaining.Count < 2)
            remaining.Add(currentRoute[currentRoute.Count - 1]);

        DrawRoute(remaining);
    }

    void UpdateRemainingDistanceUI()
    {
        if (distanceText == null)
            return;

        double remaining = GetRemainingRouteDistanceMeters();
        if (remaining <= 0)
            return;

        if (remaining >= 1000)
            distanceText.text = $"{remaining / 1000f:0.0} km";
        else
            distanceText.text = $"{remaining:0} m";

        if (etaText != null)
        {
            int minutes = Mathf.Max(1, Mathf.CeilToInt((float)(remaining / 1.4f / 60f)));
            etaText.text = $"{minutes} min";
        }
    }

    double GetRemainingRouteDistanceMeters()
    {
        if (GPSManager.Instance == null)
            return 0;

        Vector2d user = new Vector2d(
            GPSManager.Instance.CurrentLatitude,
            GPSManager.Instance.CurrentLongitude);

        if (currentRouteGPS != null && currentRouteGPS.Count >= 2)
        {
            int closestIndex = 0;
            double closestDist = double.MaxValue;
            Vector2d closestPoint = currentRouteGPS[0];

            for (int i = 0; i < currentRouteGPS.Count - 1; i++)
            {
                Vector2d a = currentRouteGPS[i];
                Vector2d b = currentRouteGPS[i + 1];
                double abx = b.x - a.x;
                double aby = b.y - a.y;
                double mag = abx * abx + aby * aby;
                double t = mag > 0.0000000001
                    ? ((user.x - a.x) * abx + (user.y - a.y) * aby) / mag
                    : 0d;
                if (t < 0d) t = 0d;
                else if (t > 1d) t = 1d;

                Vector2d pointOnSegment = new Vector2d(a.x + abx * t, a.y + aby * t);
                double d = DistanceInMeters(user, pointOnSegment);
                if (d < closestDist)
                {
                    closestDist = d;
                    closestIndex = i;
                    closestPoint = pointOnSegment;
                }
            }

            double remaining = DistanceInMeters(user, closestPoint);
            remaining += DistanceInMeters(closestPoint, currentRouteGPS[closestIndex + 1]);
            for (int i = closestIndex + 1; i < currentRouteGPS.Count - 1; i++)
                remaining += DistanceInMeters(currentRouteGPS[i], currentRouteGPS[i + 1]);

            return remaining;
        }

        if (currentTreasure != null)
        {
            return DistanceInMeters(
                user.x,
                user.y,
                currentTreasure.Latitude,
                currentTreasure.Longitude);
        }

        return 0;
    }
    private void FocusCameraOnRoute()
    {
        if (currentRoute.Count == 0)
            return;

        Vector3 center = Vector3.zero;

        foreach (var p in currentRoute)
            center += p;

        center /= currentRoute.Count;

        Camera.main.transform.position =
            center + new Vector3(0, 80, -40);

        Camera.main.transform.LookAt(center);
    }
    public bool HasRoute()
    {
        return currentRouteGPS != null && currentRouteGPS.Count > 0;
    }

    public bool IsNavigating => isNavigating;

    public TreasureInfo CurrentTreasure => currentTreasure;

    private bool HasReachedTreasureArrival()
    {
        if (currentTreasure == null || GPSManager.Instance == null)
            return false;

        double treasureDistance = DistanceInMeters(
            GPSManager.Instance.CurrentLatitude,
            GPSManager.Instance.CurrentLongitude,
            currentTreasure.Latitude,
            currentTreasure.Longitude);

        if (treasureDistance <= arrivalDistance)
            return true;

        if (currentRouteGPS == null || currentRouteGPS.Count == 0)
            return false;

        Vector2d routeEnd = currentRouteGPS[currentRouteGPS.Count - 1];
        double offRoadGap = DistanceInMeters(
            routeEnd.x,
            routeEnd.y,
            currentTreasure.Latitude,
            currentTreasure.Longitude);

        // Treasure sits on / next to the road — keep the tight treasure radius only.
        if (offRoadGap <= arrivalDistance)
            return false;

        double distanceToRouteEnd = DistanceInMeters(
            GPSManager.Instance.CurrentLatitude,
            GPSManager.Instance.CurrentLongitude,
            routeEnd.x,
            routeEnd.y);

        return distanceToRouteEnd <= arrivalDistance;
    }

    private IEnumerator NavigationRoutine()
    {
        isNavigating = true;

        while (isNavigating)
        {
            // ==========================
            // Arrival Check
            // Near-road: user must enter arrivalDistance of the treasure.
            // Off-road (treasure farther from last Mapbox point than arrivalDistance):
            // arrive when the user reaches that last road point so navigation cannot stall.
            // ==========================
            if (HasReachedTreasureArrival())
            {
                Debug.Log("Treasure Reached!");

                var arrivedTreasure = currentTreasure;
                double walked = walkedMeters;
                StopNavigation();

                // testing phase: walked to a historic landmark → same as scanning its QR (+ distance walked)
                if (HistoricLandmarks.IsLandmarkNavTarget(arrivedTreasure))
                {
                    double meters = walked > 1 ? walked : GetAndClearClaimDistance(arrivedTreasure.TreasureID);
                    HistoricLandmarks.OnArrivedAtLandmark(arrivedTreasure, meters);
                    yield break;
                }

                // Scan treasure → coin animation → Add to Pouch / Redeem Now popup
                if (arrivedTreasure != null)
                {
                    CitySimulatorUIManager.Instance.HandleTreasureArrival(arrivedTreasure);
                }

                yield break;
            }

            // Editor FakeGPS auto-walk: skip reroute / off-route rebuilds.
            // Constant RequestRoute() was wiping/rebuilding the route and killing L auto-walk.
            bool editorTestGps =
                GPSManager.Instance != null &&
                GPSManager.Instance.UsingTestLocation;

            if (!editorTestGps)
            {
                // ==========================
                // Off Route Check
                // ==========================
                if (IsUserOffRoute())
                {
                    Debug.Log("User is Off Route. Recalculating...");

                    lastRoutePosition = new Vector2d(
                        GPSManager.Instance.CurrentLatitude,
                        GPSManager.Instance.CurrentLongitude);

                    RequestRoute(currentTreasure);

                    yield return new WaitForSeconds(2f);
                    continue;
                }

                // ==========================
                // User Movement Check
                // ==========================
                Vector2d currentPos = new Vector2d(
                    GPSManager.Instance.CurrentLatitude,
                    GPSManager.Instance.CurrentLongitude);

                double movedDistance =
                    DistanceInMeters(lastRoutePosition, currentPos);

                if (movedDistance >= rerouteDistance)
                {
                    lastRoutePosition = currentPos;
                    RequestRoute(currentTreasure);
                }
            }

            yield return new WaitForSeconds(1f);
        }
    }
    private void RequestRoute(TreasureInfo treasure)
    {
        Vector2d[] waypoints = new Vector2d[2];

        waypoints[0] = new Vector2d(
            GPSManager.Instance.CurrentLatitude,
            GPSManager.Instance.CurrentLongitude);

        waypoints[1] = TargetLatLon(treasure);

        Debug.Log($"[Nav] Route request: you ({waypoints[0].x}, {waypoints[0].y}) -> {treasure.TreasureName} ({waypoints[1].x}, {waypoints[1].y})");

        DirectionResource directionResource =
            new DirectionResource(
                waypoints,
                RoutingProfile.Walking);

        directionResource.Steps = true;

        directions.Query(directionResource, HandleResponse);
    }
    private void RotatePlayerToRoute()
    {
        if (currentRouteGPS.Count < 2)
            return;

        Vector2d start = currentRouteGPS[0];
        Vector2d next = currentRouteGPS[1];

        Vector3 direction = new Vector3(
            (float)(next.y - start.y),
            0f,
            (float)(next.x - start.x));

        if (direction.sqrMagnitude < 0.000001f)
            return;

        GPSManager.Instance.PlayerMarker.rotation =
            Quaternion.LookRotation(direction);
    }
    /// <summary>Adds up how far the user moved (ignores GPS jitter and big jumps).</summary>
    private void TrackWalkedDistance()
    {
        if (GPSManager.Instance == null) return;

        var now = new Vector2d(GPSManager.Instance.CurrentLatitude, GPSManager.Instance.CurrentLongitude);
        double step = DistanceInMeters(lastWalkGPS, now);

        if (step < 0.5) return;               // GPS jitter
        if (step < 200) walkedMeters += step; // bigger = GPS jump, not walking
        lastWalkGPS = now;
    }

    private double DistanceInMeters(Vector2d a, Vector2d b)
    {
        const double R = 6371000.0;

        double lat1 = a.x * Mathf.Deg2Rad;
        double lat2 = b.x * Mathf.Deg2Rad;

        double dLat = (b.x - a.x) * Mathf.Deg2Rad;
        double dLon = (b.y - a.y) * Mathf.Deg2Rad;

        double sinLat = System.Math.Sin(dLat / 2);
        double sinLon = System.Math.Sin(dLon / 2);

        double c =
            2 *
            System.Math.Atan2(
                System.Math.Sqrt(
                    sinLat * sinLat +
                    System.Math.Cos(lat1) *
                    System.Math.Cos(lat2) *
                    sinLon * sinLon),
                System.Math.Sqrt(
                    1 -
                    (
                        sinLat * sinLat +
                        System.Math.Cos(lat1) *
                        System.Math.Cos(lat2) *
                        sinLon * sinLon)));

        return R * c;
    }
    private float DistancePointToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 ap = p - a;
        Vector3 ab = b - a;

        float magnitude = ab.sqrMagnitude;

        float d = Vector3.Dot(ap, ab) / magnitude;

        d = Mathf.Clamp01(d);

        Vector3 closest = a + ab * d;

        return Vector3.Distance(p, closest);
    }
    private bool IsUserOffRoute()
    {
        if (currentRoute.Count < 2)
            return false;

        Vector3 userPos = map.GeoToWorldPosition(
            new Vector2d(
                GPSManager.Instance.CurrentLatitude,
                GPSManager.Instance.CurrentLongitude),
            true);

        float nearest = float.MaxValue;

        for (int i = 0; i < currentRoute.Count - 1; i++)
        {
            float d = DistancePointToSegment(
                userPos,
                currentRoute[i],
                currentRoute[i + 1]);

            if (d < nearest)
                nearest = d;
        }

        return nearest > offRouteDistance;
    }
    private double DistanceInMeters(
    double lat1,
    double lon1,
    double lat2,
    double lon2)
    {
        const double R = 6371000.0;

        double dLat = (lat2 - lat1) * Mathf.Deg2Rad;
        double dLon = (lon2 - lon1) * Mathf.Deg2Rad;

        double a =
            System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
            System.Math.Cos(lat1 * Mathf.Deg2Rad) *
            System.Math.Cos(lat2 * Mathf.Deg2Rad) *
            System.Math.Sin(dLon / 2) *
            System.Math.Sin(dLon / 2);

        double c =
            2 * System.Math.Atan2(
                System.Math.Sqrt(a),
                System.Math.Sqrt(1 - a));

        return R * c;
    }
    public void StopNavigation()
    {
        isNavigating = false;

        if (navigationCoroutine != null)
        {
            StopCoroutine(navigationCoroutine);
            navigationCoroutine = null;
        }

        mapCamera.DisableNavigation();
        mapCamera.RestoreCamera(savedCameraPosition, savedCameraRotation);

        line.positionCount = 0;

        currentRoute.Clear();
        currentRouteGPS.Clear();
        currentTreasure = null;
        currentTreasureUI = null;

        distanceTextParent.SetActive(false);
        stopNavigationBtn.SetActive(false);

        Destroy(currentMarker);

        // Show other treasures again (claimed ones stay removed)
        if (CitySimulatorUIManager.Instance != null)
            CitySimulatorUIManager.Instance.ClearTreasureFocusAfterNavigation();
    }
}