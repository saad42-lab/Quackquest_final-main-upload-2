using UnityEngine;
using Supabase;
using System;
using System.Threading.Tasks;
using Supabase.Gotrue;
using TMPro;

public class MobileDeepLinkHandler : MonoBehaviour
{
    public static MobileDeepLinkHandler Instance;
    public TMP_Text TestText;
    public Action<User> GoogleSigninEvent;

    private bool _isSubscribed = false;

    void Awake()
    {
        // ✅ Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        SubscribeToDeepLinkEvent();

        // ✅ Handle cold-start link (when app opened via URL)
        if (!string.IsNullOrEmpty(Application.absoluteURL))
            OnDeepLinkActivated(Application.absoluteURL);
    }

    private void SubscribeToDeepLinkEvent()
    {
        if (_isSubscribed) return; // prevent duplicate subscription

        Application.deepLinkActivated += OnDeepLinkActivated;
        _isSubscribed = true;
    }

    private void UnsubscribeFromDeepLinkEvent()
    {
        if (!_isSubscribed) return;

        Application.deepLinkActivated -= OnDeepLinkActivated;
        _isSubscribed = false;
    }

    private async void OnDeepLinkActivated(string url)
    {
        Debug.Log("🔗 Deep link received: " + url);
        if (TestText != null) TestText.text = "Deep link received:";

        if (string.IsNullOrEmpty(url) || !url.Contains("#"))
        {
            Debug.LogWarning("⚠️ Deep link is invalid or missing token fragment.");
            if (TestText != null) TestText.text = "Deep link invalid or missing token.";
            return;
        }

        string raw = Uri.UnescapeDataString(url.Split('#')[1]);
        string accessToken = GetParam(raw, "access_token");
        string refreshToken = GetParam(raw, "refresh_token");

        bool isGoogleLogin = url.Contains("login-callback") || url.Contains("type=google");
        bool isPasswordReset = url.Contains("reset") || url.Contains("recovery");

        Debug.Log($"🔍 Link Type: {(isGoogleLogin ? "Google Login" : isPasswordReset ? "Password Reset" : "Unknown")}");

        await RestoreSupabaseSession(accessToken, refreshToken, isGoogleLogin, isPasswordReset);
    }

    private async Task RestoreSupabaseSession(string accessToken, string refreshToken, bool isGoogleLogin, bool isPasswordReset)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            Debug.Log("🔧 Restoring Supabase session...");
            if (TestText != null) TestText.text = "Restoring session...";

            var session = await client.Auth.SetSession(accessToken, refreshToken);
            if (session == null)
            {
                Debug.LogWarning("⚠️ Supabase session returned null — trying refresh...");
                await client.Auth.RefreshSession();
            }

            var user = client.Auth.CurrentUser;
            if (user == null)
            {
                Debug.LogWarning("⚠️ No user found after SetSession.");
                if (TestText != null) TestText.text = "No user found after session restore.";
                return;
            }

            if (isGoogleLogin)
            {
                GoogleSigninEvent?.Invoke(user);
                Debug.Log($"🎉 Google login successful for {user.Email}");
                if (TestText != null) TestText.text = "Google login success!";
            }
            else if (isPasswordReset)
            {
                Debug.Log($"🎉 Password reset session restored for {user.Email}");
                if (TestText != null) TestText.text = "Password reset ready.";

                if (DashingDuck.PasswordResetManager.Instance != null)
                    await DashingDuck.PasswordResetManager.Instance.OnPasswordResetSessionRestored();
            }
            else
            {
                Debug.Log("⚙️ Unrecognized deep link — session restored but no handler.");
                if (TestText != null) TestText.text = "Unrecognized link type.";
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Failed to restore session: {e.Message}");
            if (TestText != null) TestText.text = "Session restore failed.";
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

    void OnDestroy()
    {
        UnsubscribeFromDeepLinkEvent();
    }

    void OnDisable()
    {
        UnsubscribeFromDeepLinkEvent();
    }
}
