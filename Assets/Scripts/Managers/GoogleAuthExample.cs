using UnityEngine;
using Cysharp.Threading.Tasks;
using Supabase;
using Supabase.Gotrue;
using System;
using TMPro;
using DashingDuck;

public class GoogleAuthExample : MonoBehaviour
{
    public TMP_Text TestText;

    public async void GoogleLogin()
    {
        await SignInWithGoogle();
    }

    void Start()
    {

    }

    

    [ContextMenu("Login With Google")]
    public async UniTask SignInWithGoogle()
    {
        try
        {
            UserUIManager.Instance.CurrentNavigationType = AuthNavigationType.socialSignin;
            // 1️⃣ Sign out any existing session
            await SupabaseManager.Instance.SupabaseClient.Auth.SignOut(Constants.SignOutScope.Global);

            var provider = Constants.Provider.Google;

            // 2️⃣ Use the redirect that matches our local listener
#if UNITY_EDITOR
            string redirectUri = "http://localhost:3000/auth/callback?useQuery=true";  // This must match listener prefix
#elif UNITY_ANDROID || UNITY_IOS
            string redirectUri = "com.quackquest.game://login-callback";
#else
            string redirectUri = "https://uzammlqhuspgwballkaf.supabase.co/auth/v1/callback";
#endif

            var options = new SignInOptions { RedirectTo = redirectUri };

            TestText.text = "Google sign-in started...";

            // 3️⃣ Start the Supabase sign-in flow
            var response = await SupabaseManager.Instance.SupabaseClient.Auth.SignIn(provider, options);

            if (response?.Uri != null)
            {
                // 4️⃣ Open the browser for Google login
                string url = response.Uri.AbsoluteUri + "&prompt=select_account consent";
                Application.OpenURL(url);
                Debug.Log("🌐 Opened Google login URL.");
                TestText.text = "Complete sign-in in browser...";
            }

            // ✅ Do NOT poll here anymore — listener handles callback
        }
        catch (Exception e)
        {
            Debug.LogError($"❌ Google login failed: {e.Message}");
            TestText.text = "Google login failed";
        }
    }

    
}
