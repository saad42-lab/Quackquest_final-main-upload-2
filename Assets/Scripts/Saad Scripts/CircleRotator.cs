using UnityEngine;

public class CircleRotator : MonoBehaviour
{
    [Header("Rotation Settings")]
    public float rotationSpeed = 100f; // Speed control karne ke liye
    public bool isClockwise = true;    // True for Clockwise, False for Anti-Clockwise

    void Update()
    {
        // Direction decide karein (Clockwise = negative Z-axis, Anti-Clockwise = positive Z-axis)
        float direction = isClockwise ? -1f : 1f;

        // Z-axis par rotate karein
        transform.Rotate(0f, 0f, direction * rotationSpeed * Time.deltaTime);
    }

    // Jab object disable hoga tab rotation (0, 0, 0) ho jayegi
    private void OnDisable()
    {
        transform.localRotation = Quaternion.identity; // Rotation ko (0, 0, 0) par reset karta hai
    }
}