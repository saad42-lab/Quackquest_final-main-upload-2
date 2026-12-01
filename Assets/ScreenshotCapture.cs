using System;
using System.Collections;
using System.IO;
using UnityEngine;

/// <summary>
/// Captures the Game View at its current resolution as a lossless PNG.
/// Play Mode: press F12 or P.
/// </summary>
public class ScreenshotCapture : MonoBehaviour
{
    [SerializeField] KeyCode captureKey = KeyCode.F12;
    [SerializeField] KeyCode altCaptureKey = KeyCode.P;

    bool _capturing;

    void Awake()
    {
        DontDestroyOnLoad(gameObject);
    }

    void Update()
    {
        if (_capturing)
            return;

        if (Input.GetKeyDown(captureKey) || Input.GetKeyDown(altCaptureKey))
            StartCoroutine(CaptureGameView());
    }

    IEnumerator CaptureGameView()
    {
        _capturing = true;
        yield return new WaitForEndOfFrame();

        int width = Screen.width;
        int height = Screen.height;
        var texture = new Texture2D(width, height, TextureFormat.RGB24, false);
        texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        texture.Apply(false);

        byte[] png = texture.EncodeToPNG();
        Destroy(texture);

        string folder = GetSaveFolder();
        Directory.CreateDirectory(folder);
        string fileName = $"GameView_{width}x{height}_{DateTime.Now:yyyyMMdd_HHmmss}.png";
        string path = Path.Combine(folder, fileName);
        File.WriteAllBytes(path, png);

        Debug.Log($"HD screenshot saved ({width}x{height}): {path}");
        _capturing = false;
    }

    static string GetSaveFolder()
    {
#if UNITY_EDITOR
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Screenshots"));
#else
        return Path.Combine(Application.persistentDataPath, "Screenshots");
#endif
    }
}
