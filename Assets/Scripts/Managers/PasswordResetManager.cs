using TMPro;
using UnityEngine;
using System.Threading.Tasks;
using Supabase.Gotrue;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Text;

namespace DashingDuck
{
    public class PasswordResetManager : MonoBehaviour
    {
        public static PasswordResetManager Instance;

        [Header("Email Input (for Forgot Password)")]
        public TMP_InputField ConfirmEmailInputField;
        public Button SendResetEmailBtn;

        public string NewPassword;

        private Supabase.Client _client;


        /// <summary>
        /// Invoked when the user sends a reset email and successfully completes the reset link...
        /// </summary>
        public Action<bool, string> PasswordUpdatedEvent;

        void Awake()
        {
            Instance = this;
        }

        async void Start()
        {
            _client = SupabaseManager.Instance.SupabaseClient;
        }

        // ============================================================
        // 1️⃣ SEND RESET EMAIL
        // ============================================================
        public async void OnClickSendPasswordResetEmail()
        {
            string email = ConfirmEmailInputField.text.Trim();

            UserUIManager.Instance.CurrentNavigationType = AuthNavigationType.passwordReset;

            if (string.IsNullOrEmpty(email))
            {
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) => { },
                    "Please enter your registered email to reset password.",
                    true);
                return;
            }

            string redirectUrl = "mygame://reset";
            string supabaseUrl = "https://uzammlqhuspgwballkaf.supabase.co"; // ⚠️ replace with your Supabase project URL
            string apiKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InV6YW1tbHFodXNwZ3diYWxsa2FmIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NjAwNDI3MDcsImV4cCI6MjA3NTYxODcwN30.9SZuF957ha2uT-GuZAoF0F1G_9uIi-evaxhaPD4jtzA"; // ⚠️ replace with your anon key

            string endpoint = $"{supabaseUrl}/auth/v1/recover";

            var jsonBody = $"{{\"email\":\"{email}\",\"redirect_to\":\"{redirectUrl}\"}}";
            var request = new UnityWebRequest(endpoint, "POST");
            byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);

            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", apiKey);
            request.SetRequestHeader("Authorization", $"Bearer {apiKey}");

            var op = request.SendWebRequest();

            while (!op.isDone)
                await Task.Yield();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log($"✅ Reset email sent to {email}");
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) => { },
                    $"✅ Password reset email sent to {email}. Please check your inbox.",
                    true);
            }
            else
            {
                Debug.LogError($"❌ Error: {request.error}\n{request.downloadHandler.text}");
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) => { },
                    "Failed to send password reset email. Please try again later.",
                    true);
            }
        }


        // ============================================================
        // 2️⃣ CALLED BY DEEPLINKHANDLER ONCE SESSION IS RESTORED
        // ============================================================
        public async Task OnPasswordResetSessionRestored()
        {
            Debug.Log("🔓 Password reset session restored — user may now set a new password.");
            if (UserUIManager.Instance.CurrentNavigationType == AuthNavigationType.socialSignin) return;

            UserUIManager.Instance.FieldConfirmUI.SetUI_Confirm(
                async (isConfirmed, newPassword) =>
                {
                    if (isConfirmed && !string.IsNullOrEmpty(newPassword))
                    {
                        await PerformPasswordUpdate(newPassword);
                    }
                },
                "You may now enter your new password below to complete the reset.",
                true);
        }


        // ============================================================
        // 3️⃣ CONFIRM NEW PASSWORD
        // ============================================================
        public async void OnClickConfirmNewPassword()
        {
            //string newPassword = NewPasswordInputField.text.Trim();

            // Optional: If you want to ask user via a FieldConfirm popup
            if (UserUIManager.Instance.FieldConfirmUI != null)
            {
                UserUIManager.Instance.FieldConfirmUI.SetUI_Confirm(
                    (isConfirmed, enteredPassword) =>
                    {
                        NewPassword = enteredPassword;
                        if (isConfirmed && !string.IsNullOrEmpty(enteredPassword))
                            _ = PerformPasswordUpdate(enteredPassword);

                    },
                    "Please enter your new password below.",
                    true);
            }
            else
            {
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) => { },
                    "Please enter a valid password.",
                    true);
            }
            return;

            //await PerformPasswordUpdate(newPassword);
        }

        // ============================================================
        // 4️⃣ ACTUAL PASSWORD UPDATE REQUEST
        // ============================================================
        private async Task PerformPasswordUpdate(string newPassword)
        {
            try
            {
                await _client.Auth.Update(new UserAttributes { Password = newPassword });
                Debug.Log("✅ Password updated successfully!");

                // Optional: clear input fields
                ConfirmEmailInputField.text = "";
                //NewPasswordInputField.text = "";

                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) =>
                    {
                        if (isConfirmed)
                        {
                            PasswordUpdatedEvent?.Invoke(true, newPassword);
                        }
                    },
                    "🎉 Your password has been updated successfully! Kindly restart the application and signin again...",
                    true);
            }
            catch (System.Exception ex)
            {
                PasswordUpdatedEvent?.Invoke(false, newPassword);
                Debug.LogError($"❌ Failed to update password: {ex.Message}");
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(
                    (isConfirmed) => { },
                    "Failed to update password. Please try again later.",
                    true);
            }
        }
    }
}
