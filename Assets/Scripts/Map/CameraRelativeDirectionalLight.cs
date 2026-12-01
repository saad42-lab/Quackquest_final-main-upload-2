using UnityEngine;

/// <summary>
/// Keeps the directional light at a fixed angle relative to the map camera
/// so lighting stays like the default view when navigation rotates the camera.
/// </summary>
public class CameraRelativeDirectionalLight : MonoBehaviour
{
    [SerializeField] Transform followCamera;

    float _pitch;
    float _yawOffset;

    void Awake()
    {
        if (followCamera == null && Camera.main != null)
            followCamera = Camera.main.transform;

        var lightEuler = transform.eulerAngles;
        _pitch = lightEuler.x;

        if (followCamera != null)
            _yawOffset = Mathf.DeltaAngle(followCamera.eulerAngles.y, lightEuler.y);
    }

    void LateUpdate()
    {
        if (followCamera == null)
            return;

        transform.rotation = Quaternion.Euler(
            _pitch,
            followCamera.eulerAngles.y + _yawOffset,
            0f);
    }
}
