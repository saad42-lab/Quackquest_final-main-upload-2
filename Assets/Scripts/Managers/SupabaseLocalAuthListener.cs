using System;
using System.Net;
using System.Threading.Tasks;
using UnityEngine;
using Supabase;
using Supabase.Gotrue;

public class SupabaseLocalAuthListener : MonoBehaviour
{
    public static SupabaseLocalAuthListener Instance;

    private HttpListener httpListener;
    private bool isListening;
    private bool isInitialized;

    public Action<User> SigninWithGoogleEvent;

    private void Awake()
    {
        // ✅ Singleton safeguard
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        StartListener();
    }

    private void OnApplicationQuit() => StopListener();

    private void OnDisable() => StopListener();

    private void OnDestroy() => StopListener();

    public void StartListener()
    {
        if (isListening || isInitialized) return;

        try
        {
            httpListener = new HttpListener();

            // ✅ Avoid double prefix registration error
            if (!httpListener.Prefixes.Contains("http://localhost:3000/auth/callback/"))
                httpListener.Prefixes.Add("http://localhost:3000/auth/callback/");

            httpListener.Start();
            isListening = true;
            isInitialized = true;

            _ = ListenForCallback(); // run async loop
            Debug.Log("✅ Supabase Local Auth Listener started at http://localhost:3000/auth/callback/");
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Failed to start HttpListener: {e.Message}");
        }
    }

    public void StopListener()
    {
        if (!isListening || httpListener == null) return;

        try
        {
            isListening = false;
            httpListener.Stop();
            httpListener.Close();
            httpListener = null;
            Debug.Log("🛑 Supabase Local Auth Listener stopped");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"⚠️ Error stopping listener: {e.Message}");
        }
    }

    private async Task ListenForCallback()
    {
        while (isListening && httpListener != null)
        {
            HttpListenerContext context = null;

            try
            {
                context = await httpListener.GetContextAsync();
            }
            catch (ObjectDisposedException)
            {
                // Happens if listener is stopped mid-await — safe to exit.
                break;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"⚠️ Listener loop exception: {e.Message}");
                continue;
            }

            // Serve redirect.html
            ServeRedirectHtml(context);

            string url = context.Request.Url.ToString();
            string fragment = context.Request.Url.Fragment;
            string query = context.Request.Url.Query;
            string raw = Uri.UnescapeDataString((!string.IsNullOrEmpty(fragment) ? fragment : query).TrimStart('#', '?'));

            Debug.Log($"🔎 Callback URL: {url}");
            Debug.Log($"🔎 Raw params: {raw}");

            string accessToken = GetParam(raw, "access_token");
            string refreshToken = GetParam(raw, "refresh_token");

            if (!string.IsNullOrEmpty(accessToken))
            {
                Debug.Log("✅ Tokens found → restoring session");
                await RestoreSession(accessToken, refreshToken);
            }
            else
            {
                Debug.LogWarning($"⚠️ No access token found in: {raw}");
            }
        }
    }

    private void ServeRedirectHtml(HttpListenerContext context)
    {
        try
        {
            string htmlPath = System.IO.Path.Combine(Application.dataPath, "AuthRedirect", "redirect.html");
            string html = System.IO.File.Exists(htmlPath)
                ? System.IO.File.ReadAllText(htmlPath)
                : "<html><body><h2>redirect.html not found — check path.</h2></body></html>";

            byte[] buffer = System.Text.Encoding.UTF8.GetBytes(html);
            context.Response.ContentLength64 = buffer.Length;
            context.Response.OutputStream.Write(buffer, 0, buffer.Length);
            context.Response.OutputStream.Close();

            Debug.Log(System.IO.File.Exists(htmlPath)
                ? "🌐 Served redirect.html to browser."
                : "⚠️ redirect.html missing — serving fallback HTML.");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"⚠️ Error serving redirect HTML: {e.Message}");
        }
    }

    private async Task RestoreSession(string accessToken, string refreshToken)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var session = await client.Auth.SetSession(accessToken, refreshToken);

            var user = client.Auth.CurrentUser;
            if (user != null)
            {
                Debug.Log($"🎉 Logged in as: {user.Email}");
                await SocialLoginManager.Instance.UpdateUserDefaultDataOnFirstSignin(user);
                SigninWithGoogleEvent?.Invoke(user);
            }
            else
            {
                Debug.Log("⚠️ No user after SetSession → refreshing...");
                await client.Auth.RefreshSession();
                Debug.Log($"🎉 After refresh: {client.Auth.CurrentUser?.Email ?? "NULL"}");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ RestoreSession failed: {e.Message}");
        }
    }

    private string GetParam(string raw, string key)
    {
        foreach (var part in raw.Split('&'))
        {
            var kv = part.Split('=');
            if (kv.Length == 2 && kv[0] == key)
                return kv[1];
        }
        return null;
    }
}
