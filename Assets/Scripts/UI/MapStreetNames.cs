using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Mapbox.Unity;
using Mapbox.Unity.Map;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

namespace DashingDuck.UI
{
    /// <summary>
    /// Address section ki Street dropdown (StreetScroll) ko map ke area ki SAARI streets se bharta hai.
    ///
    /// Map ke area ke Mapbox vector tiles (mapbox-streets-v8, "road" layer) seedha Mapbox se download
    /// karta hai — is liye map screen khuli ho ya na ho, list ban jaati hai. Scene mein kahin lagane
    /// ki zaroorat nahi, khud start hota hai.
    ///
    /// DEBUG: Console mein "[Streets]" search karein.
    /// </summary>
    public class MapStreetNames : MonoBehaviour
    {
        public static bool DebugLogs = true;

        // ── Map area (User.unity ke Mapbox map ki settings) ─────────────────────
        public static double CenterLat = 29.892682;
        public static double CenterLon = -81.314044;
        public static int DefaultMapZoom = 16;   // map ka zoom agar scene se na mile
        public static int TileRange = 6;         // map center ke charon taraf kitne tiles load karta hai
        const int FetchZoom = 14;                 // is zoom par road names download honge (kam tiles)
        const string Tileset = "mapbox.mapbox-streets-v8";

        /// Map se mile saare street names (lowercase) — Util.IsAddressValid() isay use karta hai.
        public static readonly HashSet<string> KnownLower = new HashSet<string>();

        static readonly SortedSet<string> Names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> MapNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        static readonly HashSet<string> SceneNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// Sirf woh streets jo Abstract Map ki boundary (lat/lon area) ke andar hain — dropdown inhi se banti hai.
        static readonly SortedSet<string> InBoundsNames = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

        // Map boundary, FetchZoom ke tile coordinates mein (fractional) — download ke waqt set hoti hai
        static double boundsMinTX, boundsMaxTX, boundsMinTY, boundsMaxTY;
        static bool hasBounds;

        // Sirf yeh road classes "street" maani jaati hain (rail, ferry, footpath waghera nahi)
        static readonly HashSet<string> StreetClasses = new HashSet<string>
        {
            "motorway", "trunk", "primary", "secondary", "tertiary",
            "street", "street_limited", "pedestrian", "service", "construction"
        };

        const string StreetScrollName = "StreetScroll";

        static MapStreetNames instance;

        // Search: dropdown ke items aur un ke names (filter ke liye)
        readonly List<KeyValuePair<UI_Suggestion, string>> filterItems = new List<KeyValuePair<UI_Suggestion, string>>();
        readonly HashSet<int> hookedFields = new HashSet<int>();
        TMP_InputField streetField;
        TMP_InputField lockReferenceField; // Street Number field — iska lock/unlock street field copy karta hai
        UnityEngine.UI.ScrollRect streetScroll;

        bool listDirty;
        bool downloadDone;
        float nextTry;
        int rebuildCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("[MapStreetNames]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MapStreetNames>();
        }

        void Start()
        {
            Log("Script start hua.");
            StartCoroutine(DownloadStreetNames());
        }

        void Update()
        {
            if (!listDirty || Time.unscaledTime < nextTry) return;
            nextTry = Time.unscaledTime + 1f;
            if (RebuildStreetLists()) listDirty = false;
        }

        // ───────────────────────── Download ─────────────────────────

