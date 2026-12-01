using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// One historic landmark a user has scanned (table "Landmark_scans", shown in the user's pouch).
    /// </summary>
    [Table("Landmark_scans")]
    public class LandmarkScanModel : BaseModel
    {
        [PrimaryKey("uuid", false)]
        public string uuid { get; set; }

        [Column("user_id")]
        public string user_id { get; set; }

        /// <summary>The landmark's CustomIconInfo.ImageIndex (unique per landmark).</summary>
        [Column("landmark_id")]
        public string landmark_id { get; set; }

        [Column("landmark_name")]
        public string landmark_name { get; set; }

        [Column("scanned_at")]
        public DateTimeOffset? scanned_at { get; set; }

        /// <summary>Meters walked to this landmark (shown on the leaderboard).</summary>
        [Column("distance_walked")]
        public double distance_walked { get; set; }

        /// <summary>Walking steps to this landmark.</summary>
        [Column("steps")]
        public int steps { get; set; }
    }

    /// <summary>What a landmark's QR code contains.</summary>
    [Serializable]
    public class LandmarkQRData
    {
        public string Type = HistoricLandmarks.QRType;
        public string LandmarkID;
        public string LandmarkName;
    }

    /// <summary>
    /// Historic landmarks = the admin's custom map icons (only the admin can add them).
    /// - Every landmark has a QR code (admin shares it from the landmark's detail popup).
    /// - A user scans the QR -> the landmark is saved to the user's pouch.
    /// - The first landmark scan starts the user's trail (used by the landmark popup button).
    /// </summary>
    public static class HistoricLandmarks
    {
        public const string QRType = "landmark";
        const string TrailPrefsPrefix = "TrailActive_";

        public static string GetLandmarkId(CustomIconInfo info) => info?.ImageIndex;

        /// <summary>Landmark name = admin's "Detail" (e.g. "Old Fort"); falls back to the Hint.</summary>
        public static string GetLandmarkName(CustomIconInfo info)
        {
            if (info == null) return "Historic landmark";
            if (!string.IsNullOrWhiteSpace(info.Detail)) return info.Detail.Trim();
            if (!string.IsNullOrWhiteSpace(info.Hint)) return info.Hint.Trim();
            return "Historic landmark";
        }

        /// <summary>Landmark description = admin's "Hint". Shown only after the QR has been scanned.</summary>
        public static string GetLandmarkDescription(CustomIconInfo info) =>
            info != null && !string.IsNullOrWhiteSpace(info.Detail) && !string.IsNullOrWhiteSpace(info.Hint)
                ? info.Hint.Trim()
                : "";

        // ───────────── QR ─────────────

        public static string BuildQRPayload(CustomIconInfo info)
        {
            return JsonUtility.ToJson(new LandmarkQRData
            {
                LandmarkID = GetLandmarkId(info),
                LandmarkName = GetLandmarkName(info)
            });
        }

        public static bool TryParseQR(string qrText, out LandmarkQRData data)
        {
            data = null;
            if (string.IsNullOrEmpty(qrText) || !qrText.Contains("\"LandmarkID\"")) return false;

            try
            {
                data = JsonUtility.FromJson<LandmarkQRData>(qrText);
            }
            catch
            {
                data = null;
            }

            return data != null && data.Type == QRType && !string.IsNullOrEmpty(data.LandmarkID);
        }

        /// <summary>Finds the landmark (admin custom icon) for a scanned QR.</summary>
        public static CustomIconInfo FindLandmark(string landmarkId)
        {
            if (string.IsNullOrEmpty(landmarkId) || Gameplay.CustomIconInfoDataList == null) return null;
            foreach (var info in Gameplay.CustomIconInfoDataList)
                if (info != null && info.ImageIndex == landmarkId)
                    return info;
            return null;
        }

        // ───────────── Pouch (Supabase) ─────────────

        /// <summary>Saves the landmark to the current user's pouch.</summary>
        public static async Task<global::DashingDuck.Enums.ScanResult> ScanLandmark(string landmarkId, string landmarkName,
            double distanceWalked = 0, int steps = 0)
        {
            var client = SupabaseManager.Instance != null ? SupabaseManager.Instance.SupabaseClient : null;
            var user = client?.Auth.CurrentUser;
            if (user == null || string.IsNullOrEmpty(landmarkId)) return global::DashingDuck.Enums.ScanResult.Failed;

            try
            {
                var existing = await client
                    .From<LandmarkScanModel>()
                    .Where(x => x.user_id == user.Id && x.landmark_id == landmarkId)
                    .Get();

                if (existing.Models.Count > 0)
                {
                    // walked to it again -> add the new distance
                    if (distanceWalked > 0 || steps > 0)
                    {
                        var row = existing.Models[0];
                        row.distance_walked += Math.Max(0, distanceWalked);
                        row.steps += Math.Max(0, steps);
                        try { await client.From<LandmarkScanModel>().Update(row); }
                        catch (Exception e) { Debug.LogWarning("[Landmarks] Distance update failed: " + e.Message); }
                    }
                    return global::DashingDuck.Enums.ScanResult.AlreadyScanned;
                }

                await client.From<LandmarkScanModel>().Insert(new LandmarkScanModel
                {
                    uuid = Guid.NewGuid().ToString(),
                    user_id = user.Id,
                    landmark_id = landmarkId,
                    landmark_name = landmarkName,
                    scanned_at = DateTimeOffset.UtcNow,
                    distance_walked = Math.Max(0, distanceWalked),
                    steps = Math.Max(0, steps)
                });

                return global::DashingDuck.Enums.ScanResult.Success;
            }
            catch (Exception e)
            {
                Debug.LogError("[Landmarks] Scan save failed: " + e.Message);
                return global::DashingDuck.Enums.ScanResult.Failed;
            }
        }

        /// <summary>All landmarks the current user has scanned (newest first).</summary>
        public static async Task<List<LandmarkScanModel>> GetMyScans()
        {
            var client = SupabaseManager.Instance != null ? SupabaseManager.Instance.SupabaseClient : null;
            var user = client?.Auth.CurrentUser;
            if (user == null) return new List<LandmarkScanModel>();

            try
            {
                var response = await client
                    .From<LandmarkScanModel>()
                    .Where(x => x.user_id == user.Id)
                    .Order(x => x.scanned_at, global::Supabase.Postgrest.Constants.Ordering.Descending)
                    .Get();
                return response.Models;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Landmarks] Could not load scanned landmarks: " + e.Message);
                return new List<LandmarkScanModel>();
            }
        }

        // ───────────── Testing phase: walk to the landmark instead of scanning ─────────────

        public const string NavIdPrefix = "landmark:";

        /// <summary>Draws the walking trail from the user's location to the landmark (same as coin tracking).</summary>
        /// <summary>
        /// Testing phase: no route line and no auto walk. The user walks to the landmark himself
        /// (W/A/S/D in the editor); reaching it counts as scanning its QR (+ distance walked).
        /// Coin/treasure navigation is not used for this.
        /// </summary>
        public static void StartTrailTo(CustomIconInfo landmark)
        {
            if (landmark == null) return;

            var target = new TreasureInfo
            {
                TreasureID = NavIdPrefix + GetLandmarkId(landmark),
                TreasureName = GetLandmarkName(landmark),
                Address = landmark.Address,
                Latitude = landmark.Latitude,
                Longitude = landmark.Longitude
            };

            LandmarkWalkWatcher.Watch(target);
        }

        public static bool IsLandmarkNavTarget(TreasureInfo info) =>
            info != null && !string.IsNullOrEmpty(info.TreasureID) && info.TreasureID.StartsWith(NavIdPrefix);

        /// <summary>Reached the landmark → same as scanning its QR (added to pouch, trail starts) + distance walked.</summary>
        // what the user walked to the landmark, saved together with the scan
        static string _pendingId;
        static double _pendingMeters;
        static int _pendingSteps;

        /// <summary>Distance / steps of the walk to this landmark (once), for the QR scan that follows.</summary>
        public static bool TakePendingArrival(string landmarkId, out double meters, out int steps)
        {
            meters = 0; steps = 0;
            if (string.IsNullOrEmpty(_pendingId) || _pendingId != landmarkId) return false;
            meters = _pendingMeters; steps = _pendingSteps;
            _pendingId = null;
            return true;
        }

        /// <summary>
        /// Reached the landmark → popup with its name, distance travelled and steps, and a "Scan Now" button.
        /// Scan Now opens the QR camera (testing phase: the scan is simulated). The description is shown after the scan.
        /// </summary>
        public static void OnArrivedAtLandmark(TreasureInfo navTarget, double distanceMeters, int steps = 0)
        {
            string landmarkId = navTarget.TreasureID.Substring(NavIdPrefix.Length);
            var landmark = FindLandmark(landmarkId);
            string name = landmark != null ? GetLandmarkName(landmark) : navTarget.TreasureName;

            _pendingId = landmarkId;
            _pendingMeters = distanceMeters;
            _pendingSteps = steps;

            var confirmUI = CitySimulatorUIManager.Instance != null ? CitySimulatorUIManager.Instance.GetConfirmUI() : null;
            if (confirmUI == null) return;

            string msg = $"You have reached {name}!\n\nDistance travelled: {FormatDistance(distanceMeters)}\nSteps: {steps:N0}\n\n" +
                         "Scan the QR code here to add it to your pouch.";

            confirmUI.SetUI_Confirm(ok =>
            {
                if (!ok) return;
                if (TestingPhase)
                {
                    // can't scan on the computer: act as if this landmark's QR was scanned
                    TakePendingArrival(landmarkId, out var m, out var s);
                    QRScanner.Instance?.SimulateLandmarkScan(landmarkId, name, m, s);
                }
                else
                {
                    QRScanner.Instance?.StartLandmarkScan();
                }
            }, msg, true, name, "Scan Now");
        }

        static bool TestingPhase =>
            CitySimulatorUIManager.Instance != null && CitySimulatorUIManager.Instance.LandmarkTestingPhase;

        /// <summary>Total meters + steps walked to landmarks, per user id (leaderboard).</summary>
        public static async Task<Dictionary<string, (double meters, long steps)>> GetStatsByUser()
        {
            var result = new Dictionary<string, (double meters, long steps)>();
            var client = SupabaseManager.Instance != null ? SupabaseManager.Instance.SupabaseClient : null;
            if (client == null) return result;

            try
            {
                var response = await client.From<LandmarkScanModel>().Get();
                foreach (var row in response.Models)
                {
                    if (string.IsNullOrEmpty(row.user_id)) continue;
                    result.TryGetValue(row.user_id, out var sum);
                    double meters = Math.Max(0, row.distance_walked);
                    long steps = Math.Max(0, row.steps); // real counted steps only (distance can include driving)
                    result[row.user_id] = (sum.meters + meters, sum.steps + steps);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Landmarks] Could not load landmark distances: " + e.Message);
            }

            return result;
        }

        public static string FormatDistance(double meters)
        {
            if (meters <= 0) return "0 mi";
            double miles = meters / 1609.344;
            return miles < 0.01 ? $"{meters:0} m" : $"{miles:0.00} mi";
        }

        // ───────────── Trail status (start / next) ─────────────

        static string TrailKey()
        {
            var user = SupabaseManager.Instance != null ? SupabaseManager.Instance.SupabaseClient?.Auth.CurrentUser : null;
            return TrailPrefsPrefix + (user != null ? user.Id : "guest");
        }

        /// <summary>True once the user has scanned a landmark (their trail has started).</summary>
        public static bool IsTrailActive => PlayerPrefs.GetInt(TrailKey(), 0) == 1;

        /// <summary>Trail closed (user said "No" / didn't answer): next landmark scan starts a new trail.</summary>
        public static void EndTrail()
        {
            PlayerPrefs.SetInt(TrailKey(), 0);
            PlayerPrefs.Save();
            LandmarkWalkWatcher.Cancel();
            TrailPathRenderer.StopRecording();
            Debug.Log("[Landmarks] Trail closed");
        }

        public static void StartTrail()
        {
            PlayerPrefs.SetInt(TrailKey(), 1);
            PlayerPrefs.Save();
            Debug.Log("[Landmarks] Trail started");
        }
    }

    /// <summary>Testing phase: waits until the user has walked to the landmark, counting the meters walked.</summary>
    public class LandmarkWalkWatcher : MonoBehaviour
    {
        const float ArrivalMeters = 20f;

        static LandmarkWalkWatcher _instance;
        TreasureInfo _target;
        double _lat, _lon;
        double _walked;
        double _lastLat, _lastLon;

        // camera follows the duck (navigation view) until the landmark is reached, then goes back
        MapCamera2 _mapCamera;
        bool _cameraFollowing;
        Vector3 _savedCamPos;
        Quaternion _savedCamRot;

        /// <summary>Stop walking to the landmark (trail closed): camera goes back to the map view.</summary>
        public static void Cancel()
        {
            if (_instance == null) return;
            _instance._target = null;
            _instance.StopCameraFollow();
            LandmarkNavPin.Hide(); // landmark image back on the map
            LandmarkTreasureHider.ShowTreasures(); // treasures back on the map
        }

        public static void Watch(TreasureInfo target)
        {
            if (_instance == null)
                _instance = new GameObject("[LandmarkWalkWatcher]").AddComponent<LandmarkWalkWatcher>();
            _instance.Begin(target);
        }

        void Begin(TreasureInfo target)
        {
            var gps = GPSManager.Instance;
            if (gps == null) { Debug.LogWarning("[Landmarks] No GPS in this scene."); return; }

            _target = target;
            _lastLat = gps.CurrentLatitude;
            _lastLon = gps.CurrentLongitude;
            _walked = 0;
            StepCounter.Begin(target.TreasureID); // count steps until the landmark is reached

            // some landmarks were saved with lat/lon swapped: use the order that is near the user
            _lat = target.Latitude; _lon = target.Longitude;
            if (System.Math.Abs(_lon) <= 90 &&
                Meters(_lastLat, _lastLon, _lon, _lat) < Meters(_lastLat, _lastLon, _lat, _lon))
            {
                var t = _lat; _lat = _lon; _lon = t;
            }

            StartCameraFollow();

            // the landmark's image is replaced by a map pin while walking to it
            LandmarkNavPin.Show(target.Latitude, target.Longitude);
            LandmarkTreasureHider.HideTreasures(); // no treasures on the map while walking to the landmark

            // new walk: remove the old gold path and draw the new one while walking (also in the tracking view)
            TrailPathRenderer.StartRecording();

            Debug.Log($"[Landmarks] Testing: walk to {target.TreasureName} ({_lat}, {_lon}) with W/A/S/D - " +
                      $"{Meters(_lastLat, _lastLon, _lat, _lon):0} m away");
        }

        void Update()
        {
            if (_target == null) return;
            var gps = GPSManager.Instance;
            if (gps == null) return;

            double lat = gps.CurrentLatitude, lon = gps.CurrentLongitude;
            double step = Meters(_lastLat, _lastLon, lat, lon);
            if (step >= 0.5)
            {
                if (step < 200) _walked += step; // bigger = GPS jump, not walking
                _lastLat = lat; _lastLon = lon;
            }

            if (Meters(lat, lon, _lat, _lon) <= ArrivalMeters)
            {
                var arrived = _target;
                _target = null;
                StopCameraFollow();
                LandmarkNavPin.Hide(); // landmark image back on the map
                LandmarkTreasureHider.ShowTreasures(); // treasures back on the map
                TrailPathRenderer.StopRecording(); // reached the landmark → the gold line of this walk is removed
                Debug.Log($"[Landmarks] Reached {arrived.TreasureName}, walked {_walked:0} m");
                int steps = StepCounter.Take(arrived.TreasureID); // only real walking steps
                HistoricLandmarks.OnArrivedAtLandmark(arrived, _walked, steps);
            }
        }

        void StartCameraFollow()
        {
            if (_cameraFollowing) return; // clicked again while walking: keep the first saved view

            _mapCamera = TreasureNavigationManager.Instance != null ? TreasureNavigationManager.Instance.mapCamera : null;
            if (_mapCamera == null) _mapCamera = FindFirstObjectByType<MapCamera2>();
            if (_mapCamera == null || Camera.main == null) return;

            _savedCamPos = Camera.main.transform.position;
            _savedCamRot = Camera.main.transform.rotation;
            _mapCamera.EnableNavigation();
            _cameraFollowing = true;
        }

        void StopCameraFollow()
        {
            if (!_cameraFollowing || _mapCamera == null) return;
            _cameraFollowing = false;
            _mapCamera.DisableNavigation();
            _mapCamera.RestoreCamera(_savedCamPos, _savedCamRot);
        }

        static double Meters(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 6371000.0;
            double dLat = (lat2 - lat1) * Mathf.Deg2Rad, dLon = (lon2 - lon1) * Mathf.Deg2Rad;
            double s = System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
                       System.Math.Cos(lat1 * Mathf.Deg2Rad) * System.Math.Cos(lat2 * Mathf.Deg2Rad) *
                       System.Math.Sin(dLon / 2) * System.Math.Sin(dLon / 2);
            return R * 2 * System.Math.Atan2(System.Math.Sqrt(s), System.Math.Sqrt(1 - s));
        }
    }
}
