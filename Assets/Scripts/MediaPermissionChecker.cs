using UnityEngine;
#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class MediaPermissionChecker : MonoBehaviour
{
    public bool HasCameraPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Permission.HasUserAuthorizedPermission(Permission.Camera);
#elif UNITY_IOS && !UNITY_EDITOR
        return Application.HasUserAuthorization(UserAuthorization.WebCam);
#else
        return true;
#endif
    }

    public bool HasMicrophonePermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        return Permission.HasUserAuthorizedPermission(Permission.Microphone);
#elif UNITY_IOS && !UNITY_EDITOR
        return Application.HasUserAuthorization(UserAuthorization.Microphone);
#else
        return true;
#endif
    }

    public bool HasAllPermissions()
    {
        return HasCameraPermission() && HasMicrophonePermission();
    }

    private void OnEnable()
    {
        CheckAndRequestPermissions();
    }

    public void CheckAndRequestPermissions()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!HasCameraPermission())
            Permission.RequestUserPermission(Permission.Camera);

        if (!HasMicrophonePermission())
            Permission.RequestUserPermission(Permission.Microphone);
#endif
        // iOS: do nothing here — permission popup appears
        // when camera/mic is actually used
    }

    /// Call this before opening camera / record UI
    public bool EnsurePermissionsOrReturnFalse()
    {
        if (HasAllPermissions())
            return true;

#if UNITY_ANDROID && !UNITY_EDITOR
        CheckAndRequestPermissions();
#endif

        return false;
    }

    /// Open App Settings (needed when user pressed "Don't Allow")
    public void OpenAppSettings()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        using (var unityClass = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var currentActivity = unityClass.GetStatic<AndroidJavaObject>("currentActivity"))
        using (var intent = new AndroidJavaObject(
            "android.content.Intent",
            "android.settings.APPLICATION_DETAILS_SETTINGS"))
        {
            string packageName = currentActivity.Call<string>("getPackageName");
            AndroidJavaClass uriClass = new AndroidJavaClass("android.net.Uri");
            AndroidJavaObject uri = uriClass.CallStatic<AndroidJavaObject>("fromParts", "package", packageName, null);
            intent.Call<AndroidJavaObject>("setData", uri);
            currentActivity.Call("startActivity", intent);
        }
#elif UNITY_IOS && !UNITY_EDITOR
        Application.OpenURL("app-settings:");
#endif
    }
}
