using System.Collections;
using UnityEngine;
using Mapbox.Unity.Map;
using Mapbox.Utils;
using DashingDuck;

public class GPSManager : MonoBehaviour
{
    public static GPSManager Instance;
    [Header("Map")]
    [SerializeField] private AbstractMap map;

    [Header("Location Mode")]
    [Tooltip("OFF = phone GPS (real location). ON = Demo St. Augustine location for builds / editor testing.")]
    [SerializeField] private bool useTestLocation = false;

    // Demo location (St. Augustine). Used only when useTestLocation is ON.
    [SerializeField] private double testLatitude = 29.892682; // inspector values 29.892682
    [SerializeField] private double testLongitude = -81.314044; // inspector values -81.314044

    public double TestLatitude
    {
        get => testLatitude;
        set => testLatitude = value;
    }

    public double TestLongitude
    {
        get => testLongitude;
        set => testLongitude = value;
    }

    public bool UsingTestLocation => useTestLocation;

    [Header("Player Marker")]
    [SerializeField] private Transform playerMarker;
    public Transform PlayerMarker => playerMarker;

    [Tooltip("Google Maps-style marker size in world units (Mapbox scale).")]
    [SerializeField] private float markerWorldSize = 1.5f;

    [SerializeField] private float markerHeightOffset = 1.5f;

    [Tooltip("Optional override. If empty, loads Resources/MapMarkers/player_location_marker")]
    [SerializeField] private Sprite playerMarkerSprite;
    [SerializeField] private Sprite playerMarkerSpriteChild;

    [SerializeField] private bool useGoogleStyleMarker = true;

    public double CurrentLatitude { get; private set; }
    public double CurrentLongitude { get; private set; }

    private Vector2d lastGpsPosition;

    [SerializeField]
    private float rotationSpeed = 5f;

    private Vector2d lastGPSPosition;

    [SerializeField]
    private float playerRotationSpeed = 8f;

    private void Awake()
    {
        Instance = this;
        SetupPlayerMarkerVisual();
    }

    private void SetupPlayerMarkerVisual()
    {
        if (!useGoogleStyleMarker || playerMarker == null)
            return;

        // Hide old sphere / mesh marker visuals
        var renderers = playerMarker.GetComponentsInChildren<MeshRenderer>(true);
        for (int i = 0; i < renderers.Length; i++)
            renderers[i].enabled = false;

        var colliders = playerMarker.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
            colliders[i].enabled = false;

        Sprite icon = playerMarkerSprite;
        if (icon == null)
            icon = Resources.Load<Sprite>("MapMarkers/player_location_marker");

        if (icon == null)
        {
            var tex = Resources.Load<Texture2D>("MapMarkers/player_location_marker");
            if (tex != null)
            {
                icon = Sprite.Create(
                    tex,
                    new Rect(0, 0, tex.width, tex.height),
                    new Vector2(0.5f, 0.5f),
                    100f);
            }
        }

        if (icon == null)
        {
            Debug.LogWarning("GPSManager: Google-style marker sprite missing. Keeping existing marker.");
            return;
        }

        // Avoid duplicates if Awake runs twice in domain reloads
        var existing = playerMarker.GetComponentInChildren<PlayerLocationMarker>();
        if (existing != null)
            Destroy(existing.gameObject);

        // Sphere parent is often scaled (e.g. 5) — keep marker at intended world size
        float parentScale = Mathf.Max(0.001f, playerMarker.localScale.x);
        float localSize = markerWorldSize / parentScale;
        float localHeight = markerHeightOffset / parentScale;

        PlayerLocationMarker.Create(playerMarker, icon,playerMarkerSpriteChild ,localSize, localHeight);
    }

    IEnumerator Start()
    {
        yield return null;              // 1 frame wait
        yield return new WaitForSeconds(1f); // 1 sec wait


        // Toggle useTestLocation on GPSManager for Demo vs real GPS (works in editor and device builds).
        if (useTestLocation)
        {
            StartCoroutine(EditorLocation());
            yield break;
        }

        if (!Input.location.isEnabledByUser)
        {
            Debug.LogError("GPS Disabled");
            yield break;
        }

        Input.location.Start();

        while (Input.location.status == LocationServiceStatus.Initializing)
            yield return new WaitForSeconds(1);

        if (Input.location.status == LocationServiceStatus.Failed)
        {
            Debug.LogError("GPS Failed");
            yield break;
        }

        StartCoroutine(DeviceLocation());
    }

    IEnumerator EditorLocation()
    {
        while (true)
        {
            UpdateLocation(testLatitude, testLongitude);
            //  yield return new WaitForSeconds(0.5f);
            //  yield return new WaitForEndOfFrame();
            yield return null;
        }
    }

    IEnumerator DeviceLocation()
    {
        while (true)
        {
            UpdateLocation(
                Input.location.lastData.latitude,
                Input.location.lastData.longitude);

            yield return new WaitForSeconds(1f);
        }
    }

    void UpdateLocation(double lat, double lon)
    {
        CurrentLatitude = lat;
        CurrentLongitude = lon;

        Vector2d gps = new Vector2d(lat, lon);

        Vector3 pos = map.GeoToWorldPosition(gps, true);

        if (playerMarker != null)
        {
            playerMarker.position = pos;
        }

        // ==========================
        // Smooth Player Rotation
        // ==========================

        Vector2d currentGPS = new Vector2d(lat, lon);

        if (lastGpsPosition != Vector2d.zero)
        {
            double deltaLat = currentGPS.x - lastGpsPosition.x;
            double deltaLon = currentGPS.y - lastGpsPosition.y;

            if (Mathf.Abs((float)deltaLat) > 0.000001f ||
                Mathf.Abs((float)deltaLon) > 0.000001f)
            {
                float heading =
                    Mathf.Atan2((float)deltaLon, (float)deltaLat) *
                    Mathf.Rad2Deg;

                Quaternion targetRotation =
                    Quaternion.Euler(0f, heading, 0f);

                playerMarker.rotation =
                    Quaternion.Slerp(
                        playerMarker.rotation,
                        targetRotation,
                        rotationSpeed * Time.deltaTime);
            }
        }

        lastGpsPosition = currentGPS;
    }
}
