using UnityEngine;
using System;
using AppleAuth;
using AppleAuth.Enums;
using AppleAuth.Interfaces;
using AppleAuth.Native;

/// <summary>
/// Handles Apple Sign-In in Unity (iOS only).
/// Attach this script to a GameObject and assign OnClickAppleSignIn()
/// to a UI button in the Inspector.
/// Other scripts can subscribe to AppleSigninEvent for success/failure.
/// </summary>
public class AppleSigninManager : MonoBehaviour
{
    private IAppleAuthManager _appleAuthManager;

    // ✅ Unified event — true = success, false = failure
    // string userId, string email, string token, string errorMessage (empty if success)
    public event Action<bool, string, string, string, string> AppleSigninEvent;

    public static AppleSigninManager Instance;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
#if UNITY_IOS
        if (AppleAuthManager.IsCurrentPlatformSupported)
        {
            Debug.Log("🍎 AppleAuthManager initialized.");
            _appleAuthManager = new AppleAuthManager(new PayloadDeserializer());
        }
        else
        {
            Debug.LogWarning("Apple Sign-In not supported on this platform.");
        }
#endif
    }

    void Update()
    {
#if UNITY_IOS
        _appleAuthManager?.Update();
#endif
    }

    // 🚀 Assign this in the Unity Inspector to your Sign in with Apple button
    public void OnClickAppleSignIn()
    {
#if UNITY_IOS
        if (_appleAuthManager == null)
        {
            Debug.LogError("AppleAuthManager not initialized.");
            AppleSigninEvent?.Invoke(false, "", "", "", "AppleAuthManager not initialized.");
            return;
        }

        var loginArgs = new AppleAuthLoginArgs(LoginOptions.IncludeEmail | LoginOptions.IncludeFullName);

        _appleAuthManager.LoginWithAppleId(loginArgs,
            credential =>
            {
                if (credential is IAppleIDCredential appleIdCredential)
                {
                    string userId = appleIdCredential.User;
                    string email = appleIdCredential.Email;
                    string fullName = $"{appleIdCredential.FullName?.GivenName} {appleIdCredential.FullName?.FamilyName}";
                    string token = System.Text.Encoding.UTF8.GetString(appleIdCredential.IdentityToken);

                    Debug.Log($"✅ Apple Sign-In Success: {fullName} ({email})");
                    AppleSigninEvent?.Invoke(true, userId, email, token, "");
                }
                else
                {
                    AppleSigninEvent?.Invoke(false, "", "", "", "Invalid credential type received.");
                }
            },
            error =>
            {
                Debug.LogError($"❌ Apple Sign-In failed: {error}");
                AppleSigninEvent?.Invoke(false, "", "", "", error.ToString());
            });
#else
        Debug.LogWarning("Apple Sign-In only works on iOS.");
        AppleSigninEvent?.Invoke(false, "", "", "", "Platform not supported");
#endif
    }
}
