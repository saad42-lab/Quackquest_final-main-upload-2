using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mapbox.Unity.Map;
using Mapbox.Unity.Utilities;
using Mapbox.Utils;
using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Historic trail (walking tour) only: draws the path the user has really walked as a gold line on the map.
    /// Starts when the trail starts (landmark QR scanned) and keeps growing while the user walks.
    /// The line starts fresh every time the scene loads.
    /// </summary>
    public class TrailPathRenderer : MonoBehaviour
    {
        public static TrailPathRenderer Instance { get; private set; }

        /// <summary>
        /// The line is drawn only after the user starts it in THIS session (landmark QR scanned, or
        /// "Scan to start tracking" in testing). Opening the scene never shows a line by itself.
        /// </summary>
        public static bool Recording;

        public static void StartRecording()
        {
            ClearSavedPath();
            Recording = true;
            if (Instance != null) Instance.ResetTrailCheck();
        }

        public static void StopRecording()
        {
            Recording = false;
            ClearSavedPath();
            if (Instance != null) Instance.CloseTrailCheck();
        }

        // ───────────── "Are you still on the trail?" (every hour while the trail is on) ─────────────

        [Header("Still on the trail? check")]
        [Tooltip("Ask every N minutes while the trail is on (testing phase: every minute)")]
        public float AskEveryMinutes = 60f;
        [Tooltip("No answer within N minutes = trail closes (testing phase: 30 seconds)")]
        public float AnswerTimeoutMinutes = 5f;

        System.DateTime _nextAskUtc;
        System.DateTime _answerDeadlineUtc;
        bool _waitingForAnswer;

        static bool TestingPhase =>
            CitySimulatorUIManager.Instance != null && CitySimulatorUIManager.Instance.LandmarkTestingPhase;

        float AskMinutes => TestingPhase ? 1f : AskEveryMinutes;
        float TimeoutMinutes => TestingPhase ? 0.5f : AnswerTimeoutMinutes;

        void ResetTrailCheck()
        {
            _waitingForAnswer = false;
            _nextAskUtc = System.DateTime.UtcNow.AddMinutes(AskMinutes);
        }

        void CloseTrailCheck()
        {
            if (_waitingForAnswer)
                CitySimulatorUIManager.Instance?.GetConfirmUI()?.SetUI_Confirm(null, "", false); // hide the question
            _waitingForAnswer = false;
        }

        void UpdateTrailCheck()
        {
            var now = System.DateTime.UtcNow; // real time: also counts while the app was in the background

            if (_waitingForAnswer)
            {
                if (now >= _answerDeadlineUtc)
                {
                    CloseTrailCheck();
                    CloseTrail("No answer, so your trail was closed.\nScan a landmark to start a new trail.");
                }
                return;
            }

            if (now < _nextAskUtc) return;

            var confirmUI = CitySimulatorUIManager.Instance != null ? CitySimulatorUIManager.Instance.GetConfirmUI() : null;
            if (confirmUI == null) { ResetTrailCheck(); return; }

            _waitingForAnswer = true;
            _answerDeadlineUtc = now.AddMinutes(TimeoutMinutes);
            confirmUI.SetUI_YesNo(stillOn =>
            {
                if (!_waitingForAnswer) return;
                _waitingForAnswer = false;
                if (stillOn) ResetTrailCheck(); // ask again in an hour
                else CloseTrail("Your trail was closed.\nScan a landmark to start a new trail.");
            }, "Are you still on the trail?", "Historic Trail");
        }

        void CloseTrail(string message)
        {
            HistoricLandmarks.EndTrail(); // stops recording, removes the line, camera back to the map
            CitySimulatorUIManager.Instance?.GetConfirmUI()?.SetUI_Confirm(null, message, true, "Historic Trail", "Close");
        }

        [Tooltip("Gold / yellow line of the walked trail")]
        public Color LineColor = new Color(1f, 0.80f, 0.15f, 1f);
        public float LineWidth = 0.22f;
        [Tooltip("A new point is added after the user has moved this many meters")]
        public float MinStepMeters = 3f;
        [Tooltip("Bigger moves are GPS jumps, not walking: they are not drawn")]
        public float MaxStepMeters = 200f;
        public int MaxPoints = 3000;

        const string PrefsPrefix = "TrailPath_";

        AbstractMap _map;
        LineRenderer _line;
        readonly List<Vector2d> _points = new List<Vector2d>();
        string _loadedKey;
        float _nextCheck;
        bool _trailActive;
        int _unsaved;

        /// <summary>Called by the navigation manager: one trail line per map scene.</summary>
        public static void Ensure(AbstractMap map)
        {
            if (Instance != null) return;
            Recording = false;
            var go = new GameObject("[TrailPath]");
            var trail = go.AddComponent<TrailPathRenderer>();
            trail._map = map;
        }

        /// <summary>A new trail starts: forget the old walked path.</summary>
        public static void ClearSavedPath()
        {
            PlayerPrefs.DeleteKey(Key());
            if (Instance != null)
            {
                Instance._points.Clear();
                Instance._loadedKey = Key();
                Instance.Redraw();
            }
        }

        static string Key()
        {
            var user = SupabaseManager.Instance != null ? SupabaseManager.Instance.SupabaseClient?.Auth.CurrentUser : null;
            return PrefsPrefix + (user != null ? user.Id : "guest");
        }

        void Awake()
        {
            Instance = this;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.startWidth = _line.endWidth = LineWidth;
            _line.numCornerVertices = 4;
            _line.numCapVertices = 4;
            _line.positionCount = 0;
            _line.startColor = _line.endColor = LineColor;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;

            // same kind of material as the navigation line, coloured gold
            var navLine = TreasureNavigationManager.Instance != null
                ? TreasureNavigationManager.Instance.GetComponent<LineRenderer>()
                : null;
            Material baseMat = navLine != null ? navLine.sharedMaterial : null;
            var mat = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
            mat.color = LineColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", LineColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", LineColor);
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", LineColor * 1.5f);
            }
            _line.material = mat;
        }

        void OnDestroy()
        {
            Save();
            if (Instance == this) Instance = null;
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) Save();
        }

        void Update()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                _nextCheck = Time.unscaledTime + 1f;

                // user logged in / changed → load their path
                string key = Key();
                if (key != _loadedKey) Load(key);

            }

            if (!Recording)
            {
                if (_line.positionCount > 0) _line.positionCount = 0;
                return;
            }

            UpdateTrailCheck();
            if (!Recording) return; // trail was just closed

            RecordPosition();
            Redraw(); // map can move/zoom, so positions are worked out again every frame
        }

        void RecordPosition()
        {
            var gps = GPSManager.Instance;
            if (gps == null) return;

            double lat = gps.CurrentLatitude, lon = gps.CurrentLongitude;
            if (lat == 0 && lon == 0) return; // no GPS yet

            var now = new Vector2d(lat, lon);
            if (_points.Count == 0)
            {
                _points.Add(now);
                _unsaved++;
                return;
            }

            double step = Meters(_points[_points.Count - 1], now);
            if (step < MinStepMeters) return;

            if (step > MaxStepMeters)
            {
                // GPS jump: start drawing again from here, without a straight line across the map
                _points[_points.Count - 1] = now;
                return;
            }

            _points.Add(now);
            if (_points.Count > MaxPoints) _points.RemoveAt(0);

            if (++_unsaved >= 10) Save();
        }

        void Redraw()
        {
            if (_line == null) return;
            if (_map == null) _map = FindFirstObjectByType<AbstractMap>();
            if (_map == null || _points.Count < 2)
            {
                _line.positionCount = 0;
                return;
            }

            // last point follows the user so the line touches the duck
            var gps = GPSManager.Instance;
            int count = _points.Count + (gps != null ? 1 : 0);
            if (_line.positionCount != count) _line.positionCount = count;

            for (int i = 0; i < _points.Count; i++)
                _line.SetPosition(i, ToWorld(_points[i]));

            if (gps != null)
                _line.SetPosition(_points.Count, ToWorld(new Vector2d(gps.CurrentLatitude, gps.CurrentLongitude)));
        }

        Vector3 ToWorld(Vector2d latLon)
        {
            var p = Conversions.GeoToWorldPosition(latLon.x, latLon.y, _map.CenterMercator, _map.WorldRelativeScale)
                .ToVector3xz();
            p.y += 0.05f; // just above the road and the navigation line
            return p;
        }

        // ───────────── save / load (per user) ─────────────

        void Save()
        {
            if (string.IsNullOrEmpty(_loadedKey) || _unsaved == 0) return;
            _unsaved = 0;

            var sb = new StringBuilder(_points.Count * 24);
            foreach (var p in _points)
            {
                sb.Append(p.x.ToString("0.000000", CultureInfo.InvariantCulture)).Append(',')
                  .Append(p.y.ToString("0.000000", CultureInfo.InvariantCulture)).Append(';');
            }
            PlayerPrefs.SetString(_loadedKey, sb.ToString());
            PlayerPrefs.Save();
        }

        void Load(string key)
        {
            Save(); // keep the previous user's path
            _loadedKey = key;
            _points.Clear();

            // scene (re)loaded → the old gold line is removed, a new one starts from here
            PlayerPrefs.DeleteKey(key);
            _unsaved = 0;
        }

        static double Meters(Vector2d a, Vector2d b)
        {
            const double R = 6371000.0;
            double dLat = (b.x - a.x) * Mathf.Deg2Rad;
            double dLon = (b.y - a.y) * Mathf.Deg2Rad;
            double s = System.Math.Sin(dLat / 2) * System.Math.Sin(dLat / 2) +
                       System.Math.Cos(a.x * Mathf.Deg2Rad) * System.Math.Cos(b.x * Mathf.Deg2Rad) *
                       System.Math.Sin(dLon / 2) * System.Math.Sin(dLon / 2);
            return R * 2 * System.Math.Atan2(System.Math.Sqrt(s), System.Math.Sqrt(1 - s));
        }
    }
}
