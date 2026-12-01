using UnityEngine;
using Supabase;
using System;
using System.Threading.Tasks;
using Supabase.Gotrue;
using DashingDuck;

public class PasswordResetDeepLinkHandler : MonoBehaviour
{
    public static PasswordResetDeepLinkHandler Instance;

    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // ✅ Listen for password reset deep links
        Application.deepLinkActivated += OnDeepLinkActivated;

        // ✅ Handle if app is launched directly from the deep link
        if (!string.IsNullOrEmpty(Application.absoluteURL))
            OnDeepLinkActivated(Application.absoluteURL);
    }

    private async void OnDeepLinkActivated(string url)
    {
        Debug.Log($"🔗 Password reset deep link received: {url}");

        if (string.IsNullOrEmpty(url) || !url.Contains("#"))
        {
            Debug.LogWarning("⚠️ Invalid or incomplete password reset link.");
            return;
        }

        // Extract tokens from the fragment (#)
        string raw = Uri.UnescapeDataString(url.Split('#')[1]);
        string accessToken = GetParam(raw, "access_token");
        string refreshToken = GetParam(raw, "refresh_token");

        if (string.IsNullOrEmpty(accessToken))
        {
            Debug.LogWarning("⚠️ Missing access_token in deep link.");
            return;
        }

        Debug.Log("🔐 Restoring Supabase session for password reset...");

        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            var session = await client.Auth.SetSession(accessToken, refreshToken);

            if (session != null)
            {
                Debug.Log("✅ Session restored successfully for password reset.");

                if (PasswordResetManager.Instance != null)
                {
                    await PasswordResetManager.Instance.OnPasswordResetSessionRestored();
                }
                else
                {
                    Debug.LogWarning("⚠️ PasswordResetManager.Instance is null — ensure it’s in the scene.");
                }
            }
            else
            {
                Debug.LogWarning("⚠️ Failed to restore session from deep link.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Error while restoring Supabase session: {ex.Message}");
        }
    }

    private string GetParam(string raw, string key)
    {
        var parts = raw.Split('&');
        foreach (var part in parts)
        {
            var kv = part.Split('=');
            if (kv.Length == 2 && kv[0] == key)
                return kv[1];
        }
        return null;
    }
}
