using UnityEngine;
using UnityEngine.UI;  // Required for using UI Image
using System.Collections;
using DG.Tweening;

public class DuckAnimByT : MonoBehaviour
{
    public Sprite[] walkingSprites; // Array to hold the walking sprites
    public Sprite[] rotationSprites; // Array to hold the rotation sprites
    [SerializeField] private Image imageComponent; // The Image component
    [SerializeField] private float timeBetweenSprites = 0.03f;
    [SerializeField] private float timeBetweenSpritesRot = 0.05f;
    [SerializeField] private float walkDuration = 1f; // Duration for the walk animation
    [SerializeField] private float rotationDuration = 3.5f; // Duration for the rotation animation

    private int currentSpriteIndex = 0; // Current index in the sprite array
    public GameObject bubble;

    void OnEnable()
    {
        // Get the Image component
        // imageComponent = GetComponent<Image>();

        // Start the sprite change Coroutine
        StartCoroutine(AnimateSprites());
    }

    // Coroutine to change sprites over time
    IEnumerator AnimateSprites()
    {
        bubble.transform.localScale = Vector3.zero;
        // Walking animation
        yield return StartCoroutine(AnimateWalkingSprites(walkDuration + _startWalkDurationIncrement));

        // Rotation animation
        yield return StartCoroutine(AnimateRotationSprites(rotationDuration));

        // yield return new WaitForSeconds(0.1f);
        // Again walking animation
        yield return StartCoroutine(AnimateWalkingSprites(walkDuration + 2.0f, 1));
    }

    // Method to handle walking animation
    // IEnumerator AnimateWalkingSprites(float duration)
    // {
    //     float elapsedTime = 0f;
    //     while (elapsedTime < duration)
    //     {
    //         if (walkingSprites.Length == 0) yield break; // Exit if there are no sprites to animate

    //         // Change the sprite to the current index
    //         imageComponent.sprite = walkingSprites[currentSpriteIndex];

    //         // Increment the sprite index
    //         currentSpriteIndex++;

    //         // If we've reached the end of the array, loop back to the beginning
    //         if (currentSpriteIndex >= walkingSprites.Length)
    //         {
    //             currentSpriteIndex = 0;
    //         }

    //         // Move the object

    //         transform.position += new Vector3(-3f, 0f, 0f);

    //         // Increment elapsed time
    //         elapsedTime += timeBetweenSprites;

    //         // Wait for the specified time before changing to the next sprite
    //         yield return new WaitForSeconds(timeBetweenSprites);
    //     }
    // }

    IEnumerator AnimateWalkingSprites(float duration, int phase = 0)
    {
        float elapsedTime = 0f;
        float minSpeed = 8f; // Minimum speed value, it won't go below this
        float initialSpeed = 8f; // Initial movement speed
        currentSpriteIndex = 0;
        if (phase == 0)
        {

            while (elapsedTime < duration && imageComponent.rectTransform.position.x > Screen.width * 0.5f)
            {
                if (walkingSprites.Length == 0) yield break; // Exit if there are no sprites to animate

                // Change the sprite to the current index
                imageComponent.sprite = walkingSprites[currentSpriteIndex];

                // Increment the sprite index
                currentSpriteIndex++;

                // If we've reached the end of the array, loop back to the beginning
                if (currentSpriteIndex >= walkingSprites.Length)
                {
                    currentSpriteIndex = 0;
                }

                // Calculate movement speed: start at initialSpeed and decrease over time
                float speedFactor = Mathf.Lerp(initialSpeed, minSpeed, elapsedTime / duration);

                // Move the object with decreasing speed but not stopping
                transform.position += new Vector3(-speedFactor, 0f, 0f);

                // Increment elapsed time
                elapsedTime += timeBetweenSprites;

                // Wait for the specified time before changing to the next sprite
                yield return new WaitForSeconds(timeBetweenSprites);
            }
        }
        else
        {


            while (elapsedTime < duration)
            {
                if (walkingSprites.Length == 0) yield break; // Exit if there are no sprites to animate

                // Change the sprite to the current index
                imageComponent.sprite = walkingSprites[currentSpriteIndex];

                // Increment the sprite index
                currentSpriteIndex++;

                // If we've reached the end of the array, loop back to the beginning
                if (currentSpriteIndex >= walkingSprites.Length)
                {
                    currentSpriteIndex = 0;
                }

                // Calculate movement speed: start at initialSpeed and decrease over time
                float speedFactor = Mathf.Lerp(initialSpeed, minSpeed, elapsedTime / duration);

                // Move the object with decreasing speed but not stopping
                transform.position += new Vector3(-speedFactor, 0f, 0f);

                // Increment elapsed time
                elapsedTime += timeBetweenSprites;

                // Wait for the specified time before changing to the next sprite
                yield return new WaitForSeconds(timeBetweenSprites);
            }
        }
    }

    #region  rotation

    // Method to handle rotation animation
    // IEnumerator AnimateRotationSprites(float duration)
    // {
    //     float elapsedTime = 0f;
    //     currentSpriteIndex = 0;

    //     while (elapsedTime < duration)
    //     {
    //         // Change the sprite to the current index
    //         imageComponent.sprite = rotationSprites[currentSpriteIndex];

    //         // Increment the sprite index
    //         currentSpriteIndex++;

    //         // If we've reached the end of the array, loop back to the beginning
    //         if (currentSpriteIndex >= rotationSprites.Length)
    //         {
    //             currentSpriteIndex = 0;
    //         }

    //         // Increment elapsed time
    //         elapsedTime += timeBetweenSpritesRot;

    //         // Wait for the specified time before changing to the next sprite
    //         yield return new WaitForSeconds(timeBetweenSpritesRot);
    //     }
    // }
    IEnumerator AnimateRotationSprites(float duration)
    {
        float elapsedTime = 0f;
        currentSpriteIndex = 0;


        while (elapsedTime < duration)
        {
            // Change the sprite to the current index
            imageComponent.sprite = rotationSprites[currentSpriteIndex];

            // Increment the sprite index
            currentSpriteIndex++;

            // If we've reached the end of the array, loop back to the beginning
            if (currentSpriteIndex >= rotationSprites.Length)
            {
                // currentSpriteIndex = 0;
                yield break;
            }

            // Check if half the duration has passed, and if so, add the delay
            if (elapsedTime >= duration / _customDivisor && elapsedTime < duration / _customDivisor + timeBetweenSpritesRot)
            {
                // Debug.LogError("Half way");
                // bubble.transform.DOScale(0.5f, 0.4f);
                // yield return new WaitForSeconds(0.5f); // Add 1 second delay in the middle
                // bubble.transform.DOScale(0f, 0.2f).SetDelay(_bubbleOffDelay);

                StartCoroutine(CustomBubbleCoroutine());

            }

            // Increment elapsed time
            elapsedTime += timeBetweenSpritesRot;

            // Wait for the specified time before changing to the next sprite
            yield return new WaitForSeconds(timeBetweenSpritesRot);
        }
    }

    IEnumerator CustomBubbleCoroutine()
    {
        Debug.LogError("Half way");
        bubble.transform.DOScale(_bubbleScaleMultiplier, 0.4f);
        yield return new WaitForSeconds(0.5f); // Add 1 second delay in the middle
        bubble.transform.DOScale(0f, 0.2f).SetDelay(_bubbleOffDelay);
    }

    [SerializeField] float _customDivisor = 4.0f;
    [SerializeField] float _bubbleOffDelay = 2.0f;
    [SerializeField] float _startWalkDurationIncrement = 2.0f;

    [SerializeField] float _bubbleScaleMultiplier = 2.0f;

    #endregion
}