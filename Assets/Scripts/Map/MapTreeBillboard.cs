using UnityEngine;

namespace DashingDuck
{
    /// <summary>
    /// Upright palm tree sprite that stays planted on the map and turns to face the camera.
    /// </summary>
    public class MapTreeBillboard : MonoBehaviour
    {
        static Camera _cam;

        public static GameObject Create(Transform parent, Sprite sprite, Vector3 localPosition, float worldHeight)
        {
            var go = new GameObject("PalmTree");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = Quaternion.identity;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = Color.white;
            sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sr.receiveShadows = false;
            sr.sortingOrder = 2;

            float nativeHeight = sprite != null ? sprite.bounds.size.y : 1f;
            if (nativeHeight < 0.0001f)
                nativeHeight = 1f;
            go.transform.localScale = Vector3.one * (worldHeight / nativeHeight);

            go.AddComponent<MapTreeBillboard>();
            return go;
        }

        void LateUpdate()
        {
            /*if (_cam == null)
                _cam = Camera.main;
            if (_cam == null)
                return;

            Vector3 away = transform.position - _cam.transform.position;
            if (away.sqrMagnitude < 0.0001f)
                return;

            Vector3 upright = away;
            upright.y = 0f;
            if (upright.sqrMagnitude < 0.0001f)
                upright = _cam.transform.forward;

            Quaternion stand = Quaternion.LookRotation(upright);
            Quaternion face = Quaternion.LookRotation(away);
            transform.rotation = Quaternion.Slerp(stand, face, 0.38f);*/

            if (_cam == null)
                _cam = Camera.main;
            if (_cam == null)
                return;

            // Camera ki rotation directly apply karne se tree screen ke sath align ho jata hai
            // aur bilkul upright rehga chahay camera kitna bhi pitch/zoom kare.
            transform.rotation = _cam.transform.rotation;
        }
    }
}
