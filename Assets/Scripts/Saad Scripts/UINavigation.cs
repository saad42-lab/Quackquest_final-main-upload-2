using TMPro;
using UnityEngine;

public class UINavigationUI : MonoBehaviour
{
    [SerializeField] private TMP_Text distanceText;
    [SerializeField] private TMP_Text etaText;

    public void SetDistance(double distance)
    {
        if (distance >= 1000)
            distanceText.text = $"{distance / 1000f:0.0} km";
        else
            distanceText.text = $"{distance:0} m";
    }

    public void SetETA(double duration)
    {
        int minutes = Mathf.CeilToInt((float)(duration / 60));
        etaText.text = $"{minutes} min";
    }
}