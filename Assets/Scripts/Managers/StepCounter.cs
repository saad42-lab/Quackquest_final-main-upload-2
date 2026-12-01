using System.Collections.Generic;
using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Counts the user's walking steps WITHOUT any permission:
    /// it reads the phone's accelerometer (no permission needed on Android or iPhone) and finds
    /// the up-down bump of every step. Works while the app is open (same as GPS tracking).
    ///
    /// In the editor / Use Test Location (no real phone movement) steps come from the distance
    /// moved: 0.762 m = 1 step.
    ///
    /// Sessions: Begin("coin id") when tracking starts, Take("coin id") when it is claimed.
    /// </summary>
    public class StepCounter : MonoBehaviour
    {
        public const double MetersPerStep = 0.762;

        public static StepCounter Instance { get; private set; }

        /// <summary>All steps counted since the app started.</summary>
        public static long TotalSteps => Instance != null ? Instance._total : 0;

        // step detection (values in g)
        const float StepUp = 0.12f;          // bump above the average = foot hits the ground
        const float StepReset = 0.04f;       // must drop back below this before the next step
        const float MinStepSeconds = 0.28f;  // faster than ~3.5 steps/s is shaking, not walking
        const float MaxStepSeconds = 2.0f;   // slower = not walking

        long _total;
        float _smooth = 1f, _gravity = 1f;
        bool _armed = true;
        float _lastStepTime = -10f;
        int _pendingSteps;                   // first steps are only counted once walking is confirmed

        // editor / test location: steps from GPS distance
        double _lastLat, _lastLon, _metersCarry;
        bool _hasLast;

        readonly Dictionary<string, long> _sessionStart = new Dictionary<string, long>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Create()
        {
            if (Instance != null) return;
            var go = new GameObject("[StepCounter]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<StepCounter>();
        }

        /// <summary>Start counting steps for a coin / landmark.</summary>
        public static void Begin(string key)
        {
            if (Instance == null || string.IsNullOrEmpty(key)) return;
            Instance._sessionStart[key] = Instance._total;
        }

        /// <summary>Steps since Begin(key) (0 if it never began). The session is closed.</summary>
        public static int Take(string key)
        {
            if (Instance == null || string.IsNullOrEmpty(key)) return 0;
            if (!Instance._sessionStart.TryGetValue(key, out var start)) return 0;
            Instance._sessionStart.Remove(key);
            return (int)System.Math.Max(0, Instance._total - start);
        }

        public static int EstimateFromMeters(double meters) =>
            meters > 0 ? (int)System.Math.Round(meters / MetersPerStep) : 0;

        bool UseGpsSteps
        {
            get
            {
#if UNITY_EDITOR
                return true;
#else
                var gps = GPSManager.Instance;
                return !SystemInfo.supportsAccelerometer || (gps != null && gps.UsingTestLocation);
#endif
            }
        }

        void Update()
        {
            if (UseGpsSteps) CountFromGps();
            else CountFromAccelerometer();
        }

        void CountFromAccelerometer()
        {
            float g = Input.acceleration.magnitude; // 1 = standing still
            if (g <= 0.01f) return;                 // no sensor data yet

            _smooth = Mathf.Lerp(_smooth, g, 0.25f);    // remove small shakes
            _gravity = Mathf.Lerp(_gravity, g, 0.02f);  // slow average
            float bump = _smooth - _gravity;

            float now = Time.unscaledTime;
            if (now - _lastStepTime > MaxStepSeconds) _pendingSteps = 0; // stopped walking

            if (_armed && bump > StepUp && now - _lastStepTime >= MinStepSeconds)
            {
                _armed = false;
                bool walking = now - _lastStepTime <= MaxStepSeconds;
                _lastStepTime = now;

                // need 4 steps in a row before counting (a single bump is not a walk)
                _pendingSteps++;
                if (_pendingSteps == 4) _total += 4;
                else if (_pendingSteps > 4 && walking) _total++;
            }
            else if (!_armed && bump < StepReset)
            {
                _armed = true;
            }
        }

        void CountFromGps()
        {
            var gps = GPSManager.Instance;
            if (gps == null) return;

            double lat = gps.CurrentLatitude, lon = gps.CurrentLongitude;
            if (lat == 0 && lon == 0) return;

            if (!_hasLast) { _lastLat = lat; _lastLon = lon; _hasLast = true; return; }

            double step = Meters(_lastLat, _lastLon, lat, lon);
            if (step < 0.3) return;
            _lastLat = lat; _lastLon = lon;
            if (step > 200) return; // GPS jump

            _metersCarry += step;
            while (_metersCarry >= MetersPerStep)
            {
                _metersCarry -= MetersPerStep;
                _total++;
            }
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
