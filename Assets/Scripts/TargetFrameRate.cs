using UnityEngine;
using TMPro;

[DisallowMultipleComponent]
public class TargetFrameRate : MonoBehaviour
{
    [Header("UI (Optional)")]
    [Tooltip("Optional: Assign a TMP_Text to display FPS on screen.")]
    public TMP_Text fpsText;

    [Header("Settings")]
    [Tooltip("Allow high-refresh devices (90Hz, 120Hz, etc.) to run above 60 FPS.")]
    public bool enableHighRefreshDevices = true;

    private float deltaTime;
    private int targetRate;

    void Awake()
    {
        QualitySettings.vSyncCount = 0; // Disable VSync for manual FPS control

        // ✅ New API: use refreshRateRatio.value instead of refreshRate
        float refreshRate = (float)Screen.currentResolution.refreshRateRatio.value;

        if (enableHighRefreshDevices)
        {
            // Cap at 120 to avoid runaway FPS
            // targetRate = Mathf.Min(Mathf.RoundToInt(refreshRate), 120);
            targetRate = 60;

        }
        else
        {
            targetRate = 60;
        }

        Application.targetFrameRate = targetRate;
        Debug.Log($"🎯 Target Frame Rate set to {Application.targetFrameRate} FPS (Display refresh: {refreshRate:F1} Hz)");
    }

    void Update()
    {
        deltaTime += (Time.unscaledDeltaTime - deltaTime) * 0.1f;
        float fps = 1f / deltaTime;

        if (fpsText)
            fpsText.text = $"FPS: {Mathf.RoundToInt(fps)}";
    }

    /// <summary>
    /// Call from a settings toggle to switch between normal and high-refresh modes.
    /// </summary>
    public void TogglePerformanceMode(bool highPerformance)
    {
        enableHighRefreshDevices = highPerformance;
        float refreshRate = (float)Screen.currentResolution.refreshRateRatio.value;
        targetRate = highPerformance ? Mathf.Min(Mathf.RoundToInt(refreshRate), 120) : 60;
        Application.targetFrameRate = targetRate;

        Debug.Log($"⚙️ Performance mode: {(highPerformance ? "High" : "Balanced")} → Target {targetRate} FPS");
    }
}
