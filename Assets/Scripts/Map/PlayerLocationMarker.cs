using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Google Maps-style blue location marker for the player on the Mapbox map.
    /// Flat on the ground, rotates with GPS heading via parent transform.
    /// </summary>
    public class PlayerLocationMarker : MonoBehaviour
    {
        [SerializeField] SpriteRenderer iconRenderer;
        [SerializeField] Transform pulseRing;
        [SerializeField] float pulseSpeed = 1.6f;
        [SerializeField] float pulseMinScale = 0.85f;
        [SerializeField] float pulseMaxScale = 1.35f;

        Material _pulseMat;
        Color _pulseBaseColor;

        public static PlayerLocationMarker Create(
            Transform parent,
            Sprite icon,
            Sprite iconChild,
            float worldSize,
            float heightOffset)
        {
            var root = new GameObject("PlayerLocationMarker");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(0.2f, heightOffset, -1.08f);
            // Flat on map XZ; parent Y rotation = heading
            root.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            root.transform.localScale = Vector3.one * worldSize;

            var marker = root.AddComponent<PlayerLocationMarker>();

            // Soft accuracy / pulse ring (behind icon)
            var pulseGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pulseGo.name = "PulseRing";
            pulseGo.GetComponent<MeshRenderer>().enabled = false;
            UnityEngine.Object.Destroy(pulseGo.GetComponent<Collider>());
            pulseGo.transform.SetParent(root.transform, false);
            pulseGo.transform.localPosition = new Vector3(0f, 0f, 0.02f);
            pulseGo.transform.localRotation = Quaternion.identity;
            pulseGo.transform.localScale = Vector3.one * 1.15f;

            var pulseMr = pulseGo.GetComponent<MeshRenderer>();
            var shader = Shader.Find("Sprites/Default")
                         ?? Shader.Find("Unlit/Transparent")
                         ?? Shader.Find("Universal Render Pipeline/Unlit");
            var pulseMat = new Material(shader);
            pulseMat.color = new Color(0.26f, 0.52f, 0.96f, 0.28f);
            pulseMr.sharedMaterial = pulseMat;
            pulseMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pulseMr.receiveShadows = false;

            // Main Google-style icon
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(root.transform, false);
            iconGo.transform.localPosition = new Vector3(0f, 0f, -0.02f);
            iconGo.transform.localRotation = Quaternion.identity;
           // iconGo.transform.localScale = Vector3.one;
            iconGo.transform.localScale = new Vector3(0.5f,0.6f,0.6f);

            var sr = iconGo.AddComponent<SpriteRenderer>();
            sr.sprite = icon;
            sr.sortingOrder = 100;
            sr.color = Color.white;

            // ==========================================
            // Icon ka Child GameObject create karna
            // ==========================================
            var iconChildGo = new GameObject("IconChild");
            iconChildGo.transform.SetParent(iconGo.transform, false);
            iconChildGo.transform.localPosition = new Vector3(0f, -2.84f, -0.01f);
            iconChildGo.transform.localRotation = Quaternion.Euler(0f, 0f,0f);
            iconChildGo.transform.localScale = new Vector3(0.78f, 0.8f, 0.8f);

            // Agar Child Object pe bhi koi Sprite ya component chahiye:
            var childSr = iconChildGo.AddComponent<SpriteRenderer>();
            childSr.sprite = iconChild;
            childSr.sortingOrder = 101;
            childSr.color = Color.white;
            // ==========================================

            marker.iconRenderer = sr;
            marker.pulseRing = pulseGo.transform;
            marker._pulseMat = pulseMat;
            marker._pulseBaseColor = pulseMat.color;

            return marker;
        }

        void Update()
        {
            if (pulseRing == null) return;

            float t = (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f;
            float scale = Mathf.Lerp(pulseMinScale, pulseMaxScale, t);
            pulseRing.localScale = Vector3.one * (1.15f * scale);

            if (_pulseMat != null)
            {
                var c = _pulseBaseColor;
                c.a = Mathf.Lerp(0.32f, 0.08f, t);
                _pulseMat.color = c;
            }
        }
    }
}
