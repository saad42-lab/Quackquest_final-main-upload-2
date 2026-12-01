using Mapbox.Unity.Map;
using Mapbox.Utils;
using Mapbox.Geocoding;
using Mapbox.Unity;
using UnityEngine;
using Cysharp.Threading.Tasks;

namespace DashingDuck
{
    public class AddressToMapManager : MonoBehaviour
    {
        public static AddressToMapManager Instance;

        [SerializeField] private AbstractMap map;
        public AbstractMap GetMap() => map;
        private Geocoder _geocoder;

        private void Awake()
        {
            Instance = this;
            _geocoder = MapboxAccess.Instance.Geocoder;
        }

        /// <summary>
        /// Forward geocodes an address and returns its Unity world position without recentering the map.
        /// </summary>
        public async UniTask<Vector3?> FindAddressOnMapAsync(string address)
        {
            if (map == null) return null;
            var latLon = await GeocodeLatLonAsync(address);
            if (!latLon.HasValue) return null;

            var worldPos = map.GeoToWorldPosition(latLon.Value, true);
            Debug.Log($"🌍 World position for {address}: {worldPos}");
            return worldPos;
        }

        /// <summary>
        /// Address -> (lat, lon).
        /// - An address found once is remembered (also after restarting the app), so it works even
        ///   when the internet is slow and Mapbox doesn't answer.
        /// - Never waits forever: Mapbox doesn't call back when its request fails
        ///   (e.g. "Curl error 28: timed out"), so each try gives up after a few seconds and tries once more.
        /// </summary>
        public async UniTask<Vector2d?> GeocodeLatLonAsync(string address)
        {
            if (string.IsNullOrWhiteSpace(address)) return null;
            address = address.Trim();

            if (TryGetRemembered(address, out var remembered))
                return remembered;

            if (_geocoder == null)
            {
                try { _geocoder = MapboxAccess.Instance.Geocoder; } catch { /* not ready */ }
                if (_geocoder == null) return null;
            }

            for (int attempt = 1; attempt <= GeocodeAttempts; attempt++)
            {
                var tcs = new UniTaskCompletionSource<Vector2d?>();
                try
                {
                    var resource = new ForwardGeocodeResource(address);
                    if (map != null)
                        resource.Proximity = map.CenterLatitudeLongitude;

                    _geocoder.Geocode(resource, (ForwardGeocodeResponse res) =>
                    {
                        if (res?.Features != null && res.Features.Count > 0)
                        {
                            var center = res.Features[0].Center;
                            // ✅ Your SDK returns (lat, lon), so use directly
                            tcs.TrySetResult(new Vector2d(center.x, center.y));
                        }
                        else
                        {
                            Debug.LogWarning($"❌ No results found for: {address}");
                            tcs.TrySetResult(null);
                        }
                    });
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"❌ Address lookup failed for: {address} ({e.Message})");
                    tcs.TrySetResult(null);
                }

                var (finished, result) = await UniTask.WhenAny(tcs.Task, UniTask.Delay(GeocodeTimeoutMs, ignoreTimeScale: true));
                if (finished && result.HasValue)
                {
                    Debug.Log($"✅ Address found: {address} -> ({result.Value.x}, {result.Value.y})");
                    Remember(address, result.Value);
                    return result;
                }

                if (finished) return null; // Mapbox answered: this address doesn't exist

                tcs.TrySetResult(null);
                Debug.LogWarning($"⏱ Address lookup timed out for: {address} (try {attempt}/{GeocodeAttempts})");
            }

            return null;
        }

        private const int GeocodeTimeoutMs = 11000;   // Mapbox gives up after 10s
        private const int GeocodeAttempts = 2;
        private const string GeoPrefsPrefix = "GeoCache_";

        private readonly System.Collections.Generic.Dictionary<string, Vector2d> _geoCache =
            new System.Collections.Generic.Dictionary<string, Vector2d>();

