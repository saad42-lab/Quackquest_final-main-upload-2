using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck
{
    /// <summary>
    /// While the user walks to a landmark, the landmark's own map image is hidden and a
    /// clean map pin (Resources/LandmarkNavPin) is shown at the same spot instead.
    /// Everything goes back to normal when the walk ends.
    /// </summary>
    public class LandmarkNavPin : MonoBehaviour
    {
        const string PinSpriteName = "LandmarkNavPin";
        const float PinHeightFactor = 1.0f; // pin height compared to the landmark image it replaces

        static LandmarkNavPin _instance;

        SpriteRenderer _renderer;
        Camera _cam;
        double _lat, _lon;
        bool _active;

        CustomIconMarker _hiddenMarker;
        readonly List<Graphic> _hiddenGraphics = new List<Graphic>();

        /// <summary>Hide the landmark at lat/lon and show the pin there.</summary>
        public static void Show(double lat, double lon)
        {
            Hide();

            if (_instance == null)
            {
                var sprite = Resources.Load<Sprite>(PinSpriteName);
                if (sprite == null)
                {
                    Debug.LogWarning("[LandmarkNavPin] Pin image not found (Resources/LandmarkNavPin).");
                    return;
                }

                var go = new GameObject("[LandmarkNavPin]");
                _instance = go.AddComponent<LandmarkNavPin>();
                _instance._renderer = go.AddComponent<SpriteRenderer>();
                _instance._renderer.sprite = sprite;
                _instance._renderer.sortingOrder = 50;
            }

            _instance._lat = lat;
            _instance._lon = lon;
            _instance._active = true;
            _instance.gameObject.SetActive(_instance.TryAttachToMarker());
        }

        /// <summary>Remove the pin and show the landmark image again.</summary>
        public static void Hide()
        {
            if (_instance == null) return;
            _instance._active = false;
            _instance.RestoreMarker();
            _instance.gameObject.SetActive(false);
        }

        bool TryAttachToMarker()
        {
            var marker = FindLandmarkMarker(_lat, _lon);
            if (marker == null)
            {
                Debug.LogWarning("[LandmarkNavPin] Landmark marker not found on the map.");
                return false;
            }

            // same size as the landmark image it replaces
            float imageHeight = 0f;
            var corners = new Vector3[4];
            foreach (var g in marker.GetComponentsInChildren<Graphic>(true))
            {
                if (!g.enabled || !g.gameObject.activeInHierarchy) continue;
                g.rectTransform.GetWorldCorners(corners);
                imageHeight = Mathf.Max(imageHeight, (corners[1] - corners[0]).magnitude);
            }
            float spriteHeight = _renderer.sprite.bounds.size.y;
            float height = imageHeight > 0f ? imageHeight * PinHeightFactor : 1f;
            transform.localScale = Vector3.one * (height / Mathf.Max(spriteHeight, 0.0001f));

            // pin tip on the landmark's spot
            transform.position = marker.transform.position;

            // hide the landmark image (and its click area) while walking to it
            foreach (var g in marker.GetComponentsInChildren<Graphic>(true))
            {
                if (!g.enabled) continue;
                g.enabled = false;
                _hiddenGraphics.Add(g);
            }
            _hiddenMarker = marker;
            return true;
        }

        void RestoreMarker()
        {
            foreach (var g in _hiddenGraphics)
                if (g != null) g.enabled = true;
            _hiddenGraphics.Clear();
            _hiddenMarker = null;
        }

        static CustomIconMarker FindLandmarkMarker(double lat, double lon)
        {
            const double eps = 0.000001;
            foreach (var m in FindObjectsByType<CustomIconMarker>(FindObjectsSortMode.None))
            {
                var info = m.Info;
                if (info == null) continue;
                bool same = System.Math.Abs(info.Latitude - lat) < eps && System.Math.Abs(info.Longitude - lon) < eps;
                bool swapped = System.Math.Abs(info.Latitude - lon) < eps && System.Math.Abs(info.Longitude - lat) < eps;
                if (same || swapped) return m;
            }
            return null;
        }

        void LateUpdate()
        {
            if (!_active) return;

            // the landmark marker was rebuilt by the map: hide the new one too
            if (_hiddenMarker == null)
            {
                _hiddenGraphics.Clear();
                if (!TryAttachToMarker()) return;
            }

            if (_cam == null) _cam = Camera.main;
            if (_cam != null) transform.rotation = _cam.transform.rotation; // always faces the camera, like a map pin
        }
    }
}
