using System.Collections.Generic;
using DashingDuck.UI;
using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// While the user walks to a landmark, all treasure markers are hidden from the map
    /// (also ones that appear during the walk). When the walk ends or is stopped they come back.
    /// </summary>
    public class LandmarkTreasureHider : MonoBehaviour
    {
        static LandmarkTreasureHider _instance;
        readonly List<GameObject> _hidden = new List<GameObject>();
        float _nextCheck;

        /// <summary>Hide every treasure marker on the map.</summary>
        public static void HideTreasures()
        {
            if (_instance == null)
            {
                var go = new GameObject("[LandmarkTreasureHider]");
                _instance = go.AddComponent<LandmarkTreasureHider>();
            }
            _instance.gameObject.SetActive(true);
            _instance.HideActiveTreasures();
        }

        /// <summary>Show again the treasure markers that were hidden.</summary>
        public static void ShowTreasures()
        {
            if (_instance == null) return;
            foreach (var go in _instance._hidden)
                if (go != null) go.SetActive(true);
            _instance._hidden.Clear();
            _instance.gameObject.SetActive(false); // stop watching for new treasures
        }

        void HideActiveTreasures()
        {
            foreach (var icon in FindObjectsByType<CustomTreasureIcon>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var go = icon.gameObject;
                go.SetActive(false);
                _hidden.Add(go);
            }
        }

        void Update()
        {
            // treasures loaded/refreshed during the walk are hidden too
            if (Time.unscaledTime < _nextCheck) return;
            _nextCheck = Time.unscaledTime + 0.5f;
            HideActiveTreasures();
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
