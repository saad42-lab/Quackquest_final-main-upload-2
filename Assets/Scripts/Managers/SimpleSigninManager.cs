using System.Net.Http.Headers;
using System.Reactive;
using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using Microsoft.IdentityModel.Tokens;
using Supabase.Gotrue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck
{
    public class SimpleSigninManager : MonoBehaviour
    {
        public static SimpleSigninManager Instance;

        #region Sign in

        public TMP_InputField SigninEmailInputField;
        public TMP_InputField SigninPasswordInputField;
        public Button SigninBtn;

        [Tooltip("Switch mainly for switching to signup or to signin depending on the current one")]
        public Button SwitchBtn;

        public Action<User> SigninEvent;

        #endregion


        #region Register

        public TMP_InputField RegisterEmailInputField;
        public TMP_InputField RegisterPasswordInputField;
        public TMP_InputField RegisterConfirmPasswordInputField;
        public Button RegisterBtn;
        public Action<User> RegisterEvent;

        #endregion

        #region  Google Sign in

        public Action<User> GoogleSigninEvent;
        public Action<bool> SignoutEvent;

        #endregion

        #region Apple Sign in

        public Button AppleSigninBtn;

        public string CurrentEmail;





        #endregion


        private Supabase.Client _supabaseClient;
        private UI_Confirm _confirmUI;
        private UI_Loading _loadingUI;
        private UI_YesNoOption _yesNoOptionUI;
        public Button SignoutBtn;
        public bool IsUserSignedin = false;


        void Awake()
        {
            Instance = this;
        }

        async void Start()
        {
            IsUserSignedin = false;
            SignoutBtn.gameObject.SetActive(false);

            await UniTask.WaitUntil(() => SupabaseManager.Instance != null && UserUIManager.Instance != null && SupabaseLocalAuthListener.Instance != null);
            await UniTask.WaitUntil(() => SupabaseManager.Instance.IsInitialized);
            await UniTask.WaitUntil(() => MobileDeepLinkHandler.Instance != null);
            await UniTask.WaitUntil(() => AppleSigninManager.Instance != null);
            Debug.Log($"Apple initialized perfect");

            _supabaseClient = SupabaseManager.Instance.SupabaseClient;
            _confirmUI = UserUIManager.Instance.ConfirmUI;
            _loadingUI = UserUIManager.Instance.LoadingUI;
            _yesNoOptionUI = UserUIManager.Instance.YesNoOptionUI;

            SigninBtn.onClick.AddListener(OnClickSignin);
            RegisterBtn.onClick.AddListener(OnClickRegister);
            SigninEvent += OnSignin;
            RegisterEvent += OnRegister;

            SupabaseLocalAuthListener.Instance.SigninWithGoogleEvent += OnSigninWithGoogle;
            MobileDeepLinkHandler.Instance.GoogleSigninEvent += OnSigninWithGoogle;
            AppleSigninManager.Instance.AppleSigninEvent += OnAppleSignin;


            await UniTask.WaitUntil(() => IsUserSignedin);
            SignoutBtn.gameObject.SetActive(true);
            SignoutBtn.onClick.AddListener(async () => await OnClickSignout());
            AppleSigninBtn.onClick.AddListener(() =>
            {
                _loadingUI.SetUI_Loading("Signin with Apple...", true);
                AppleSigninManager.Instance.OnClickAppleSignIn();
            });

        }

        private async void OnAppleSignin(bool isSignedIn, string userID, string email, string token, string errMsg)
        {
            if (isSignedIn)
            {
                _loadingUI.SetUI_Loading("Apple sign in success", true);
                await UniTask.WaitForSeconds(1.0f);
                _loadingUI.SetUI_Loading("", false);

                try
                {
                    // 🔥 Connect it with Supabase
                    var session = await _supabaseClient.Auth.SignInWithIdToken(
                        provider: Supabase.Gotrue.Constants.Provider.Apple,
                        idToken: token
                    );

                    if (session != null && session.User != null)
                    {
                        Debug.Log($"🟢 Supabase Apple login success! User: {session.User.Email}");
                        if (PlayerPrefs.HasKey("AppleIDEmail") == false)
                        {
                            PlayerPrefs.SetString("AppleIDEmail", session.User.Email);
                            PlayerPrefs.Save();
                        }
                        else
                        {
                            // it means it exists
                            session.User.Email = PlayerPrefs.GetString("AppleIDEmail");
                        }
                        _loadingUI.SetUI_Loading("Connected with Supabase ✅", true);
                        await UniTask.WaitForSeconds(1.0f);
                        _loadingUI.SetUI_Loading("", false);
                        UserUIManager.Instance.OnAppleSignin(session.User);

                        // TODO: Enable your post-login UI or load main scene
                        //PanelToEnableAfterSignin.SetActive(true);
                    }
                    else
                    {
                        Debug.LogError("⚠️ Supabase Apple login returned null session.");
                        _loadingUI.SetUI_Loading("Supabase session invalid", true);
                    }
                }
                catch (System.Exception ex)
                {
                    Debug.LogError($"❌ Supabase Apple login failed: {ex.Message}");
                    _loadingUI.SetUI_Loading("Supabase login failed", true);
                }
            }
            else
            {
                Debug.LogError($"🔴 Apple sign-in failed: {errMsg}");
                _loadingUI.SetUI_Loading("Apple Sign-In Failed ❌", true);
                await UniTask.WaitForSeconds(2.0f);
                _loadingUI.SetUI_Loading("", false);
            }
        }


        public async Task OnClickSignout()
        {
            _yesNoOptionUI.SetUI_Confirm(async isConfirmed =>
            {
                if (isConfirmed)
                {
                    _loadingUI.SetUI_Loading("Signing you out...", true);
                    var signoutTask = _supabaseClient.Auth.SignOut(Constants.SignOutScope.Local);
                    await signoutTask;

                    if (signoutTask.IsCompletedSuccessfully)
                    {
                        // signed out successfully
                        PlayerPrefs.DeleteKey("AutoLogin");
                        PlayerPrefs.Save();
                        await UniTask.WaitForSeconds(UnityEngine.Random.Range(2f, 5f));
                        _loadingUI.SetUI_Loading("", false);
                        SignoutEvent?.Invoke(true);
                    }
                    else
                    {
                        await UniTask.WaitForSeconds(UnityEngine.Random.Range(2f, 5f));
                        _loadingUI.SetUI_Loading("", false);
                        SignoutEvent?.Invoke(false);
                        Debug.Log($"Signout error");
                    }
                }
                else
                {
                    // do whatever you want when the user changes his mind
                    _yesNoOptionUI.SetUI_Confirm(isConfirmed => { }, "", false);
                }
            }, "Are you sure that you want to sign out?", true);

        }


        /// <summary>
        /// Anonymous signin
        /// </summary>

        public async void OnClickGuesSignin()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Signing you in as a guest...", true);
            await _supabaseClient.Auth.SignInAnonymously();

            if (_supabaseClient.Auth.CurrentSession != null && _supabaseClient.Auth.CurrentSession.User != null)
            {
                Debug.Log($"Anonymous signin successful, user id: {_supabaseClient.Auth.CurrentSession.User.Id}");
                IsUserSignedin = true;
                Session.IsGuest = true;
                UserUIManager.Instance.OnSignin(_supabaseClient.Auth.CurrentSession.User);
                loadingUI.SetUI_Loading("Signed in as a guest", true);
            }
            else
            {
                Debug.LogError("Anonymous signin failed");
                loadingUI.SetUI_Loading("Signed in as a guest", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
            }
        }

        public async void OnClickSignin()
        {
            string email = SigninEmailInputField.text;
            string password = SigninPasswordInputField.text;

            if (email == string.Empty)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "You need to provide an existing email...", true);
                return;
            }
            else if (password == string.Empty)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "Write the correct password for your Dashing Duck account...", true);
                return;
            }

            // every input field is properly filled, now do the sign in
            _loadingUI.SetUI_Loading($"Signing you in...{SocialLoginManager.Instance.GetUsernameFromEmail(email)}", true);

            SigninBtn.interactable = false;

            try
            {
                CurrentEmail = email;
                // creating a new signin session
                var session = await _supabaseClient.Auth.SignIn(email, password);

                if (session?.User != null)
                {
                    //SigninEvent?.Invoke(session.User);
                    Debug.Log($"Signin successful {session.User.Email}");
                    IsUserSignedin = true;
                    Session.IsGuest = false;
                    UserUIManager.Instance.OnSignin(session.User);
                }
                else
                {
                    SigninBtn.interactable = true;
                    UserUIManager.Instance.OnSignin(null);
                    //SigninEvent?.Invoke(null);
                    Debug.Log($"Signin unsuccessful");
                }
            }
            catch (Exception e)
            {
                Debug.Log($"Signin exception : {e.Message}");
                SigninBtn.interactable = true;
                SigninEvent?.Invoke(null);
            }
        }

        public async void OnClickRegister()
        {
            string email = RegisterEmailInputField.text;
            string password = RegisterPasswordInputField.text;
            string confirmPassword = RegisterConfirmPasswordInputField.text;

            if (email == string.Empty)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "You need to provide an authentic email...", true);
                return;
            }
            else if (password == string.Empty)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "Set a password for your Dashing Duck account...", true);
                return;
            }
            else if (confirmPassword == string.Empty)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "Set a password for your Dashing Duck account...", true);
                return;
            }

            else if (password != confirmPassword)
            {
                _confirmUI.SetUI_Confirm(isConfirmed =>
               {

               }, "Your passwords are not same, make sure they are similar so we can create an account for you...", true);
                return;
            }


            _loadingUI.SetUI_Loading($"Creating an account for you {SocialLoginManager.Instance.GetUsernameFromEmail(email)}", true);

            // now make an account 
            // creating a session
            try
            {
                var session = await _supabaseClient.Auth.SignUp(email, password);

                if (session?.User != null)
                {
                    RegisterEvent?.Invoke(session.User);
                    Debug.Log("New user created");
                    IsUserSignedin = true;
                }
                else
                {
                    RegisterEvent?.Invoke(null);
                }
            }
            catch (Exception e)
            {
                Debug.Log($"Registration error : {e.Message}");
                RegisterEvent?.Invoke(null);
            }

        }


        #region Callbacks

        private void OnSigninWithGoogle(User user)
        {
            // still need to sign because we just got redirected back from the redirect URL sh**
            //_supabaseClient.Auth.SignIn(Constants.Provider.Google,new SignInOptions)

            Debug.Log($"Google signin called email: {user.Email}");
            CurrentEmail = user.Email;
            IsUserSignedin = true;
            Session.IsGuest = false;

            //GoogleSigninEvent?.Invoke(user);
            UserUIManager.Instance.OnGoogleSignin(user);
        }



        private async void OnSignin(User user)
        {
            if (user == null)
            {
                SigninBtn.interactable = true;
                _loadingUI.SetUI_Loading(".", false);
                IsUserSignedin = true;
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "Something went wrong while signing you in, check your credentials and make sure to check the verification email being sent to you...", true);
                return;
            }
            _loadingUI.SetUI_Loading($"Signed in {SocialLoginManager.Instance.GetUsernameFromEmail(user.Email)}");
            await UniTask.WaitForSeconds(1.0f);
            _loadingUI.SetUI_Loading("", false);
        }

        private async void OnRegister(User user)
        {
            if (user == null)
            {
                _loadingUI.SetUI_Loading(".", false);
                IsUserSignedin = true;
                _confirmUI.SetUI_Confirm(isConfirmed =>
                {

                }, "Something went wrong while registering you up, try again in a few minutes...", true);
                return;
            }
            _loadingUI.SetUI_Loading($"Welcome {SocialLoginManager.Instance.GetUsernameFromEmail(user.Email)}");
            await UniTask.WaitForSeconds(1.0f);
            _loadingUI.SetUI_Loading("", false);
        }

        #endregion



        void OnDisable()
        {
            UnSubscribe();
        }

        void OnDestroy()
        {
            UnSubscribe();
        }


        void UnSubscribe()
        {
            SigninEvent -= OnSignin;
            RegisterEvent -= OnRegister;
            SigninBtn.onClick.RemoveAllListeners();
            RegisterBtn.onClick.RemoveAllListeners();
            AppleSigninBtn.onClick.RemoveAllListeners();

            if (SupabaseLocalAuthListener.Instance != null) SupabaseLocalAuthListener.Instance.SigninWithGoogleEvent -= OnSigninWithGoogle;
        }

    }

}