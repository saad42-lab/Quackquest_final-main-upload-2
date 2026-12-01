using Mapbox.Unity.Map;
using Mapbox.Utils;
using Mapbox.Geocoding;
using Mapbox.Unity;
using UnityEngine;
using UnityEngine.EventSystems;
using Cysharp.Threading.Tasks;
using System;

namespace DashingDuck
{
    public class MapTapToPin : MonoBehaviour
    {
        public static MapTapToPin Instance;

        [SerializeField] private AbstractMap map;
        [SerializeField] private Camera mapCamera;

        public event Action<Vector2d, string, Vector3> OnLocationPinned;

        private Geocoder _geocoder;
        private bool _isBusy;

        private Vector2 _touchStartPos;
        private const float _dragThreshold = 10f; // pixels

        private void Awake()
        {
            Instance = this;
            _geocoder = MapboxAccess.Instance.Geocoder;
            if (mapCamera == null) mapCamera = Camera.main;
        }

        private void Update()
        {
            if (_isBusy) return;

            // Record where the finger/mouse went down
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began
                || Input.GetMouseButtonDown(0))
            {
                _touchStartPos = Input.touchCount > 0
                    ? Input.GetTouch(0).position
                    : (Vector2)Input.mousePosition;
            }

            // Only fire on release
            bool released = Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Ended
                            || Input.GetMouseButtonUp(0);

            if (!released) return;

            Vector2 releasePos = Input.touchCount > 0
                ? Input.GetTouch(0).position
                : (Vector2)Input.mousePosition;

            // If finger moved too much it was a drag, not a tap
            if (Vector2.Distance(_touchStartPos, releasePos) > _dragThreshold)
            {
                Debug.Log("↔️ Drag detected, ignoring tap");
                return;
            }

            HandleTapAsync(releasePos).Forget();
        }

        private async UniTaskVoid HandleTapAsync(Vector2 screenPos)
        {
            _isBusy = true;

            Ray ray = mapCamera.ScreenPointToRay(screenPos);

            if (Physics.Raycast(ray, out RaycastHit hit) && hit.collider.CompareTag("TapCollider"))
            {
                Debug.Log($"✅ Hit tap collider at: {hit.point}");
                ProcessWorldPoint(hit.point);
            }
            else
            {
                Debug.LogWarning("❌ Didn't hit the tap collider — check tag name and collider placement");
            }

            _isBusy = false;
        }

        private void ProcessWorldPoint(Vector3 worldPoint)
        {
            Vector2d latLon = map.WorldToGeoPosition(worldPoint);

            // x = longitude, y = latitude in Mapbox Unity SDK
            double lat = latLon.y;
            double lon = latLon.x;

            Debug.Log($"📍 lat: {lat}, lon: {lon}");

            ReverseGeocodeAsync(lat, lon, worldPoint).Forget();
        }

        private async UniTaskVoid ReverseGeocodeAsync(double lat, double lon, Vector3 worldPoint)
        {
            var tcs = new UniTaskCompletionSource<string>();

            Debug.Log($"Reversing geo codes...");

            // ReverseGeocodeResource expects (lon, lat)
            var resource = new ReverseGeocodeResource(new Vector2d(lon, lat));

            _geocoder.Geocode(resource, (ReverseGeocodeResponse res) =>
            {
                string address = res?.Features != null && res.Features.Count > 0
                    ? res.Features[0].PlaceName
                    : null;

                Debug.Log($"🏠 Resolved address: {address}");
                tcs.TrySetResult(address);
            });

            string resolvedAddress = await tcs.Task;

            // Pass back as proper (lat, lon) Vector2d
            OnLocationPinned?.Invoke(new Vector2d(lat, lon), resolvedAddress, worldPoint);
        }
    }
}