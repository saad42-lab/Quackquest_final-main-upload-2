using UnityEngine;
using System;

namespace DashingDuck
{
    public class DuckAvatar : MonoBehaviour
    {
        public Transform[] HeadSpawnTransform;
        public Transform[] FaceSpawnTransform;
        public Transform[] BottomSpawnTransform;

        private Vector2 lastTouchPosition;  // Change to Vector2 to match touch.position
        private bool isTouching = false;

        public float rotationSpeed = 0.1f;
        private float verticalRotation = 0f;
        private const float MAX_VERTICAL_ANGLE = 80f;  // Limit vertical rotation

        private bool _isRotatable = false;

        public Transform Content;  // Public field to assign the Content Transform

        private Quaternion initialRotation;  // Store the initial rotation of the object

        public void SetRotatableStatus(bool enabled)
        {
            _isRotatable = enabled;
        }

        private void Update()
        {
            if (_isRotatable == false) return;

            // Handle Android touch input
            if (Input.touchCount > 0) // Android touch input
            {
                Touch touch = Input.GetTouch(0); // Get the first touch
                if (touch.phase == TouchPhase.Began)
                {
                    // Check if the touch is over the object (using a SphereCollider)
                    RaycastHit hit;
                    Ray ray = Camera.main.ScreenPointToRay(touch.position);
                    if (Physics.Raycast(ray, out hit))
                    {
                        if (hit.collider.CompareTag("Rotatable"))
                        {
                            lastTouchPosition = touch.position;
                            isTouching = true;
                            // Store the initial rotation when starting
                            initialRotation = Content.rotation;
                        }
                    }
                }
                else if (touch.phase == TouchPhase.Moved && isTouching)
                {
                    // Convert touch position to Vector2 (it's already Vector2)
                    Vector2 delta = touch.position - lastTouchPosition;
                    RotateObject(delta);
                    lastTouchPosition = touch.position;
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    isTouching = false;
                }
            }
            else if (Input.GetMouseButton(0)) // Unity Editor mouse input
            {
                RaycastHit hit;
                Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
                if (Physics.Raycast(ray, out hit))
                {
                    if (hit.collider.CompareTag("Rotatable"))
                    {
                        if (Input.GetMouseButtonDown(0)) // Mouse drag begins
                        {
                            lastTouchPosition = Input.mousePosition;
                            initialRotation = Content.rotation;  // Store the initial rotation when starting
                        }
                        else if (Input.GetMouseButton(0)) // Mouse is dragged
                        {
                            Vector2 delta = (Vector2)Input.mousePosition - lastTouchPosition; // Convert to Vector2
                            RotateObject(delta);
                            lastTouchPosition = Input.mousePosition;
                        }
                    }
                }
            }
        }

        private void RotateObject(Vector2 delta)
        {
            // Check if the Content transform is assigned
            if (Content != null)
            {
                // Apply horizontal rotation (left-right)
                float horizontalRotation = delta.x * rotationSpeed;

                // Apply the horizontal rotation directly to the content rotation
                Content.Rotate(Vector3.up, -horizontalRotation, Space.World);

                // Apply vertical rotation (up-down) based on the movement in the y-direction
                verticalRotation -= delta.y * rotationSpeed * 0.0f;

                // Clamp the vertical rotation
                verticalRotation = Mathf.Clamp(verticalRotation, -MAX_VERTICAL_ANGLE, MAX_VERTICAL_ANGLE);

                // Apply the vertical rotation to the content object
                Quaternion verticalRot = Quaternion.Euler(verticalRotation, Content.eulerAngles.y, 0);

                // Combine the initial rotation with the new rotation to keep the current position
                Content.rotation = Quaternion.Slerp(initialRotation, verticalRot, 1);
            }
        }
    }
}