        IEnumerator DownloadStreetNames()
        {
            // Mapbox token ka intezar (MapboxAccess khud config load karta hai)
            string token = null;
            for (int i = 0; i < 20 && string.IsNullOrEmpty(token); i++)
            {
                try { token = MapboxAccess.Instance?.Configuration?.AccessToken; }
                catch (Exception e) { Log("Token read error: " + e.Message); }
                if (string.IsNullOrEmpty(token)) yield return new WaitForSeconds(0.5f);
            }

            if (string.IsNullOrEmpty(token))
            {
                Warn("Mapbox access token nahi mila — sirf purani list dikhegi.");
                listDirty = true;
                yield break;
            }

            int mapZoom = DefaultMapZoom;
            var map = FindFirstObjectByType<AbstractMap>(FindObjectsInactive.Include);
            if (map != null)
            {
                try { if (map.AbsoluteZoom > 0) mapZoom = map.AbsoluteZoom; }
                catch { /* map abhi initialize nahi hua — default zoom */ }
            }

            // Abstract Map ki apni settings (center + Range Around Center) se area — na milein to purani defaults
            double centerLat = CenterLat, centerLon = CenterLon;
            int rangeWest = TileRange, rangeNorth = TileRange, rangeEast = TileRange, rangeSouth = TileRange;
            if (map != null)
            {
                try
                {
                    var opts = map.Options;
                    var parts = opts.locationOptions.latitudeLongitude.Split(',');
                    if (parts.Length == 2 &&
                        double.TryParse(parts[0].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double la) &&
                        double.TryParse(parts[1].Trim(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double lo))
                    {
                        centerLat = la;
                        centerLon = lo;
                    }

                    if (opts.extentOptions.extentType == MapExtentType.RangeAroundCenter)
                    {
                        var r = opts.extentOptions.defaultExtents.rangeAroundCenterOptions;
                        rangeWest = r.west; rangeNorth = r.north; rangeEast = r.east; rangeSouth = r.south;
                    }
                }
                catch (Exception e) { Log("Map settings read error (defaults use honge): " + e.Message); }
            }

            // Map ke tiles ka area -> lat/lon bounds
            LatLonToTile(centerLat, centerLon, mapZoom, out int cx, out int cy);
            TileToLatLon(cx - rangeWest, cy - rangeNorth, mapZoom, out double north, out double west);
            TileToLatLon(cx + rangeEast + 1, cy + rangeSouth + 1, mapZoom, out double south, out double east);

            // Same area FetchZoom par
            int z = Mathf.Min(FetchZoom, mapZoom);

            // Map ki boundary FetchZoom ke tile coordinates mein (streets ko andar/bahar check karne ke liye)
            double zoomFactor = Math.Pow(2.0, mapZoom - z);
            boundsMinTX = (cx - rangeWest) / zoomFactor;
            boundsMaxTX = (cx + rangeEast + 1) / zoomFactor;
            boundsMinTY = (cy - rangeNorth) / zoomFactor;
            boundsMaxTY = (cy + rangeSouth + 1) / zoomFactor;
            hasBounds = true;
            LatLonToTile(north, west, z, out int x0, out int y0);
            LatLonToTile(south, east, z, out int x1, out int y1);

            int total = (x1 - x0 + 1) * (y1 - y0 + 1);
            Log($"Map zoom {mapZoom}, area N{north:0.0000} S{south:0.0000} W{west:0.0000} E{east:0.0000} " +
                $"-> zoom {z} par {total} tiles download honge.");

            int ok = 0, failed = 0;
            for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                string url = $"https://api.mapbox.com/v4/{Tileset}/{z}/{x}/{y}.vector.pbf?access_token={token}";
                using (var req = UnityWebRequest.Get(url))
                {
                    yield return req.SendWebRequest();

                    if (req.result != UnityWebRequest.Result.Success)
                    {
                        failed++;
                        Warn($"Tile {z}/{x}/{y} download fail: {req.responseCode} {req.error}");
                        continue;
                    }

                    int before = MapNames.Count;
                    ReadRoadNames(req.downloadHandler.data, $"{z}/{x}/{y}", x, y);
                    ok++;
                    Log($"Tile {z}/{x}/{y}: {MapNames.Count - before} naye names (kul {MapNames.Count})");
                }
            }

            downloadDone = true;
            listDirty = true;
            Log($"DOWNLOAD MUKAMMAL: {ok} tiles ok, {failed} fail, map se kul {MapNames.Count} streets " +
                $"({InBoundsNames.Count} map boundary ke andar).");
            if (MapNames.Count > 0)
                Log("Map streets: " + string.Join(", ", MapNames.OrderBy(n => n)));
        }

        void ReadRoadNames(byte[] raw, string tileId, int tileX, int tileY)
        {
            if (raw == null || raw.Length == 0) return;
            try
            {
                var bytes = Mapbox.Utils.Compression.Decompress(raw);
                var tile = new Mapbox.VectorTile.VectorTile(bytes);
                var layer = tile.GetLayer("road");
                if (layer == null)
                {
                    Log($"Tile {tileId}: 'road' layer nahi mili.");
                    return;
                }

                double extent = layer.Extent > 0 ? layer.Extent : 4096;
                int count = layer.FeatureCount();
                for (int i = 0; i < count; i++)
                {
                    var feature = layer.GetFeature(i);
                    var props = feature.GetProperties();
                    if (props == null) continue;
                    if (!props.TryGetValue("name", out var nameObj) || nameObj == null) continue;
                    if (props.TryGetValue("class", out var clsObj) && clsObj != null &&
                        !StreetClasses.Contains(clsObj.ToString())) continue;

                    string n = nameObj.ToString().Trim();
                    if (string.IsNullOrEmpty(n)) continue;

                    MapNames.Add(n);
                    AddName(n);

                    if (IsFeatureInsideMapBounds(feature, tileX, tileY, extent))
                        InBoundsNames.Add(n);
                }
            }
            catch (Exception e)
            {
                Warn($"Tile {tileId} decode fail: {e.Message}");
            }
        }

