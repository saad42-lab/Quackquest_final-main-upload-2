using UnityEngine;
using Mapbox.Utils;
using Mapbox.Unity.Map;

public class NavigationFollower : MonoBehaviour
{
    [SerializeField] private AbstractMap map;

    [SerializeField] private Transform playerMarker;

    [SerializeField] private Camera mapCamera;

    [Header("Camera Offset")]
    [SerializeField] private Vector3 cameraOffset = new Vector3(0, 35, -20);

    [SerializeField] private float followSpeed = 5f;

    private void LateUpdate()
    {
        if (playerMarker == null)
            return;

        Vector3 targetPos = playerMarker.position + cameraOffset;

        mapCamera.transform.position =
            Vector3.Lerp(
                mapCamera.transform.position,
                targetPos,
                followSpeed * Time.deltaTime);

        mapCamera.transform.LookAt(playerMarker);
    }
}