using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System;

public class MapboxMap : MonoBehaviour
{
    [Header("Mapbox Settings")]
    public string accessToken = ""; 
    public float centerLatitude = 29.8947f;   // Default center = Downtown St Augustine
    public float centerLongitude = -81.3137f;
    [Range(1, 20)]
    public float zoom = 16.0f;
    public int bearing = 0;
    public int pitch = 0;

    public enum Style { Light, Dark, Streets, Outdoors, Satellite, SatelliteStreets }
    public Style mapStyle = Style.Streets;

    public enum Resolution { Low = 1, High = 2 }
    public Resolution mapResolution = Resolution.Low;

    [Header("Control Speeds")]
    [Tooltip("How fast you zoom in/out with scroll wheel")]
    public float zoomSpeed = 0.5f;   // smaller = slower zoom
    [Tooltip("How fast you move map when dragging (higher = faster)")]
    public float panSpeed = 0.00005f; // smaller = slower movement

    [Header("Downtown St Augustine Bounds")]
    public float minLatitude = 29.8870f;
    public float maxLatitude = 29.9005f;
    public float minLongitude = -81.3180f;
    public float maxLongitude = -81.3060f;
    public float minZoom = 15f;
    public float maxZoom = 18f;

    // Internal
    private int mapWidth = 800;
    private int mapHeight = 600;
    private string[] styleStr = new string[]
    {
        "light-v10",
        "dark-v10",
        "streets-v11",
        "outdoors-v11",
        "satellite-v9",
        "satellite-streets-v11"
    };

    private bool mapIsLoading = false;
    private bool updateMap = true;
    private RectTransform rect;

    // Last values
    private string accessTokenLast;
    private float centerLatitudeLast;
    private float centerLongitudeLast;
    private float zoomLast;
    private int bearingLast;
    private int pitchLast;
    private Style mapStyleLast;
    private Resolution mapResolutionLast;

    // Panning
    private Vector3 lastMousePos;

    void Start()
    {
        rect = gameObject.GetComponent<RawImage>().rectTransform;
        mapWidth = (int)Math.Round(rect.rect.width);
        mapHeight = (int)Math.Round(rect.rect.height);

        StartCoroutine(GetMapbox());
    }

    void Update()
    {
        HandleInput();

        if (updateMap && !mapIsLoading)
        {
            if (accessTokenLast != accessToken ||
                !Mathf.Approximately(centerLatitudeLast, centerLatitude) ||
                !Mathf.Approximately(centerLongitudeLast, centerLongitude) ||
                zoomLast != zoom ||
                bearingLast != bearing ||
                pitchLast != pitch ||
                mapStyleLast != mapStyle ||
                mapResolutionLast != mapResolution)
            {
                rect = gameObject.GetComponent<RawImage>().rectTransform;
                mapWidth = (int)Math.Round(rect.rect.width);
                mapHeight = (int)Math.Round(rect.rect.height);

                StartCoroutine(GetMapbox());
                updateMap = false;
            }
        }
    }

    void HandleInput()
    {
        // Zoom with mouse scroll
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (Mathf.Abs(scroll) > 0.01f)
        {
            zoom += scroll * zoomSpeed * 10f;
            updateMap = true;
        }

        // Pan with right mouse drag
        if (Input.GetMouseButtonDown(1))
        {
            lastMousePos = Input.mousePosition;
        }
        if (Input.GetMouseButton(1))
        {
            Vector3 delta = Input.mousePosition - lastMousePos;
            lastMousePos = Input.mousePosition;

            // Adjust lat/lon with configurable pan speed
            float scale = panSpeed * (21 - zoom); 
            centerLongitude -= delta.x * scale;
            centerLatitude += delta.y * scale;
            updateMap = true;
        }

        // Clamp to Downtown bounds
        centerLatitude = Mathf.Clamp(centerLatitude, minLatitude, maxLatitude);
        centerLongitude = Mathf.Clamp(centerLongitude, minLongitude, maxLongitude);
        zoom = Mathf.Clamp(zoom, minZoom, maxZoom);
    }

    IEnumerator GetMapbox()
    {
        string url = string.Format(
            "https://api.mapbox.com/styles/v1/mapbox/{0}/static/{1},{2},{3},{4},{5}/{6}x{7}?access_token={8}",
            styleStr[(int)mapStyle],
            centerLongitude.ToString(System.Globalization.CultureInfo.InvariantCulture),
            centerLatitude.ToString(System.Globalization.CultureInfo.InvariantCulture),
            zoom,
            bearing,
            pitch,
            mapWidth,
            mapHeight,
            accessToken);

        mapIsLoading = true;

        UnityWebRequest www = UnityWebRequestTexture.GetTexture(url);
        yield return www.SendWebRequest();

        if (www.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Mapbox error: " + www.error);
        }
        else
        {
            mapIsLoading = false;
            gameObject.GetComponent<RawImage>().texture = ((DownloadHandlerTexture)www.downloadHandler).texture;

            // Save last values
            accessTokenLast = accessToken;
            centerLatitudeLast = centerLatitude;
            centerLongitudeLast = centerLongitude;
            zoomLast = zoom;
            bearingLast = bearing;
            pitchLast = pitch;
            mapStyleLast = mapStyle;
            mapResolutionLast = mapResolution;
            updateMap = true;
        }
    }
}
