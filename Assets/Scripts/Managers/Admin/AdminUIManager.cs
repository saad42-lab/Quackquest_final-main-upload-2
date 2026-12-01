using Cysharp.Threading.Tasks;
using DashingDuck.Scriptables;
using DashingDuck.UI;
using TMPro;
using UnityEngine;

// adminemail@gmail.com
// catchmeifyoucan

namespace DashingDuck.Admin
{
    public class AdminUIManager : MonoBehaviour
    {
        public static AdminUIManager Instance;
        public UI_Loading LoadingUI;
        public UI_Confirm ConfirmUI;
        public UI_FieldConfirm FieldConfirmUI;
        public UI_AdminOption AdminOptionUI;
        public UI_SubAdminField SubAdminFieldUI;
        public UI_BusinessInformation BusinessInformationUI;
        public UI_QRInfo QrInfoUI;

        public UI_Scale LoginPanel;
        public UI_Scale AfterLoginPanel;
        public UI_BroadcastSetup BroadcastSetupUI;

        // Fields
        [SerializeField] TMP_InputField _emailIF;
        [SerializeField] TMP_InputField _passwordIF;
        [SerializeField] BusinessAvatarCollection _businessAvatarCollection;
        public BusinessAvatarCollection GetBusinessAvatarCollection() => _businessAvatarCollection;

        [Header("Testing")]
        [Tooltip("When enabled, skips admin login and opens AfterLoginPanel directly.")]
        [SerializeField] bool skipLoginForTesting = false;

        

        void Awake()
        {
            Instance = this;
        }


        async void Start()
        {
            LoadingUI.SetUI_Loading("Initializing...", true);
            await UniTask.WaitUntil(() => SupabaseManager.Instance != null);
            LoadingUI.SetUI_Loading("", false);

            Debug.Log($"Supabase is working just as fine");

            if (skipLoginForTesting)
                EnterAdminPanelWithoutLogin();
        }

        /// <summary>
        /// Testing only — opens admin UI without Auth / AdminUsers check.
        /// </summary>
        void EnterAdminPanelWithoutLogin()
        {
            if (LoginPanel != null)
                LoginPanel.StopScaling();

            if (AfterLoginPanel != null)
                AfterLoginPanel.StartScaling();

            Debug.LogWarning("[AdminUIManager] skipLoginForTesting is ON — login skipped.");
        }


        public async void OnClickSubAdmins()
        {
            SubAdminFieldUI.SetUI_SubAdminField("Enter the required credentials to add a new sub-admin...",
                async (email, password) =>
                {
                    try
                    {
                        // now save this inside the supabase admin table
                        AdminInfo adminInfo = new AdminInfo
                        {
                            Email = email,
                            IsSuperAdmin = false,
                        };

                        var adminInfoToText = JsonHelper.FromJson<AdminInfo>(adminInfo);

                        AdminUserModel adminModel = new AdminUserModel
                        {
                            data = adminInfoToText
                        };

                        LoadingUI.SetUI_Loading("Adding a new sub-admin...", true);

                        bool isAdminAdded = await SocialLoginManager.Instance.UpdateAdminInfoData(adminModel, true);

                        // create a new account as well
                        var client = SupabaseManager.Instance.SupabaseClient;
                        var newSession = await client.Auth.SignUp(email, password);


                        if (isAdminAdded && newSession?.User != null)
                        {
                            LoadingUI.SetUI_Loading($"New sub-admin with email {email} has been added", true);
                            await UniTask.WaitForSeconds(1.5f);
                            LoadingUI.SetUI_Loading("", false);
                        }
                        else
                        {
                            LoadingUI.SetUI_Loading($"Couldn't the new sub-admin, try again in a few minutes", true);
                            await UniTask.WaitForSeconds(1.5f);
                            LoadingUI.SetUI_Loading("", false);
                        }
                    }
                    catch (Exception e)
                    {
                        LoadingUI.SetUI_Loading($"Couldn't the new sub-admin, try again in a few minutes", true);
                        await UniTask.WaitForSeconds(1.5f);
                        LoadingUI.SetUI_Loading("", false);
                        Debug.Log($"Adding new sub-admin error => {e.Message}");
                    }
                });
        }


        public async void OnClickLogin()
        {
            // we need to authenticate the admin
            LoadingUI.SetUI_Loading("Let us authenticate first...", true);

            if (_emailIF.text == string.Empty || _passwordIF.text == string.Empty)
            {
                LoadingUI.SetUI_Loading("Please provide the credentials", true);
                await UniTask.WaitForSeconds(1.5f);
                LoadingUI.SetUI_Loading("", false);
                return;
            }

            try
            {
                var client = SupabaseManager.Instance.SupabaseClient;

                var newSession = await client.Auth.SignIn(_emailIF.text, _passwordIF.text);

                if (newSession?.User == null)
                {
                    LoadingUI.SetUI_Loading("Couldn't authenticate at the moment, try again in a few minutes...", true);
                    await UniTask.WaitForSeconds(2.0f);
                    LoadingUI.SetUI_Loading("", false);
                    return;
                }

                // now before final authenticating, we need to check all admins/sub-admins if they exists in the database, otherwise any normal user can login to the admin panel
                var allAdmins = await SocialLoginManager.Instance.FetchAllAdmins();
                if (allAdmins == null || allAdmins.Count == 0)
                {
                    LoadingUI.SetUI_Loading("No admin data to be found...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    LoadingUI.SetUI_Loading("", false);
                    return;
                }


                bool isAdminAuthorized = false;

                // now check if the admin exists, if not then signout carefully
                foreach (var admin in allAdmins)
                {
                    var adminData = JsonHelper.ToJson<AdminInfo>(admin.data);

                    if (adminData.Email == newSession?.User.Email)
                    {
                        isAdminAuthorized = true;
                        break;
                    }
                }


                if (isAdminAuthorized == false)
                {
                    // log/sign out
                    LoadingUI.SetUI_Loading("No admin data to be found...", true);
                    await client.Auth.SignOut();
                    LoadingUI.SetUI_Loading("", false);
                    return;
                }

                LoadingUI.SetUI_Loading("Authenticated Successfully", true);
                await UniTask.WaitForSeconds(1.5f);
                LoadingUI.SetUI_Loading("", false);

                // now the admin has successfull logged in at this place
                LoginPanel.StopScaling();
                await UniTask.WaitForSeconds(.25f);
                AfterLoginPanel.StartScaling();
            }
            catch (Exception e)
            {
                LoadingUI.SetUI_Loading("Couldn't authenticate, try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                LoadingUI.SetUI_Loading("", false);
            }
        }
    }
}