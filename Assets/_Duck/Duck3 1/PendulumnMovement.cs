using DG.Tweening;
using UnityEngine;

public class PendulumnMovement : MonoBehaviour
{
    void Start()
    {
        // Set up the pendulum rotation loop
        LoopPendulumRotation();
    }

    void LoopPendulumRotation()
    {
        // Get the current rotation and lock X and Y
        Vector3 currentRotation = transform.rotation.eulerAngles;
        
        // Only animate the Z axis rotation
        transform.DORotate(new Vector3(currentRotation.x, currentRotation.y, -15f), 1f)
            .SetLoops(-1, LoopType.Yoyo)  // Yoyo loop to make it go back and forth
            .OnKill(() => Debug.Log("Pendulum rotation stopped"));  // Optional callback when animation stops
    }
}