        private bool TryGetRemembered(string address, out Vector2d latLon)
        {
            if (_geoCache.TryGetValue(address, out latLon)) return true;

            var saved = PlayerPrefs.GetString(GeoPrefsPrefix + address.ToLowerInvariant(), "");
            var parts = saved.Split(',');
            if (parts.Length == 2 &&
                double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lat) &&
                double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var lon))
            {
                latLon = new Vector2d(lat, lon);
                _geoCache[address] = latLon;
                return true;
            }

            latLon = default;
            return false;
        }

        private void Remember(string address, Vector2d latLon)
        {
            _geoCache[address] = latLon;
            PlayerPrefs.SetString(GeoPrefsPrefix + address.ToLowerInvariant(),
                latLon.x.ToString("R", System.Globalization.CultureInfo.InvariantCulture) + "," +
                latLon.y.ToString("R", System.Globalization.CultureInfo.InvariantCulture));
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Same as FindAddressOnMapAsync, but if the address lookup fails it uses the
        /// latitude/longitude saved with the treasure, so the coin still shows at its saved place.
        /// </summary>
        public async UniTask<Vector3?> FindAddressOnMapAsync(string address, double savedLatitude, double savedLongitude)
        {
            var position = await FindAddressOnMapAsync(address);
            if (position.HasValue || map == null) return position;

            double lat = savedLatitude, lon = savedLongitude;
            if (System.Math.Abs(lat) > 90 && System.Math.Abs(lon) <= 90)
            {
                // some rows were saved with latitude and longitude swapped
                var t = lat; lat = lon; lon = t;
            }

            if (System.Math.Abs(lat) > 90 || System.Math.Abs(lon) > 180 || (lat == 0 && lon == 0))
                return null;

            Debug.Log($"📍 Using saved location for: {address} ({lat}, {lon})");
            // the treasure's saved location is where this address is -> remember it for next time
            if (!string.IsNullOrWhiteSpace(address)) Remember(address.Trim(), new Vector2d(lat, lon));
            return map.GeoToWorldPosition(new Vector2d(lat, lon), true);
        }


        // /// <summary>
        // /// Call this ONCE when you decide what to focus on (optional).
        // /// </summary>
        // public void RecenterMap(Vector2d latLon, float zoom = 15f)
        // {
        //     map.UpdateMap(latLon, zoom);
        // }
    }
    /// <summary>
    /// Coins that share one location (e.g. all coins of a business) are drawn a little apart
    /// around that location so they don't sit on top of each other.
    /// Only the position on the map changes; the saved address/location stays the same.
    /// </summary>
    public class CoinSpreader
    {
        private readonly System.Collections.Generic.Dictionary<string, int> _countAtPlace =
            new System.Collections.Generic.Dictionary<string, int>();

        /// <summary>Returns where this coin should be drawn. Call once per coin, in order.</summary>
        public Vector3 Next(Vector3 place, Transform coin)
        {
            // same place = within a few cm on the map
            string key = Mathf.RoundToInt(place.x * 20f) + "_" + Mathf.RoundToInt(place.z * 20f);
            _countAtPlace.TryGetValue(key, out int index);
            _countAtPlace[key] = index + 1;

            if (index == 0) return place; // first coin stays exactly on the location

            float spacing = CoinWidth(coin) * 1.1f;

            // next coins go around it: 6 in the first ring, then a wider ring, ...
            int ringIndex = index - 1;
            int ring = 1 + ringIndex / 6;
            float angle = (ringIndex % 6) * 60f + (ring - 1) * 30f;
            float rad = angle * Mathf.Deg2Rad;
            float radius = spacing * ring;

            return place + new Vector3(Mathf.Cos(rad) * radius, 0f, Mathf.Sin(rad) * radius);
        }

        private static float CoinWidth(Transform coin)
        {
            var img = coin != null ? coin.Find("Canvas/IconImg") as RectTransform : null;
            if (img != null)
            {
                var corners = new Vector3[4];
                img.GetWorldCorners(corners);
                float w = Vector3.Distance(corners[0], corners[3]);
                if (w > 0.01f) return w;
            }
            return 1.5f;
        }
    }
}