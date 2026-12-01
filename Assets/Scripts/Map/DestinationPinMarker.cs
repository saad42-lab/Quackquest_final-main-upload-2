using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Keeps the destination pin facing the camera like a Google Maps marker.
    /// </summary>
    public class DestinationPinMarker : MonoBehaviour
    {
        [SerializeField] Transform visualRoot;
        Camera _cam;

        void Awake()
        {
            if (visualRoot == null)
            {
                var canvas = transform.Find("Canvas");
                visualRoot = canvas != null ? canvas : transform;
            }

            _cam = Camera.main;
        }

        void LateUpdate()
        {
            if (_cam == null)
                _cam = Camera.main;

            if (_cam == null || visualRoot == null)
                return;

            // Screen-align the pin so the teardrop always reads as a map marker
            visualRoot.rotation = _cam.transform.rotation;
        }
    }
}