        /// Street ka koi hissa (point ya line segment) map boundary ke andar hai?
        static bool IsFeatureInsideMapBounds(Mapbox.VectorTile.VectorTileFeature feature, int tileX, int tileY, double extent)
        {
            if (!hasBounds) return true;
            try
            {
                var geom = feature.Geometry<float>();
                if (geom == null) return false;

                foreach (var part in geom)
                {
                    if (part == null || part.Count == 0) continue;

                    double px = tileX + part[0].X / extent, py = tileY + part[0].Y / extent;
                    if (InsideBounds(px, py)) return true;

                    for (int k = 1; k < part.Count; k++)
                    {
                        double qx = tileX + part[k].X / extent, qy = tileY + part[k].Y / extent;
                        if (InsideBounds(qx, qy) || SegmentHitsBounds(px, py, qx, qy)) return true;
                        px = qx; py = qy;
                    }
                }
            }
            catch (Exception e)
            {
                Warn("Street geometry read fail: " + e.Message);
                return true; // geometry na parh sake to street na chhorein
            }
            return false;
        }

        static bool InsideBounds(double tx, double ty) =>
            tx >= boundsMinTX && tx <= boundsMaxTX && ty >= boundsMinTY && ty <= boundsMaxTY;

        // Liang–Barsky: line segment boundary rectangle ko cross karta hai?
        static bool SegmentHitsBounds(double x0, double y0, double x1, double y1)
        {
            double t0 = 0, t1 = 1, dx = x1 - x0, dy = y1 - y0;
            double[] p = { -dx, dx, -dy, dy };
            double[] q = { x0 - boundsMinTX, boundsMaxTX - x0, y0 - boundsMinTY, boundsMaxTY - y0 };
            for (int i = 0; i < 4; i++)
            {
                if (p[i] == 0) { if (q[i] < 0) return false; continue; }
                double t = q[i] / p[i];
                if (p[i] < 0) { if (t > t1) return false; if (t > t0) t0 = t; }
                else { if (t < t0) return false; if (t < t1) t1 = t; }
            }
            return true;
        }

        // ───────────────────────── Dropdown ─────────────────────────

        static void AddName(string raw)
        {
            string name = raw?.Trim();
            if (string.IsNullOrEmpty(name)) return;
            if (Names.Add(name)) KnownLower.Add(name.ToLowerInvariant());
        }

        /// StreetScroll ke andar wale buttons ko names se dobara banata hai. true = ho gaya.
        bool RebuildStreetLists()
        {
            var suggestions = FindObjectsByType<UI_Suggestion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var contents = suggestions
                .Where(s => s != null && s.transform.parent != null && IsUnderStreetScroll(s.transform))
                .Select(s => s.transform.parent)
                .Distinct()
                .ToList();

            if (contents.Count == 0)
            {
                Log("StreetScroll list abhi scene mein nahi mili — 1 second baad dobara try.");
                return false;
            }

            foreach (var content in contents)
            {
                var items = content.GetComponentsInChildren<UI_Suggestion>(true)
                    .Where(s => s.transform.parent == content).ToList();
                if (items.Count == 0) continue;

                var template = items[0];

                // Scene ki purani list bhi shamil (pehli dafa)
                if (SceneNames.Count == 0)
                {
                    foreach (var item in items)
                    {
                        var t = item.GetComponentInChildren<TMP_Text>(true);
                        if (t == null) continue;
                        string n = t.text.Trim();
                        if (string.IsNullOrEmpty(n)) continue;
                        SceneNames.Add(n);
                        AddName(n);
                    }
                }

                // Map data aa chuka ho to sirf map boundary ke andar wali streets dikhao
                var all = downloadDone && InBoundsNames.Count > 0 ? InBoundsNames.ToList() : Names.ToList();

                for (int i = 0; i < all.Count; i++)
                {
                    UI_Suggestion s = i < items.Count ? items[i] : Instantiate(template, content);
                    s.name = "Street " + (i + 1);
                    s.gameObject.SetActive(true);
                    var t = s.GetComponentInChildren<TMP_Text>(true);
                    if (t != null) t.text = all[i];
                }

                for (int i = all.Count; i < items.Count; i++)
                    items[i].gameObject.SetActive(false);

                // Search ke liye items yaad rakho aur Street field par filter lagao
                filterItems.Clear();
                var allItems = content.GetComponentsInChildren<UI_Suggestion>(true)
                    .Where(s => s.transform.parent == content).ToList();
                for (int i = 0; i < all.Count && i < allItems.Count; i++)
                    filterItems.Add(new KeyValuePair<UI_Suggestion, string>(allItems[i], all[i]));

                HookSearch(template, content);

                rebuildCount++;
                Log($"Dropdown update #{rebuildCount}: kul {all.Count} streets " +
                    $"(map se {MapNames.Count}, purani list {SceneNames.Count}) " +
                    (downloadDone ? "| MAP DATA AA CHUKA" : "| map data abhi nahi aaya"));
            }

            return true;
        }

