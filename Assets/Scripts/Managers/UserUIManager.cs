using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using DG.Tweening;
using Supabase.Gotrue;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DashingDuck
{
    public enum AuthNavigationType
    {
        socialSignin,
        passwordReset
    }

    public class UserUIManager : MonoBehaviour
    {
        public static UserUIManager Instance;

        public LeaderboardManager CurrentLeaderboardManager;
        public UI_Confirm ConfirmUI;
        public UI_Loading LoadingUI;
        public UI_SubscriptionOption SubscriptionOptionUI;
        public UI_QRInfo QRInfoUI;
        public UI_FieldConfirm FieldConfirmUI;
        public UI_YesNoOption YesNoOptionUI;
        public GameObject PanelToEnableAfterUserSignin;
        public GameObject PanelToEnableAfterBusinessSignin;
        public GameObject SigninPanel;
        public GameObject HomePanel;
        public GameObject UserOrBusinessSelectionPanel;

        [Header("Auth flow (Business vs Normal)")]
        [Tooltip("UserBtn on UserBusinessOption. If empty, found by name 'Content/UserBtn'.")]
        public GameObject UserOptionBtn;
        [Tooltip("BusinessBtnNew on UserBusinessOption. If empty, found by name 'Content/BusinessBtnNew'.")]
        public GameObject BusinessOptionBtn;
        public Animator LeaderboardContentAnim;

        public Image RememberMeTick;
        public AuthNavigationType CurrentNavigationType;
        public Button OpenMapBtn;

        [Tooltip("Top banner title on leaderboard (was 'Duck Master') — shows #1 ranked username")]
        public TMP_Text LeaderboardTopPlayerNameText;


        // User or business selection
        public Button JoinCommunityBtn;
        public Button StartYourBusinessBtn;


        public bool AutoLoginEnabled = true;

        public GameObject SignoutBtn;
        public TMP_Text WelcomeText;
        public GameObject UserPart;


        public static bool IsLoggedIn = false;

        public UI_NotificationPopup NotificationPopUI;

        private bool _isDynamicContentLoaded = false;


        void Awake()
        {
            Instance = this;
            HookAuthFlowButtons();
        }

        private void OnEnable()
        {
            Debug.Log($"User UI getting enable");
            if (AutoLoginEnabled)
            {
                LoadingUI.SetUI_Loading("Give us a few seconds so we can get things ready...", true);
                // CheckForAutoLogin();
                //     DOTween.Sequence()
                //   .AppendInterval(1f) // Wait for 1 second
                //   .OnComplete(() => CheckForAutoLogin());
                CheckForAutoLogin();
            }


        }

        async void Start()
        {
            await UniTask.WaitUntil(() => SupabaseManager.Instance != null);
            await UniTask.WaitUntil(() => SupabaseManager.Instance.SelectedGameType == Enums.GameType.User);
            Debug.Log($"GameType test, {SupabaseManager.Instance.SelectedGameType}");

            // if it's not user it won't get down here, so we are safe


            PanelToEnableAfterBusinessSignin.SetActive(false);
            PanelToEnableAfterUserSignin.SetActive(false);

            await UniTask.WaitUntil(() =>
                SimpleSigninManager.Instance != null && PasswordResetManager.Instance != null);
            await UniTask.WaitUntil(() =>
                SupabaseManager.Instance.IsInitialized && DuckyDollarManager.Instance != null);
            await UniTask.WaitUntil(() => AppleSigninManager.Instance != null);
            Debug.Log($"everything initialized perfect");

            if (AutoLoginEnabled)
            {
                LoadingUI.SetUI_Loading("Give us a few seconds so we can get things ready...", true);
                CheckForAutoLogin();
            }

            SimpleSigninManager.Instance.SigninEvent += OnSignin;
            SimpleSigninManager.Instance.RegisterEvent += OnRegister;
            PasswordResetManager.Instance.PasswordUpdatedEvent += OnPasswordUpdated;
            SimpleSigninManager.Instance.GoogleSigninEvent += OnGoogleSignin;
            SimpleSigninManager.Instance.SignoutEvent += OnSignout;
            // OpenMapBtn.onClick.AddListener(() =>
            // {
            //     SceneManager.LoadScene("CitySimulator");
            // });


            //JoinCommunityBtn.onClick.AddListener(OnClickUserBtn);
            StartYourBusinessBtn.onClick.AddListener(OnClickStartYourBusiness);



        }


        public async Task SetTreasureHuntContent()
        {

            // 🔥 fetch all treasures directly
            var allTreasures = await SocialLoginManager.Instance.GetAllTreasures();

            List<TreasureInfo> treasureInfoList = new List<TreasureInfo>();

            foreach (var treasure in allTreasures)
            {
                var info = new TreasureInfo
                {
                    TreasureID = treasure.uuid,
                    BusinessUUID = treasure.business_id,

                    TreasureName = treasure.treasure_name,
                    TreasureDescription = treasure.treasure_description,
                    TreasureImageIndex = treasure.image_index,

                    RewardType = treasure.reward_type,
                    FreePrizeName = treasure.free_prize_name,

                    TreasureStatus = treasure.treasure_status,

                    TreasureDiscount = treasure.treasure_discount,
                    TreasureFrequency = treasure.treasure_frequency,

                    Address = treasure.address,
                    // some saved coins have lat/lon swapped -> fix here so the tracking route works
                    Latitude = System.Math.Abs(treasure.latitude) > 90 ? treasure.longitude : treasure.latitude,
                    Longitude = System.Math.Abs(treasure.latitude) > 90 ? treasure.latitude : treasure.longitude,

                    // 🔥 no claim info here (map only shows base data)
                    //IsLocked = false,
                    // ScannedTime = treasure.treas
                };

                treasureInfoList.Add(info);
            }

            Debug.Log($"Downloading treasure info, we got total {treasureInfoList.Count} treasures from DB");

            Gameplay.TreasureInfoList = new List<TreasureInfo>();

            Gameplay.TreasureInfoList = treasureInfoList;

            // 🔥 load textures
            // Gameplay.TreasureTexturesDictionary.Clear();

            // foreach (var info in treasureInfoList)
            // {
            //     var texture2D = await SocialLoginManager.Instance.DownloadTexture(
            //         info.TreasureImageIndex,
            //         SocialLoginManager.TREASURE_HUNT_BUCKET
            //     );

            //     Gameplay.TreasureTexturesDictionary[info.TreasureID] = texture2D;
            // }

            // Debug.Log($"Downloaded {Gameplay.TreasureTexturesDictionary.Count} treasure textures");
        }


        /// <summary>
        /// Sets the popUp duck notification set by admin from the backend
        /// </summary>
        async Task SetNotificationPopupContent()
        {
            var notificationModels = await SocialLoginManager.Instance.FetchNotificationModelData();

            if (notificationModels == null || notificationModels.Count == 0)
            {
                Debug.Log($"No notifications");
                return;
            }

            List<NotificationData> notificationDataList = new List<NotificationData>();
            foreach (var model in notificationModels)
            {
                var data = JsonHelper.ToJson<NotificationData>(model.notificationData);
                notificationDataList.Add(data);
            }

            Gameplay.CurrentNotificationData = notificationDataList.FirstOrDefault(not => not.IsActive);

            Debug.Log($"New content setup, notification loaded...");
        }



        async Task SetCustomIconContent()
        {
            // fetch all the custom icons and then disperse them on the map


            var customIconModelsList = await SocialLoginManager.Instance.FetchCustomIconModelData();

            if (customIconModelsList == null || customIconModelsList.Count == 0)
            {
                Debug.Log($"No custom icons...");
                return;
            }

            List<CustomIconInfo> mainList = new List<CustomIconInfo>();

            foreach (var model in customIconModelsList)
            {
                // skip malformed rows so one bad icon can't abort the rest of the content loading (treasures etc.)
                if (model == null) continue;
                var customIconData = JsonHelper.ToJson<CustomIconInfo>(model.CustomIconData);
                if (customIconData == null || string.IsNullOrEmpty(customIconData.ImageIndex)) continue;

                mainList.Add(customIconData);

                // also download the textures for each custom icon as well
                Texture2D texture = null;
                try
                {
                    texture = await SocialLoginManager.Instance.DownloadTexture(customIconData.ImageIndex, SocialLoginManager.CUSTOMICON_BUCKET_NAME);
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"Custom icon texture download failed for {customIconData.ImageIndex} => {e.Message}");
                }

                // don't cache failed downloads, so a later load can retry them
                if (texture != null && Gameplay.CustomIconsTexturesDictionary.ContainsKey(customIconData.ImageIndex) == false)
                {
                    Gameplay.CustomIconsTexturesDictionary.Add(customIconData.ImageIndex, texture);
                }
            }


            Gameplay.CustomIconInfoDataList = mainList;
            Debug.Log($"New content setup, custom icons loaded...");


        }



        async Task SetBroadcastingContent()
        {

            List<BroadcastPopupInfo> _broadcastPopupInfoList = new List<BroadcastPopupInfo>();
            Dictionary<string, Texture2D> _broadcastingTexturesDictionary = new Dictionary<string, Texture2D>();



            var broadcastModels = await SocialLoginManager.Instance.FetchBroadcastingPopupData();
            if (broadcastModels == null) return;

            foreach (var model in broadcastModels)
            {
                var data = JsonHelper.ToJson<BroadcastPopupInfo>(model.broadcastPopupData);
                _broadcastPopupInfoList.Add(data);
            }

            // load textures as well
            foreach (var info in _broadcastPopupInfoList)
            {
                var texture2D = await SocialLoginManager.Instance.DownloadTexture(info.ImageIndex);
                // var texture2DSecondary = await SocialLoginManager.Instance.DownloadTexture(info.ImageIndexSecondary);
                _broadcastingTexturesDictionary.Add(info.ImageIndex, texture2D);
                // _broadcastingTexturesDictionary.Add(info.ImageIndexSecondary, texture2DSecondary);
            }

            foreach (var pair in _broadcastingTexturesDictionary)
            {
                Debug.Log($"Testing textures, Key {pair.Key}, value {pair.Value}");
            }

            // Guard — if list is still empty after fetch, don't proceed
            if (_broadcastPopupInfoList.Count == 0)
            {
                Debug.LogWarning("Broadcast list is empty!");
                return;
            }

            if (_broadcastingTexturesDictionary == null)
            {
                Debug.LogWarning("Broadcast textures list is empty");
                return;
            }

            // now apply to the gameplay static class
            Debug.Log($"New content setup, broadcasting loaded...");
            Gameplay.BroadcastPopupDataList = _broadcastPopupInfoList;
            Gameplay.BroadcastingTexturesDictionary = _broadcastingTexturesDictionary;

            // int maxTimes = 124;
            // int index = 0;

            // while (index < maxTimes)
            // {
            //     Debug.Log($"Setting the broadcast, index is {index}");

            //     foreach (var info in _broadcastPopupInfoList)
            //     {
            //         _mapAeroplane.SetUI_MapAeroplane(info, false);
            //         await UniTask.WaitForSeconds(1f);
            //         _mapAeroplane.SetUI_MapAeroplane(info, true);

            //         // get the relative texture and apply it as well
            //         var relativeTexture = _broadcastingTexturesDictionary.Where(pair => pair.Key == info.ImageIndex)
            //             ?.FirstOrDefault();
            //         _mapAeroplane.SetUI_DynamicImg(relativeTexture.Value.Value);

            //         await UniTask.WaitForSeconds(3.5f);
            //         await UniTask.WaitForSeconds(info.BroadcastPopupFrequency);
            //         index++;
            //     }
            // }
        }


        // public async void OnClickOpenMap()
        // {
        //     LoadingUI.SetUI_Loading("Give us a few seconds so we can get things ready...", true);
        //     // await UniTask.WaitForSeconds(0.5f);
        //     // SceneManager.LoadScene("CitySimulator");
        //      await SceneManager.LoadSceneAsync("CitySimulator");
        // }


        // public async void OnClickOpenMap()
        // {
        //     LoadingUI.SetUI_Loading("Give us a few seconds so we can get things ready...", true, true, 0);

        //     AsyncOperation operation = SceneManager.LoadSceneAsync("CitySimulator");
        //     operation.allowSceneActivation = false;

        //     float displayedProgress = 0f;

        //     while (!operation.isDone)
        //     {
        //         float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);

        //         // Smoothly move UI progress
        //         displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.deltaTime);

        //         LoadingUI.SetUI_Loading(
        //             "Give us a few seconds so we can get things ready...",
        //             true,
        //             true,
        //             displayedProgress
        //         );

        //         if (displayedProgress >= 1f && operation.progress >= 0.9f)
        //         {
        //             await UniTask.Delay(200);
        //             operation.allowSceneActivation = true;
        //         }

        //         await UniTask.Yield();
        //     }
        // }

        private bool _isOpeningMap = false;

        public async void OnClickOpenMap()
        {
            // ignore repeated taps while the map scene is already loading
            if (_isOpeningMap)
                return;

            if (LoadingUI == null)
                return;

            _isOpeningMap = true;

            LoadingUI.SetUI_Loading("Give us a few seconds so we can get things ready...", true, true, 0f);

            AsyncOperation operation = SceneManager.LoadSceneAsync("CitySimulator");
            if (operation == null)
            {
                _isOpeningMap = false;
                return;
            }

            // hold activation until the loop below finishes, otherwise the scene switches as soon as it's loaded
            operation.allowSceneActivation = false;

            float displayedProgress = 0f;
            float minLoadDuration = 2f; // set 3f, 4f, or 5f
            float elapsedTime = 0f;
            await UniTask.Delay(400);


            while (true)
            {
                elapsedTime += Time.deltaTime;

                // timer-based progress for minimum loading duration
                float timeProgress = Mathf.Clamp01(elapsedTime / minLoadDuration);

                // real scene progress (0 to 1)
                float realProgress = Mathf.Clamp01(operation.progress / 0.9f);

                // bar should respect both smooth timing and real loading
                // this makes bar fill slowly, but never exceed actual load too much
                float targetProgress = Mathf.Min(timeProgress, realProgress);

                displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, 0.8f * Time.deltaTime);

                if (LoadingUI != null)
                {
                    LoadingUI.SetUI_Loading(
                        "Give us a few seconds so we can get things ready...",
                        true,
                        true,
                        displayedProgress
                    );
                }

                // scene opens only when BOTH are complete
                if (timeProgress >= 1f && operation.progress >= 0.9f && displayedProgress >= 0.99f)
                {
                    if (LoadingUI != null)
                    {
                        LoadingUI.SetUI_Loading(
                            "Give us a few seconds so we can get things ready...",
                            true,
                            true,
                            1f
                        );
                    }

                    await UniTask.Delay(200);
                    if (operation != null)
                        operation.allowSceneActivation = true;
                    break;
                }

                await UniTask.Yield();
            }
        }

        public void OnClickRememberMe()
        {
            RememberMeTick.enabled = !RememberMeTick.enabled;
            if (RememberMeTick.enabled)
            {
                Debug.Log($"Check test, 1");
                PlayerPrefs.SetInt("AutoLogin", 1);
                PlayerPrefs.Save();
            }
            else
            {
                Debug.Log($"Check test, destroyed");
                PlayerPrefs.DeleteKey("AutoLogin");
                PlayerPrefs.Save();
            }
        }

        [ContextMenu("Check autologin status")]
        void Check() => Debug.Log($"Autlogin status {CanDoAutoLogin()}");

        private bool CanDoAutoLogin()
        {
            return PlayerPrefs.HasKey("AutoLogin");
        }


        private async Task<BannedInfo> IsCurrentUserBanned()
        {
            // first for banning and stuff
            var userModel =
                await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser
                    .Email);

            //Debug.Log($"Conditions {userModel != null}, {userModel.bannedInfo != string.Empty}");

            if (userModel != null && userModel.bannedInfo != string.Empty)
            {
                // convert to json to check if we are benned or not
                var bannedInfo = JsonHelper.ToJson<BannedInfo>(userModel.bannedInfo);

                // if(bannedInfo==null) return null;

                // if (bannedInfo.IsBanned)
                // {
                //     //LoadingUI.SetUI_Loading("", false);
                //     //ConfirmUI.SetUI_Confirm(isConfirmed => { }, $"You're currently banned and here is the reason\n\n'{bannedInfo.ActionReason}'", true);

                //     return bannedInfo;
                // }
                return bannedInfo;
            }

            return null;
        }


        [ContextMenu("Check AutoLogin")]
        // async void CheckForAutoLogin()
        // {
        //     SigninPanel.SetActive(false);
        //     if (SupabaseManager.Instance != null &&
        //     SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser != null &&
        //     !string.IsNullOrEmpty(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email))
        //     {
        //         Debug.Log($"Autologin test, 4");
        //         if (CanDoAutoLogin())
        //         {

        //             SignoutBtn.SetActive(true);
        //             // just load the window so user can manually select whether to continue as a user or business
        //             LoadingUI.SetUI_Loading("", false);
        //             UserOrBusinessSelectionPanel.SetActive(true);
        //             // update the welcome text here
        //             WelcomeText.text = $"Welcome {SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email)}";
        //             SigninPanel.SetActive(false);
        //             return;

        //             Debug.Log($"Autologin test, 1");
        //             LoadingUI.SetUI_Loading("Let us load the map...", true);
        //             await UniTask.WaitForSeconds(2.0f);
        //             SceneManager.LoadScene(1);
        //             return;
        //             //PanelToEnableAfterSignin.SetActive(true);
        //             DuckyDollarManager.Instance.EnableAnimations();
        //             DoAfterSigning();
        //             RememberMeTick.enabled = true;
        //             SimpleSigninManager.Instance.IsUserSignedin = true;

        //             //await UniTask.WaitForSeconds(1.0f);
        //             LoadingUI.SetUI_Loading("", false);
        //         }
        //         else
        //         {
        //             await UniTask.WaitForSeconds(1.0f);
        //             LoadingUI.SetUI_Loading("", false);
        //             Debug.Log($"Autologin test, 2");
        //             SigninPanel.SetActive(true);
        //             //PanelToEnableAfterSignin.SetActive(false);
        //             DuckyDollarManager.Instance.DisableAnimations();
        //             RememberMeTick.enabled = false;
        //         }
        //     }
        //     else
        //     {
        //         SigninPanel.SetActive(true);
        //         await UniTask.WaitForSeconds(1.0f);

        //         LoadingUI.SetUI_Loading("", false);
        //         Debug.Log($"Autologin test, 3");
        //         //PanelToEnableAfterSignin.SetActive(false);
        //         DuckyDollarManager.Instance.DisableAnimations();
        //         RememberMeTick.enabled = false;
        //     }
        // }
        async void CheckForAutoLogin()
        {
            SigninPanel.SetActive(false);
            LoadingUI.SetUI_Loading("Initializing...", true);

            // Wait until Supabase is ready
            await UniTask.WaitUntil(() =>
                SupabaseManager.Instance != null &&
                SupabaseManager.Instance.IsInitialized
            );

            var user = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;

            if (user != null && !string.IsNullOrEmpty(user.Email) && CanDoAutoLogin())
            {
                await UniTask.WaitForSeconds(3.0f);
                LoadingUI.SetUI_Loading("", false);
                UserOrBusinessSelectionPanel.SetActive(true);
                WelcomeText.text =
                    $"Welcome {SocialLoginManager.Instance.GetUsernameFromEmail(user.Email)}";
                SignoutBtn.SetActive(true);

                Session.IsGuest = false;


                DoAfterSigning();
                return;
            }

            await UniTask.WaitForSeconds(3.0f);

            LoadingUI.SetUI_Loading("", false);
            SigninPanel.SetActive(true);
        }


        public void OnClickMainMenuBtn()
        {
            //tWork
            // Debug.LogError("AutoLoginOnBusinessMainMenu");

            // if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
            // {
            Debug.LogError("AutoLoginOnBusinessMainMenu");
            SupabaseManager.Instance.AutoLoginOnBusinessMainMenu = true;
            SceneManager.LoadScene(0);
            // }
        }

        private async Task<bool> UpdateFirstInfoForClientOnSignin(User user)
        {
            var fetchedData =
                await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser
                    .Email);
            if (fetchedData == null)
            {
                var result = await SocialLoginManager.Instance.UpdateUserTable(new UserModel
                {
                    authId = user.Id,
                    email = user.Email,
                    username = SocialLoginManager.Instance.GetUsernameFromEmail(user.Email),
                    userScanInfo = ""
                });

                return true;
            }


            return false;
        }


        #region Callbacks

        public void OnSignout(bool obj)
        {
            // Business flow only lasts for the current authentication session
            AuthFlowTracker.Reset();

            // PanelToEnableAfterSignin.SetActive(false);
            // SigninPanel.SetActive(true);
            // just restart the scene :)
            PlayerPrefs.DeleteKey("AutoLogin");
            PlayerPrefs.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }


        public async void OnAppleSignin(User user)
        {
            // show more loading for sending this email info into theb supabase storage
            await SocialLoginManager.Instance.AddUserEmailToSupabseStorage(user);
            await UpdateFirstInfoForClientOnSignin(user);

            Debug.Log($"Just signed in with apple");
            DoAfterSigning();
        }


        public async void OnGoogleSignin(User user)
        {
            // show more loading for sending this email info into theb supabase storage
            await SocialLoginManager.Instance.AddUserEmailToSupabseStorage(user);
            await UpdateFirstInfoForClientOnSignin(user);

            Debug.Log($"Just signed in with google");
            DoAfterSigning();
        }

        private void OnPasswordUpdated(bool isPasswordSuccessfullyUpdated, string newPassword)
        {
            // you can do whatever you want here, btw there's actually not any need though...
        }


        private async void OnRegister(User user)
        {
            Debug.Log($"Register callback test, 1");
            if (user == null) return;

            // Signed up through "Add Your Bussiness" -> this account is a Business account
            if (AuthFlowTracker.Current == AuthFlowType.Business)
                AccountTypeStore.MarkBusinessLocal(user.Email);


            // show more loading for sending this email info into theb supabase storage
            await SocialLoginManager.Instance.AddUserEmailToSupabseStorage(user);

            ConfirmUI.SetUI_Confirm(isConfirmed => { },
                $"A verification link has been sent to {user.Email}, you can sign in after verifying it...", true);

            return;

            Debug.Log($"Register callback test, 2");
            // do the auto login again
            //PanelToEnableAfterSignin.SetActive(true);
            DuckyDollarManager.Instance.gameObject.SetActive(true);
        }

        public async void OnSignin(User user)
        {
            //await UpdateFirstInfoForClientOnSignin(user);
            Debug.Log($"Signin callback test, 1");
            if (user == null) return;
            Debug.Log($"Signin callback test, 2");
            // do the auto login
            DoAfterSigning();

            // Special case for guest sign-in
            if (Session.IsGuest == false) return;
            OnClickUserBtn();
        }

        #endregion


        #region User & Business

        public async void OnClickUserBtn()
        {
            LoadingUI.SetUI_Loading("Validating...", true);


            var bannedInfo = await IsCurrentUserBanned();
            //Debug.Log($"Banned status on user {bannedInfo.IsBanned}");
            // if (bannedInfo == null)
            // {
            //     LoadingUI.SetUI_Loading("", false);
            //     ConfirmUI.SetUI_Confirm(isConfirmed => { }, "Error loading data, try restarting the app...", true);
            //     return;

            // }

            if (bannedInfo != null && bannedInfo.IsBanned)
            {
                LoadingUI.SetUI_Loading("", false);
                ConfirmUI.SetUI_Confirm(isConfirmed => { },
                    $"You're currently banned and here is the reason \n\n'{bannedInfo.ActionReason}'", true);
                return;
            }
            else
            {
                SupabaseManager.Instance.OnSelectGameTypeUser();
                PanelToEnableAfterUserSignin.SetActive(true);
                PanelToEnableAfterBusinessSignin.SetActive(false);
                UserPart.SetActive(true);
                LoadingUI.SetUI_Loading("", false);
                ConfirmUI.SetUI_Confirm(isConfirmed => { }, "", false);

                // here the person is actually signing in as a user head
                UserOrBusinessSelectionPanel.SetActive(false);

                PanelToEnableAfterUserSignin.SetActive(true);
            }
        }

        public void OnClickStartYourBusiness()
        {
            // and here the person is actually signing in as a business head
            UserOrBusinessSelectionPanel.SetActive(false);
        }

        #endregion

        #region Auth flow (Business vs Normal)

        /// Login screen buttons decide which flow the user is in.
        private void HookAuthFlowButtons()
        {
            if (SigninPanel == null) return;
            var signin = SigninPanel.transform;

            HookFlowButton(signin, "MainSigninContent/Add Bussiness_Btn", AuthFlowType.Business);
            HookFlowButton(signin, "MainSigninContent/CreateAccountBtn", AuthFlowType.Normal); // "New User"
            HookFlowButton(signin, "MainSigninContent/GuesSignin", AuthFlowType.Normal);       // "Login as Guest"
        }

        private void HookFlowButton(Transform root, string path, AuthFlowType flow)
        {
            var t = root.Find(path);
            var btn = t != null ? t.GetComponent<Button>() : null;
            if (btn == null)
            {
                Debug.LogWarning($"[AuthFlow] Button not found: {root.name}/{path}");
                return;
            }

            btn.onClick.AddListener(() => AuthFlowTracker.Set(flow));
        }

        /// Business flow -> only BusinessBtnNew, Normal flow -> only UserBtn.
        private void ApplyUserBusinessOptionVisibility()
        {
            if (UserOrBusinessSelectionPanel == null) return;
            var panel = UserOrBusinessSelectionPanel.transform;

            if (UserOptionBtn == null)
            {
                var t = panel.Find("Content/UserBtn");
                if (t != null) UserOptionBtn = t.gameObject;
            }

            if (BusinessOptionBtn == null)
            {
                var t = panel.Find("Content/BusinessBtnNew");
                if (t != null) BusinessOptionBtn = t.gameObject;
            }

            User currentUser = null;
            if (SupabaseManager.Instance != null && SupabaseManager.Instance.SupabaseClient != null)
                currentUser = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;

            // Logged in through "Add Your Bussiness" -> make this account permanently Business
            if (AuthFlowTracker.Current == AuthFlowType.Business && currentUser != null)
            {
                AccountTypeStore.MarkBusinessLocal(currentUser.Email);
                AccountTypeStore.MarkBusinessOnServer().Forget();
            }

            bool isBusiness = AuthFlowTracker.Current == AuthFlowType.Business ||
                              AccountTypeStore.IsBusiness(currentUser);
            if (UserOptionBtn != null) UserOptionBtn.SetActive(!isBusiness);
            if (BusinessOptionBtn != null) BusinessOptionBtn.SetActive(isBusiness);

            Debug.Log($"[AuthFlow] UserBusinessOption shown as {(isBusiness ? "Business" : "Normal")} account " +
                      $"(entry flow: {AuthFlowTracker.Current})");
        }

        #endregion

        private async void DoAfterSigning()
        {
            Debug.Log($"Doing the after signing maths");
            IsLoggedIn = true;
            LoadingUI.SetUI_Loading("", false);
            UserOrBusinessSelectionPanel.SetActive(true);
            ApplyUserBusinessOptionVisibility();
            //PanelToEnableAfterSignin.SetActive(true);
            SigninPanel.SetActive(false);
            DuckyDollarManager.Instance?.EnableAnimations();

            // update the welcome text here
            WelcomeText.text =
                $"Welcome {SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email)}";


            // loading dynamic content
            await UniTask.WaitUntil(() => SocialLoginManager.Instance != null);
            if (_isDynamicContentLoaded) return;
            _isDynamicContentLoaded = true;
            Debug.Log($"Loading dynamic content...");
            await SetNotificationPopupContent();
            await SetBroadcastingContent();
            await SetCustomIconContent();
            await SetTreasureHuntContent();

            // they will surely be downloaded by the time user gets to open the map
        }


        // public async void OnClickLeaderboard()
        // {
        //     LoadingUI.SetUI_Loading("Fetching top users...", true);
        //     var userModelList = await SocialLoginManager.Instance.FetchUsersForLeaderboard(10);


        //     await UniTask.WaitForSeconds(UnityEngine.Random.Range(2f, 2f));  // let the user see this loading msg for good UX

        //     HomePanel.SetActive(false);
        //     LoadingUI.SetUI_Loading("", false);

        //     await UniTask.WaitForSeconds(.5f);

        //     LeaderboardContentAnim.CrossFade("Display", .1f);


        //     if (userModelList != null)
        //     {
        //         CurrentLeaderboardManager.gameObject.SetActive(true);

        //         List<LeaderboardData> leaderboardDataList = new List<LeaderboardData>();

        //         foreach (var user in userModelList)
        //         {
        //             var leaderboardData = new LeaderboardData
        //             {
        //                 Name = user.username,
        //                 TotalDiscountsCollected = user.totalDiscountCollected
        //             };

        //             leaderboardDataList.Add(leaderboardData);
        //         }
        //         CurrentLeaderboardManager.SetFullLeaderboardData(leaderboardDataList);
        //     }

        // }

        public async void OnClickLeaderboard()
        {
            LoadingUI.SetUI_Loading("Fetching top users...", true);

            // Rank by total distance covered across treasure claims
            var leaderboardDataList =
                await SocialLoginManager.Instance.RankUsersByTreasureClaimCount(10);

            await UniTask.WaitForSeconds(UnityEngine.Random.Range(2f,
                2f)); // Let the user see this loading message for good UX

            HomePanel.SetActive(false);
            LoadingUI.SetUI_Loading("", false);

            await UniTask.WaitForSeconds(.5f);

            // The panel must be active before its Animator can play "Display"
            // (an Animator on an inactive object ignores CrossFade)
            CurrentLeaderboardManager.gameObject.SetActive(true);

            LeaderboardContentAnim.CrossFade("Display", .1f);

            if (LeaderboardTopPlayerNameText != null)
            {
                string userName;
                var currentEmail = SupabaseManager.Instance?.SupabaseClient?.Auth?.CurrentUser?.Email;
                if (Session.IsGuest || string.IsNullOrEmpty(currentEmail))
                    userName = "Guest";
                else
                    userName = SocialLoginManager.Instance.GetUsernameFromEmail(currentEmail);

                LeaderboardTopPlayerNameText.text = userName;
            }

            // Fill the list (stays empty when nobody has collected a coin yet, same as the CitySimulator leaderboard)
            {
                List<LeaderboardData> leaderboardEntries = new List<LeaderboardData>();

                for (int i = 0; leaderboardDataList != null && i < leaderboardDataList.Count; i++)
                {
                    var leaderboardData = leaderboardDataList[i];
                    var leaderboardEntry = new LeaderboardData
                    {
                        Name = leaderboardData.Name,
                        Rank = i + 1,
                        TotalDiscountsCollected = leaderboardData.TotalDiscountsCollected, // coins
                        DistanceMeters = leaderboardData.DistanceMeters,
                        LandmarkMeters = leaderboardData.LandmarkMeters,
                        Steps = leaderboardData.Steps
                    };

                    leaderboardEntries.Add(leaderboardEntry);
                }

                CurrentLeaderboardManager.SetFullLeaderboardData(leaderboardEntries);
            }
        }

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
            if (SimpleSigninManager.Instance != null)
            {
                SimpleSigninManager.Instance.SigninEvent -= OnSignin;
                SimpleSigninManager.Instance.RegisterEvent -= OnRegister;
                SimpleSigninManager.Instance.GoogleSigninEvent -= OnGoogleSignin;
            }

            if (SupabaseLocalAuthListener.Instance != null)
                SupabaseLocalAuthListener.Instance.SigninWithGoogleEvent -= OnSignin;

            if (PasswordResetManager.Instance != null)
                PasswordResetManager.Instance.PasswordUpdatedEvent -= OnPasswordUpdated;
        }
    }
}