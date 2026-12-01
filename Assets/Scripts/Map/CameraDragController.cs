using UnityEngine;

public class CameraDragController : MonoBehaviour
{
    public float dragSpeed = 10f;
    public float rotationSpeed = 3f;

    private Vector3 dragOrigin;
    private bool isDragging = false;

    private Vector3 rotateOrigin;
    private bool isRotating = false;

    void Update()
    {
        // --- Left click for movement ---
        if (Input.GetMouseButtonDown(0))
        {
            dragOrigin = Input.mousePosition;
            isDragging = true;
        }
        if (Input.GetMouseButtonUp(0)) isDragging = false;

        if (isDragging)
        {
            Vector3 difference = Input.mousePosition - dragOrigin;

            // Get camera directions (ignoring vertical tilt)
            Vector3 forward = transform.forward;
            forward.y = 0; // prevent moving up/down
            forward.Normalize();

            Vector3 right = transform.right;
            right.y = 0;
            right.Normalize();

            // Movement relative to camera orientation
            Vector3 move = (-difference.y * forward + -difference.x * right) 
                           * dragSpeed * Time.deltaTime;

            transform.position += move;

            dragOrigin = Input.mousePosition;
        }

        // --- Right click for rotation ---
        if (Input.GetMouseButtonDown(1))
        {
            rotateOrigin = Input.mousePosition;
            isRotating = true;
        }
        if (Input.GetMouseButtonUp(1)) isRotating = false;

        if (isRotating)
        {
            Vector3 difference = Input.mousePosition - rotateOrigin;

            float yaw = difference.x * rotationSpeed * Time.deltaTime;   // left/right
            float pitch = -difference.y * rotationSpeed * Time.deltaTime; // up/down

            // Rotate around world Y for yaw
            transform.Rotate(Vector3.up, yaw, Space.World);

            // Tilt (optional, can clamp if needed)
            transform.Rotate(Vector3.right, pitch, Space.Self);

            rotateOrigin = Input.mousePosition;
        }
    }
}