        // ───────────────────────── Search ─────────────────────────

        void HookSearch(UI_Suggestion template, Transform content)
        {
            if (template == null || template.InputFieldToAffect == null) return;

            streetField = template.InputFieldToAffect;
            streetScroll = content.GetComponentInParent<UnityEngine.UI.ScrollRect>(true);

            var section = streetField.GetComponentInParent<global::DashingDuck.Business.UI_BusinessSection>(true);
            lockReferenceField = section != null ? section.StreetNoIF : null;

            if (hookedFields.Add(streetField.GetInstanceID()))
            {
                streetField.onValueChanged.AddListener(OnStreetTextChanged);
                streetField.onSelect.AddListener(_ =>
                {
                    SyncStreetTyping();
                    ApplyFilter(streetField.text, true);
                });
                Log("Street search on: " + streetField.name);
            }

            SyncStreetTyping();

            ApplyFilter(streetField.text, true);
        }

        /// Street field scene mein Read Only hai (sirf list se chunne ke liye). Search ke liye typing
        /// on karte hain — lekin sirf jab section unlocked ho (Street Number field ki tarah). LockSection() ke baad
        /// Street Number read-only hota hai, to Street bhi read-only rehta hai.
        void SyncStreetTyping()
        {
            if (streetField == null) return;
            bool locked = lockReferenceField != null && lockReferenceField.readOnly;
            if (streetField.readOnly != locked)
            {
                streetField.readOnly = locked;
                Log($"Street field typing {(locked ? "OFF (section locked)" : "ON")}");
            }
        }

        void OnStreetTextChanged(string text)
        {
            // User khud type kar raha ho to list khol do (dropdown se chunne par nahi)
            if (streetField != null && streetField.isFocused && ParentScrollObject() is GameObject scrollGo &&
                !scrollGo.activeSelf)
                scrollGo.SetActive(true);

            ApplyFilter(text);
        }

        GameObject ParentScrollObject()
        {
            var first = filterItems.Count > 0 ? filterItems[0].Key : null;
            if (first != null && first.ParentScroll != null) return first.ParentScroll;
            return streetScroll != null ? streetScroll.gameObject : null;
        }

        /// Jo text likha hai, sirf woh streets dikhao jin ke naam mein woh text ho.
        /// showAllIfNoMatch: field khulne par (typing nahi) agar pehle se likha text (e.g. saved
        /// "Bridge Street") kisi street se match na kare to list khali na ho — saari streets dikhao.
        void ApplyFilter(string text, bool showAllIfNoMatch = false)
        {
            string q = (text ?? "").Trim();

            // Khali text, ya poora naam pehle se chuna hua ho -> saari streets
            bool showAll = q.Length == 0 ||
                           filterItems.Any(kv => string.Equals(kv.Value, q, StringComparison.OrdinalIgnoreCase));

            if (!showAll && showAllIfNoMatch &&
                !filterItems.Any(kv => kv.Value.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0))
                showAll = true;

            int shown = 0;
            foreach (var kv in filterItems)
            {
                if (kv.Key == null) continue;
                bool match = showAll || kv.Value.IndexOf(q, StringComparison.OrdinalIgnoreCase) >= 0;
                if (kv.Key.gameObject.activeSelf != match) kv.Key.gameObject.SetActive(match);
                if (match) shown++;
            }

            if (streetScroll != null && streetScroll.gameObject.activeInHierarchy)
            {
                Canvas.ForceUpdateCanvases();
                streetScroll.verticalNormalizedPosition = 1f;
            }

            Log($"Search '{q}': {shown} streets match");
        }

        static bool IsUnderStreetScroll(Transform t)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.name == StreetScrollName) return true;
            return false;
        }

        // ───────────────────────── Tile math ─────────────────────────

        static void LatLonToTile(double lat, double lon, int zoom, out int x, out int y)
        {
            double n = Math.Pow(2, zoom);
            double latRad = lat * Math.PI / 180.0;
            x = (int)Math.Floor((lon + 180.0) / 360.0 * n);
            y = (int)Math.Floor((1.0 - Math.Log(Math.Tan(latRad) + 1.0 / Math.Cos(latRad)) / Math.PI) / 2.0 * n);
        }

        static void TileToLatLon(int x, int y, int zoom, out double lat, out double lon)
        {
            double n = Math.Pow(2, zoom);
            lon = x / n * 360.0 - 180.0;
            lat = Math.Atan(Math.Sinh(Math.PI * (1 - 2 * y / n))) * 180.0 / Math.PI;
        }

        static void Log(string msg)
        {
            if (DebugLogs) Debug.Log($"[Streets] [{Time.realtimeSinceStartup:0.0}s] {msg}");
        }

        static void Warn(string msg) => Debug.LogWarning($"[Streets] [{Time.realtimeSinceStartup:0.0}s] {msg}");
    }
}
