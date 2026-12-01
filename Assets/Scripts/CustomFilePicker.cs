using System;
using System.IO;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class CustomFilePicker : MonoBehaviour
{
    public static CustomFilePicker Instance;

    void Awake()
    {
        Instance = this;
    }

    public void PickImage(Action<Texture2D, string> onSuccess, Action<string> onFailed = null)
    {
#if UNITY_EDITOR
        string path = EditorUtility.OpenFilePanel("Pick Image", "", "png,jpg,jpeg");

        if (string.IsNullOrEmpty(path))
        {
            onFailed?.Invoke("Image selection cancelled.");
            return;
        }

        LoadTexture(path, onSuccess, onFailed);

#elif UNITY_ANDROID || UNITY_IOS
        string[] fileTypes = { "image/*" };

        NativeFilePicker.PickFile((path) =>
        {
            if (string.IsNullOrEmpty(path))
            {
                onFailed?.Invoke("Image selection cancelled.");
                return;
            }

            LoadTexture(path, onSuccess, onFailed);

        }, fileTypes);

#else
        onFailed?.Invoke("File picking not supported on this platform.");
#endif
    }

    private void LoadTexture(string path, Action<Texture2D, string> onSuccess, Action<string> onFailed)
    {
        try
        {
            if (!File.Exists(path))
            {
                onFailed?.Invoke("File not found.");
                return;
            }

            byte[] fileData = File.ReadAllBytes(path);

            Texture2D texture = new Texture2D(2, 2);

            if (!texture.LoadImage(fileData))
            {
                onFailed?.Invoke("Failed to load image.");
                return;
            }

            onSuccess?.Invoke(texture, path);
        }
        catch (Exception e)
        {
            onFailed?.Invoke(e.Message);
        }
    }
}