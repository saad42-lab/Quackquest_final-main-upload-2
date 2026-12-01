using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Supabase.Gotrue;
using UnityEngine;

namespace DashingDuck
{
    public enum AuthFlowType
    {
        Normal = 0,   // Login / New User / Guest from the login screen
        Business = 1  // "Add Your Bussiness" -> Welcome -> How it Works -> Sign Up / Login
    }

    /// <summary>
    /// Remembers which entry point the user used for the CURRENT authentication session only.
    /// Kept in memory (not saved to disk), so every app launch starts as Normal.
    /// The permanent account type is handled by <see cref="AccountTypeStore"/>.
    /// </summary>
    public static class AuthFlowTracker
    {
        // Key used by an older version that saved the flow to disk — removed on startup.
        const string LegacyPrefsKey = "AuthFlowType";

        static AuthFlowType _current = AuthFlowType.Normal;

        public static AuthFlowType Current => _current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ResetOnAppStart()
        {
            _current = AuthFlowType.Normal;

            if (PlayerPrefs.HasKey(LegacyPrefsKey))
            {
                PlayerPrefs.DeleteKey(LegacyPrefsKey);
                PlayerPrefs.Save();
            }
        }

        public static void Set(AuthFlowType flow)
        {
            _current = flow;
            Debug.Log($"[AuthFlow] Flow set to {flow}");
        }

        public static void Reset() => Set(AuthFlowType.Normal);
    }

    /// <summary>
    /// Permanent account type (per account / email).
    /// An account becomes Business once the user logs in or signs up through "Add Your Bussiness",
    /// and stays Business on every future login. All other accounts are Normal.
    ///
    /// Stored in two places:
    ///  - Supabase auth user_metadata "account_type" = "business"  (per account, works on every device)
    ///  - PlayerPrefs per email on this device (covers sign up -> verify email -> log in later)
    /// </summary>
    public static class AccountTypeStore
    {
        const string MetadataKey = "account_type";
        const string BusinessValue = "business";
        const string LocalKeyPrefix = "BusinessAccount_";

        static string LocalKey(string email) => LocalKeyPrefix + email.Trim().ToLowerInvariant();

        /// True if this account is a Business account.
        public static bool IsBusiness(User user)
        {
            if (user == null) return false;

            if (!string.IsNullOrEmpty(user.Email) && PlayerPrefs.GetInt(LocalKey(user.Email), 0) == 1)
                return true;

            try
            {
                var metadata = user.UserMetadata;
                if (metadata != null && metadata.TryGetValue(MetadataKey, out var value) && value != null)
                    return string.Equals(value.ToString(), BusinessValue, StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AuthFlow] Could not read user metadata: " + e.Message);
            }

            return false;
        }

        /// Save Business on this device for this email (works before the account is verified).
        public static void MarkBusinessLocal(string email)
        {
            if (string.IsNullOrEmpty(email)) return;
            PlayerPrefs.SetInt(LocalKey(email), 1);
            PlayerPrefs.Save();
            Debug.Log($"[AuthFlow] Account marked Business on this device: {email}");
        }

        /// Save Business on the account itself (needs a logged-in session).
        public static async UniTask MarkBusinessOnServer()
        {
            var auth = SupabaseManager.Instance != null && SupabaseManager.Instance.SupabaseClient != null
                ? SupabaseManager.Instance.SupabaseClient.Auth
                : null;
            if (auth == null || auth.CurrentUser == null) return;
            if (IsServerBusiness(auth.CurrentUser)) return;

            try
            {
                await auth.Update(new UserAttributes
                {
                    Data = new Dictionary<string, object> { { MetadataKey, BusinessValue } }
                });
                Debug.Log("[AuthFlow] Account marked Business on server");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[AuthFlow] Could not save account type on server: " + e.Message);
            }
        }

        static bool IsServerBusiness(User user)
        {
            try
            {
                var metadata = user.UserMetadata;
                return metadata != null && metadata.TryGetValue(MetadataKey, out var value) && value != null &&
                       string.Equals(value.ToString(), BusinessValue, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }
    }
}
