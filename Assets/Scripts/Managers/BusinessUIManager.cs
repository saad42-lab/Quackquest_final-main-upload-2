using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using DashingDuck.Business;
using DashingDuck.Enums;
using DashingDuck.IAP;
using DashingDuck.Scriptables;
using DashingDuck.UI;
using JetBrains.Annotations;
using Mapbox.Examples;
using Mapbox.Json;
using Mapbox.Platform;
using Supabase.Core;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZXing.QrCode;
using Util = TeaSort.Util;

namespace DashingDuck
{
    public class BusinessUIManager : MonoBehaviour
    {
        public static BusinessUIManager Instance;

        [Tooltip(
            "The user has a really long data to upload things, so there are navigation items beneath the screen, this enum is helpful as when if the user uploads hald the data and then turn off the app so the next time he opens it up, the backend exactly knows from where to keep up and continue")]
        public BusinessInitializationStatus CurrentInitializationStatus;

        public UI_BusinessNavigationBtn[] BusinessNavigationUIs;
        [SerializeField] private BusinessAvatarCollection _businessAvatarCollection;
        public BusinessAvatarCollection GetBusinessAvatarCollection() => _businessAvatarCollection;
        [SerializeField] private UI_MenuAvatar _menuAvatarUIPrefab;
        [SerializeField] private Transform _menuAvatarUIParent;
        [SerializeField] private UI_BusinessAvatarMenu _businessAvatarMenu;
        [SerializeField] private List<UI_MenuAvatar> _spawnedMenuAvatarList = new List<UI_MenuAvatar>();
        [SerializeField] private Image _profileImg;
        private GameObject _selectionDucky;

        private UI_MenuAvatar _currentSelectedMenuAvatar;

        public bool AreAvatarsLoadedInTheMenu = false;

        public Button SwitchUserBtn;


        // for input fields
        private string _firstName;
        private string _middleName;
        private string _lastName;
        private string _address;
        private string _street;
        private string _city;
        private string _state;
        private string _streetNo;

        // Business profile sections

        [Tooltip(
            "Probably the last part btn of the introduction section that takes us to the Profile part so we can load and fetch sections and let the user engage in this part")]
        public Button BusinessIntroductionNextBtn;

        [SerializeField] private TMP_Text _section2Address;
        [SerializeField] private TMP_Text _section2Street;
        [SerializeField] private TMP_Text _section2City;
        [SerializeField] private TMP_Text _section2State;
        public UI_BusinessSection Section1;
        public UI_BusinessSection Section2;
        public UI_BusinessSection Section3;
        public UI_BusinessSection Section4;


        public UI_BusinessQR BusinessQRUI;
        public Transform QRUIParent;


        private List<UI_BusinessQR> _spawnedQRList = new List<UI_BusinessQR>();

        public Button GoToMapBtn;

        public UI_UserHelp UserHelpUI;
        public bool IsTestingForIAP = true;




        public async void OnClickBusinessBtn()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            var subscriptionOptionUI = UserUIManager.Instance.SubscriptionOptionUI;
            var confirmUI = UserUIManager.Instance.ConfirmUI;

            // set for testing purposes
            if (IsTestingForIAP)
            {
                //EnableBusinessContent();

                //confirmUI.SetUI_Confirm(isConfirmed => { }, "You can use the in-app purchasing once the bundle is live on play console...", true);
                loadingUI.SetUI_Loading("We are giving you temporary access to business side until the game is live on Play Console...", true);
                var _businessUserModel = await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
                if (_businessUserModel == null)
                {
                    var model = new BusinessUserModel
                    {
                        id = UnityEngine.Random.Range(0, 1000),
                        bannedInfo = "",
                        businessInitializationStatus = BusinessInitializationStatus.NULL.ToString(),
                        businessName = "",
                        city = "",
                        email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email,
                        firstName = "",
                        isBusinessActivated = false,
                        lastName = "",
                        middleName = "",
                        profileAvatarIndex = "",
                        qrData = "",
                        scanInfo = "",
                        state = "",
                        street = "",
                        username = "",
                        zipCode = "",
                        shopCategory = "",
                        subscriptionInfo = "",
                        uuid = Guid.NewGuid().ToString(),
                    };

                    SubscriptionInfo info = new SubscriptionInfo
                    {
                        CurrentSubscriptionType = SubscriptionType.monthly.ToString(),
                        StartDate = DateTime.Today.ToString("yyyy-MM-dd"), // storing as a string
                        EndDate = DateTime.Today.AddMonths(1).ToString("yyyy-MM-dd") // storing as a string
                    };

                    model.subscriptionInfo = JsonHelper.FromJson<SubscriptionInfo>(info);

                    await SocialLoginManager.Instance.UploadBusinessUserData(model, true);
                    await UniTask.WaitForSeconds(2.5f);

                    loadingUI.SetUI_Loading("", false);
                    return;
                }

            }




            loadingUI.SetUI_Loading("Validating user...", true);

            // first authenticate if the business active subscription...
            var businessUserModel = await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

            //Debug.Log($"Conditions {businessUserModel != null}, {businessUserModel.bannedInfo != string.Empty}");

            if (businessUserModel != null && businessUserModel.bannedInfo != string.Empty)
            {
                // convert to json to check if we are benned or not
                var bannedInfo = JsonHelper.ToJson<BannedInfo>(businessUserModel.bannedInfo);

                if (bannedInfo != null && bannedInfo.IsBanned)
                {
                    loadingUI.SetUI_Loading("", false);
                    confirmUI.SetUI_Confirm(isConfirmed => { }, $"You're currently banned and here is the reason\n\n'{bannedInfo.ActionReason}'", true);

                    return;
                }

            }


            if (businessUserModel == null || businessUserModel.subscriptionInfo == string.Empty || businessUserModel.subscriptionInfo == null)
            {
                Debug.Log($"Subscription main 1");
                // if it's empty then it means the user has entered this for the first time and we need to ask for permission, be displaying a popup UI for this
                loadingUI.SetUI_Loading("", false);
                subscriptionOptionUI.SetUI_SubscriptioOption("You need an active subscription to use the business model, Please choose your desired subscription timeline...",
                async (subscriptionSelected, isPaymentSuccessful) =>
                {
                    if (subscriptionSelected == SubscriptionType.monthly)
                    {
                        // use the IAP
                        if (isPaymentSuccessful)
                        {
                            OnSubscriptionSuccessful(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                        else
                        {
                            OnSubscriptionFailed(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }

                    }
                    else if (subscriptionSelected == SubscriptionType.yearly)
                    {
                        // use the IAP
                        if (isPaymentSuccessful)
                        {
                            OnSubscriptionSuccessful(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                        else
                        {
                            OnSubscriptionFailed(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                    }
                    else
                    {
                        // no subscription, user can't proceed further for setting up his business
                        confirmUI.SetUI_Confirm(isConfirmed => { }, "We respect your decision, but you need to subscribe first for setting up your Dashing Duckies business...", true);
                        subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                        return;
                    }
                }
                );
            }

            // now since we come down here, check if the subscription is active or not
            // if (businessUserModel.subscriptionInfo == string.Empty || businessUserModel == null)
            // {
            //     loadingUI.SetUI_Loading($"Couldn't get your subscription {businessUserModel.username}, try again in a few minutes...", true);
            //     await UniTask.WaitForSeconds(2.0f);
            //     loadingUI.SetUI_Loading("", false);
            // }

            else
            {
                Debug.Log($"Subscription main 2");
                var validSubscriptionInfo = JsonHelper.ToJson<SubscriptionInfo>(businessUserModel.subscriptionInfo);

                // Parse StartDate and EndDate to DateTime
                DateTime startDate = DateTime.Parse(validSubscriptionInfo.StartDate);
                DateTime endDate = DateTime.Parse(validSubscriptionInfo.EndDate);

                bool subscriptionEnded = DateTime.Today > endDate;

                if (subscriptionEnded)
                {
                    loadingUI.SetUI_Loading("", false);
                    confirmUI.SetUI_Confirm(isConfirmed =>
                    {
                        // now give the user another option to subscribe to it
                        subscriptionOptionUI.SetUI_SubscriptioOption("You need an active subscription to use the business model, Please choose your desired subscription timeline...",
                async (subscriptionSelected, isPaymentSuccessful) =>
                {
                    if (subscriptionSelected == SubscriptionType.monthly)
                    {
                        // use the IAP
                        if (isPaymentSuccessful)
                        {
                            OnSubscriptionSuccessful(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                        else
                        {
                            OnSubscriptionFailed(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }

                    }
                    else if (subscriptionSelected == SubscriptionType.yearly)
                    {
                        // use the IAP
                        if (isPaymentSuccessful)
                        {
                            OnSubscriptionSuccessful(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                        else
                        {
                            OnSubscriptionFailed(subscriptionSelected, businessUserModel);
                            subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                            return;
                        }
                    }
                    else
                    {
                        // no subscription, user can't proceed further for setting up his business
                        confirmUI.SetUI_Confirm(isConfirmed => { }, "We respect your decision, but you need to subscribe first for setting up your Dashing Duckies business...", true);
                        subscriptionOptionUI.SetUI_SubscriptioOption("", (subscriptionSelected, isPaymentSuccessful) => { }, false);
                        return;
                    }
                }
                );
                    }, $"Looks like your subscription has ended as the due date was {endDate.ToString("dd/MMMM/yyyy")}, you can renew it anytime you want...", true);
                }
                else
                {
                    // Keep the loading overlay up so Section 1 does not flash
                    // while BusinessPart starts and FetchAndUlockNavigation picks the real screen.
                    EnableBusinessContent();
                }
            }





        }

        public bool WasModelNull = false;

        private async void OnSubscriptionSuccessful(SubscriptionType subscriptionType, BusinessUserModel model)
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Saving subscription info...", true);

            // now here the payment is successful, we can store the information in the backend and let the user proceed further
            var startDate = DateTime.Today;
            var endDate = subscriptionType == SubscriptionType.monthly ? startDate.AddMonths(1) : startDate.AddYears(1);

            SubscriptionInfo info = new SubscriptionInfo
            {
                CurrentSubscriptionType = subscriptionType.ToString(),
                StartDate = startDate.ToString("yyyy-MM-dd"), // storing as a string
                EndDate = endDate.ToString("yyyy-MM-dd") // storing as a string
            };

            //bool wasModelNull = false;

            // here we also need to decide if the model then populate temp data otherwise set everything to null/empty string
            if (model == null && !WasModelNull)
            {
                WasModelNull = true;
                model = new BusinessUserModel
                {
                    id = UnityEngine.Random.Range(0, 1000),
                    bannedInfo = "",
                    businessInitializationStatus = BusinessInitializationStatus.NULL.ToString(),
                    businessName = "",
                    city = "",
                    email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email,
                    firstName = "",
                    isBusinessActivated = false,
                    lastName = "",
                    middleName = "",
                    profileAvatarIndex = "",
                    qrData = "",
                    scanInfo = "",
                    state = "",
                    street = "",
                    username = "",
                    zipCode = "",
                    shopCategory = "",
                    subscriptionInfo = "",
                    uuid = Guid.NewGuid().ToString(),
                };
                Debug.Log($"Subscription null");
                //model.subscriptionInfo = JsonHelper.FromJson<SubscriptionInfo>(info);
            }


            if (model != null) model.subscriptionInfo = JsonHelper.FromJson<SubscriptionInfo>(info);

            // now save it back to backend
            var isUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(model, WasModelNull);

            if (isUploaded)
            {
                // now allow the user to proceed further
                loadingUI.SetUI_Loading("Payment successful, you can setup your business now...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                EnableBusinessContent();
                return;
            }
            else
            {
                // error, user can't go forward
                loadingUI.SetUI_Loading("Payment error, try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                return;
            }

        }

        private async void OnSubscriptionFailed(SubscriptionType subscriptionType, BusinessUserModel model)
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("There was an error doing the payment, try again in a few minutes...", true);
            await UniTask.WaitForSeconds(1.5f);
            loadingUI.SetUI_Loading("", false);
            return;
        }


        private void EnableBusinessContent()
        {
            SupabaseManager.Instance.OnSelectGameTypeBusiness();
            var businessPart = UserUIManager.Instance.PanelToEnableAfterBusinessSignin;
            var userBusinessOption = UserUIManager.Instance.UserOrBusinessSelectionPanel;
            userBusinessOption.SetActive(false);
            businessPart.SetActive(true);
            businessPart.GetComponent<Animator>().CrossFade("Display", .1f);
        }


        /// <summary>
        /// When the user wants to select one of the avatars for his business profile
        /// </summary>
        public void OnClickProfileAvatarBtn()
        {
            // instantiate all the avatars as well first
            if (AreAvatarsLoadedInTheMenu == false)
            {
                foreach (var avatar in _businessAvatarCollection.GetAllBusinessAvatars())
                {
                    var newProfileAvatar = Instantiate(_menuAvatarUIPrefab, _menuAvatarUIParent);
                    newProfileAvatar.SetUI_MenuAvatar(avatar.AvatarSprite, avatar.AvatarID);
                    _spawnedMenuAvatarList.Add(newProfileAvatar);

                    // bind some events
                    newProfileAvatar.ClickEvent += OnClickSingleAvatarInMenu;
                }
            }

            AreAvatarsLoadedInTheMenu = true;

            _businessAvatarMenu.OpenMenu();
        }

        public void OnClickCloseProfileAvatarBtn()
        {
            _businessAvatarMenu.CloseMenu();
        }


        // callbacks for clicking and selecting your desired avatar profile
        public void OnClickSingleAvatarInMenu(UI_MenuAvatar menuAvatar)
        {
            //if (_currentSelectedMenuAvatar != null && _businessAvatarCollection != menuAvatar) _currentSelectedMenuAvatar.DisableAvatar();

            //menuAvatar.EnableAvatar();
            _currentSelectedMenuAvatar = menuAvatar;

            _businessAvatarMenu.SetUI_MainProfile(_currentSelectedMenuAvatar.GetAvatarSprite());
            _profileImg.sprite = _currentSelectedMenuAvatar.GetAvatarSprite();
        }

        private async void OnClickSwitchUser()
        {
            await SupabaseManager.Instance.SupabaseClient.Auth.SignOut();
            PlayerPrefs.DeleteKey("AutoLogin");
            PlayerPrefs.Save();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            // Section1.DisableSection();
            // Section2.DisableSection();
            // Section3.DisableSection();
            // Section4.DisableSection();
            // GetComponent<Animator>().CrossFade("Hide", .1f);
            // UserUIManager.Instance.UserOrBusinessSelectionPanel.gameObject.SetActive(true);
        }


        void Awake()
        {
            Instance = this;
        }

        async void Start()
        {
            foreach (var navigationUI in BusinessNavigationUIs) navigationUI.ClickEvent += OnClickBusinessNavigationUI;

            BusinessIntroductionNextBtn.onClick.AddListener(OnClickBusinessIntroductionNext);

            await UniTask.WaitUntil(() => SupabaseManager.Instance != null && SupabaseManager.Instance.IsInitialized);

            SwitchUserBtn.onClick.AddListener(OnClickSwitchUser);

            GoToMapBtn.onClick.RemoveAllListeners();
            // use the same guarded/controlled map loading as the user's Open Map button
            GoToMapBtn.onClick.AddListener(() =>
            {
                if (UserUIManager.Instance != null)
                    UserUIManager.Instance.OnClickOpenMap();
                else
                    SceneManager.LoadScene(1);
            });
            UserUIManager.Instance.StartYourBusinessBtn.onClick.AddListener(OnClickBusinessBtn);

            // fetching the information without button
            await FetchAndUlockNavigation();
        }


        private async void FetchQRData()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Fetching data...", true);

            var authUser = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;
            var responseModel = await SocialLoginManager.Instance.FetchBusinessUserData(authUser.Email);

            if (responseModel != null)
            {
                foreach (var previousQR in _spawnedQRList) Destroy(previousQR.gameObject);
                _spawnedQRList.Clear();

                loadingUI.SetUI_Loading("", false);

                // now instantiate them 
                var qrList = JsonHelper.ToJsonList<QRData>(responseModel.qrData);

                if (qrList.Count > 0)
                {
                    int index = 1;
                    foreach (var qr in qrList)
                    {
                        var newQrUI = Instantiate(BusinessQRUI, QRUIParent);
                        newQrUI.SetUI_QR(qr, index, () => { });
                        _spawnedQRList.Add(newQrUI);

                        index++;
                    }
                }
                else
                {
                    loadingUI.SetUI_Loading("No QRs found...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                }
            }
            else
            {
                loadingUI.SetUI_Loading("Couldn't fetch QRs...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
            }
        }

        /// <summary>
        /// When the user loads into the profile screen he needs to fetch some data so he knows which navigation he can still use and which he can't
        /// </summary>
        private async Task FetchAndUlockNavigation()
        {
            foreach (var navigation in BusinessNavigationUIs) navigation.IsContentCleared = false;

            // now fetch data and reEnable and reDisable them
            var client = SupabaseManager.Instance.SupabaseClient;
            var user = client.Auth.CurrentUser;

            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Hold on...", true);

            var response = await SocialLoginManager.Instance.FetchBusinessUserData(user.Email);

            if (response != null && response.firstName != string.Empty)
            {
                loadingUI.SetUI_Loading("", false);

                Debug.Log($"Fetching user data...");

                FillDataAfterFetched(response);

                // now get the sections, so we now last time at which max section was cleared
                if (response.businessInitializationStatus == BusinessInitializationStatus.section1.ToString())
                {
                    BusinessNavigationUIs[0].IsContentCleared = true;
                    BusinessNavigationUIs[0].DisableNavigation();
                    BusinessNavigationUIs[1].IsContentCleared = true;
                    BusinessNavigationUIs[1].EnableNavigation();
                    BusinessNavigationUIs[2].IsContentCleared = false;
                    BusinessNavigationUIs[3].IsContentCleared = false;

                    // now manage real sections as well
                    Section1.DisableSection();
                    Section3.DisableSection();
                    Section4.DisableSection();
                    Section2.EnableSection();

                    Section1.LockSection();


                    // setting upload data booleans
                    BusinessNavigationUIs[0].CanUploadData = false;
                    BusinessNavigationUIs[1].CanUploadData = false;
                    BusinessNavigationUIs[2].CanUploadData = true;
                }
                else if (response.businessInitializationStatus == BusinessInitializationStatus.section2.ToString())
                {
                    BusinessNavigationUIs[0].IsContentCleared = true;
                    BusinessNavigationUIs[1].IsContentCleared = true;
                    //BusinessNavigationUIs[1].EnableNavigation();
                    BusinessNavigationUIs[2].IsContentCleared = true;
                    BusinessNavigationUIs[2].EnableNavigation();
                    BusinessNavigationUIs[3].IsContentCleared = true;

                    Section1.DisableSection();
                    Section3.EnableSection();
                    Section4.DisableSection();
                    Section2.DisableSection();

                    FetchQRData();

                    // setting upload data booleans
                    BusinessNavigationUIs[1].CanUploadData = false;
                    BusinessNavigationUIs[2].CanUploadData = false;
                }

                else if (response.businessInitializationStatus == BusinessInitializationStatus.NULL.ToString())
                {
                    // the case where the user hasn't uploaded anything on either sections
                    BusinessNavigationUIs[0].IsContentCleared = true;
                    BusinessNavigationUIs[0].EnableNavigation();
                    BusinessNavigationUIs[1].IsContentCleared = false;
                    BusinessNavigationUIs[2].IsContentCleared = false;
                    BusinessNavigationUIs[3].IsContentCleared = false;
                }

                // also only the first 2 are of max priorities, if they are then let the user navigate to any navigation section he wants
            }
            else
            {
                // UserHelpUI.SetUI_UserHelp(
                //     "To go to next section, you can press the highlighted icon when you're done...",
                //     UI.NavigationType.profile);

                BusinessNavigationUIs[0].IsContentCleared = false;
                BusinessNavigationUIs[0].EnableNavigation();
                BusinessNavigationUIs[0].RespectiveSection.EnableSection();
                BusinessNavigationUIs[1].IsContentCleared = false;
                BusinessNavigationUIs[2].IsContentCleared = false;
                BusinessNavigationUIs[3].IsContentCleared = false;

                foreach (var ui in BusinessNavigationUIs) ui.CanUploadData = true;


                //loadingUI.SetUI_Loading("There was some issue fetching the data, try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
            }
        }


        private void FillDataAfterFetched(BusinessUserModel model)
        {
            // fill section 1 first
            Section1.FillData(model);
            Section2.FillData(model);
            Section3.FillData(model);
            Section4.FillData(model);
        }


        #region Callbacks

        /// <summary>
        /// "Add a QR" button: opens the same Add Treasure flow as the Treasure Hunt menu's Add button
        /// (free limit check -> map -> pick location -> Treasure Setup).
        /// The old discount-QR flow is kept below in OnClickAddNewQR_Legacy().
        /// </summary>
        public void OnClickAddNewQR()
        {
            if (TreasureHuntManager.Instance != null)
                TreasureHuntManager.Instance.OnClick_AddTreasureFinal();
            else
                Debug.LogWarning("[AddQR] TreasureHuntManager not found in scene.");
        }

        /// <summary>Old "Add a QR" flow (discount % + QR name). Not used by the button anymore.</summary>
        public async void OnClickAddNewQR_Legacy()
        {
            // now we need a new field confirm window and save this qr in the supabase as well
            var fieldConfirm = UserUIManager.Instance.FieldConfirmUI;
            var loadingUI = UserUIManager.Instance.LoadingUI;

            fieldConfirm.SetUI_Confirm(async (isConfirmed, qrContent) =>
            {
                if (isConfirmed)
                {
                    // save this into the supabase
                    await UniTask.WaitForSeconds(.5f);
                    fieldConfirm.SetUI_Confirm(async (isConfirmed, qrName) =>
                    {
                        if (isConfirmed)
                        {
                            if (qrContent == string.Empty || qrName == string.Empty)
                            {
                                // show the message that either field was empty and we cannot proceed for saving this QR for you...
                                loadingUI.SetUI_Loading("One of the QR fields is empty, make sure to fill them up...",
                                    true);
                                await UniTask.WaitForSeconds(3f);
                                loadingUI.SetUI_Loading("", false);
                                return;
                            }

                            if (int.TryParse(qrContent.Trim(), out int result))
                            {
                                // the qr content is 100% numeric
                            }
                            else
                            {
                                loadingUI.SetUI_Loading("Your QR is not numeric, make sure its a number...", true);
                                await UniTask.WaitForSeconds(3f);
                                loadingUI.SetUI_Loading("", false);
                                return;
                            }


                            loadingUI.SetUI_Loading("Saving your QR data...", true);

                            var authUser = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;
                            var userBusinessModel =
                                await SocialLoginManager.Instance.FetchBusinessUserData(authUser.Email);

                            if (userBusinessModel != null)
                            {
                                QRData newQRData = new QRData
                                {
                                    IsActive = true,
                                    QRName = qrName,
                                    Content = qrContent,
                                    uuid = userBusinessModel.uuid
                                };

                                var previousQRData = userBusinessModel.qrData;

                                List<QRData> listOfQRToUpload = new List<QRData>();


                                if (previousQRData == string.Empty)
                                {
                                    // this is probably the first ever qr the user is saving for this business profile
                                    listOfQRToUpload.Add(newQRData);
                                }
                                else
                                {
                                    var qrList = JsonHelper.ToJsonList<QRData>(previousQRData);
                                    listOfQRToUpload.AddRange(qrList);
                                    listOfQRToUpload.Add(newQRData);
                                }


                                // now save this list of QRs back to supabase
                                userBusinessModel.qrData = JsonHelper.FromJsonList<QRData>(listOfQRToUpload);

                                var isNewModelUpadted =
                                    await SocialLoginManager.Instance.UploadBusinessUserData(userBusinessModel, false);

                                if (isNewModelUpadted)
                                {
                                    loadingUI.SetUI_Loading("Your new QR has been saved to your list of QRs...", true);
                                    await UniTask.WaitForSeconds(1.5f);
                                    loadingUI.SetUI_Loading("", false);

                                    // now we can either use this already fetched list to display all the QRs to save api fetch cost
                                    // we can also make another function especially for fetching the QRs
                                    FetchQRData();
                                }
                                else
                                {
                                    loadingUI.SetUI_Loading("Couldn't save your QR data, try again in a few minutes...",
                                        true);
                                    await UniTask.WaitForSeconds(1.5f);
                                    loadingUI.SetUI_Loading("", false);
                                }
                            }
                            else
                            {
                                loadingUI.SetUI_Loading("Couldn't save your QR data, try again in a few minutes...",
                                    true);
                                await UniTask.WaitForSeconds(1.5f);
                                loadingUI.SetUI_Loading("", false);
                            }
                        }
                    }, "Set your QR name...", true, "", 2);
                }
            }, "Write the discount percentage you want for this QR code, e.g., 10%, 20%, etc...", true, "e.g: 10,20 etc", 1);
        }

        private async void OnClickBusinessIntroductionNext()
        {
            // fetch the data here
            Debug.Log($"Business introduction next button clicked...");
            await FetchAndUlockNavigation();
        }


        /// <summary>
        /// Main backened method
        /// </summary>
        /// <param name="businessNavigation"></param>
        private async void OnClickBusinessNavigationUI(UI_BusinessNavigationBtn businessNavigation)
        {
            var confirmUI = UserUIManager.Instance.ConfirmUI;
            var loadingUI = UserUIManager.Instance.LoadingUI;

            // if (businessNavigation.IsContentCleared == false && businessNavigation.CurrentNavigationType != UI.NavigationType.shop)
            // {
            //     confirmUI.SetUI_Confirm(isConfirmed =>
            //     {

            //     }, "Make sure the section content is cleared and filled before you move further...", true);

            //     return;
            // }
            // else if (businessNavigation.IsContentCleared == false && businessNavigation.CurrentNavigationType == UI.NavigationType.shop)
            // {
            //     // check if section 1 content is completed
            //     if (Section1.IsSectionCompleted() == false)
            //     {
            //         confirmUI.SetUI_Confirm(isConfirmed =>
            //     {

            //     }, $"Please fill all the required fields in {businessNavigation.CurrentNavigationType.ToString()} section...", true);

            //         return;
            //     }
            // }

            if (businessNavigation.RespectiveSection.IsSectionCompleted() == false)
            {
                confirmUI.SetUI_Confirm(isConfirmed => { }, "Make sure there's no field empty...", true);
                return;
            }


            if (businessNavigation.CurrentNavigationType == UI.NavigationType.profile)
            {
                Section1.EnableSection();
                Section2.DisableSection();
                Section3.DisableSection();
                Section4.DisableSection();

                // UserHelpUI.SetUI_UserHelp(
                //     "To go to next section, you can press the highlighted icon when you're done...",
                //     UI.NavigationType.profile);
            }

            // very IMPORTANT STEP for checking the navigation type and then deciding what to do
            else if (businessNavigation.CurrentNavigationType == UI.NavigationType.shop)
            {
                if (await SaveProfileData(businessNavigation, true) == false)
                    return;
            }
            else if (businessNavigation.CurrentNavigationType == UI.NavigationType.map)
            {
                if (businessNavigation.CanUploadData)
                {
                    Debug.Log($"Map navigation testing...1");
                    // UserHelpUI.SetUI_UserHelp(
                    //     "To go to next section, you can press the highlighted icon when you're done...",
                    //     UI.NavigationType.map);

                    // ok so when you click on shop, you need to make sure to contents of the section 1 are locked, so the user can't realistically keep on changing them
                    Section1.LockSection();

                    loadingUI.SetUI_Loading("Updating...", true);

                    // get the previous data first

                    var modelResponse =
                        await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient
                            .Auth.CurrentUser.Email);
                    modelResponse.businessName = Section2.BusinessNameIF.text;
                    modelResponse.isBusinessActivated = Section2.ActivateUI.GetActiveStatus();
                    Debug.Log($"In model response, the active status is {modelResponse.isBusinessActivated}");
                    modelResponse.businessInitializationStatus = BusinessInitializationStatus.section2.ToString();
                    modelResponse.shopCategory = Section2.GetCurrentSelectedShopCategory().ContentText.text;

                    // upload the data
                    var isUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(modelResponse, false);
                    Debug.Log($"shop uploading status: {isUploaded}");

                    if (isUploaded)
                    {
                        loadingUI.SetUI_Loading("", false);

                        // here the upload has been done, now move towards the next section
                        Section1.DisableSection();
                        Section1.LockSection();
                        Section2.DisableSection();
                        Section2.LockSection();
                        Section3.EnableSection();
                        Section3.FillData(modelResponse);

                        businessNavigation.CanUploadData = false;
                    }
                    else
                    {
                        loadingUI.SetUI_Loading("Couldn't update, try again in a few minutes...", true);
                        await UniTask.WaitForSeconds(1.5f);
                        loadingUI.SetUI_Loading("", false);
                        return;
                    }
                }
                else
                {
                    // open like normal
                    Debug.Log($"Map navigation testing...2");
                    Section1.DisableSection();
                    Section2.DisableSection();
                    Section3.EnableSection();
                    Section4.DisableSection();
                }
            }
            else if (businessNavigation.CurrentNavigationType == UI.NavigationType.graph)
            {
                // there is no need to upload data just open section 4 and load the graph data that's it
                Section1.DisableSection();
                Section2.DisableSection();
                Section3.DisableSection();
                Section4.EnableSection();
            }

            foreach (var navigationUI in BusinessNavigationUIs) navigationUI.DisableNavigation();

            businessNavigation.EnableNavigation();
        }

        /// <summary>
        /// Saves the profile (Section 1) data. Same save process that runs when moving from
        /// Profile to Shop. openShopSection = true also switches to the Shop section (navigation).
        /// Returns false when the save could not be done (invalid address / upload failed).
        /// </summary>
        private async UniTask<bool> SaveProfileData(UI_BusinessNavigationBtn shopNav, bool openShopSection)
        {
            var confirmUI = UserUIManager.Instance.ConfirmUI;
            var loadingUI = UserUIManager.Instance.LoadingUI;

            if (shopNav != null && shopNav.CanUploadData)
            {
                // UserHelpUI.SetUI_UserHelp(
                //     "To go to next section, you can press the highlighted icon when you're done...",
                //     UI.NavigationType.shop);

                // check if the address is valid
                if (Util.IsAddressValid(Section1.StreetIF.text, Section1.CityIF.text, Section1.StateIF.text) ==
                    false || Section1.StreetIF.text == string.Empty || Section1.CityIF.text == string.Empty ||
                    Section1.StateIF.text == string.Empty)
                {
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "Please fill with proper address parameters so we can update your location on the Global Map...",
                        true);
                    // can't proceed further

                    return false;
                }


                // ok so when you click on shop, you need to make sure to contents of the section 1 are locked, so the user can't realistically keep on changing them
                Section1.LockSection();

                loadingUI.SetUI_Loading("Updating...", true);
                Debug.Log(
                    $"Test null, SocialLogin {SocialLoginManager.Instance == null}, SupabaseManager {SupabaseManager.Instance == null}");

                Debug.Log(SupabaseManager.Instance.SupabaseClient == null
                    ? "❌ SupabaseClient NULL"
                    : "✅ SupabaseClient OK");
                Debug.Log(SupabaseManager.Instance.SupabaseClient.Auth == null ? "❌ Auth NULL" : "✅ Auth OK");
                Debug.Log(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser == null
                    ? "❌ CurrentUser NULL"
                    : "✅ CurrentUser OK");


                var userIfPrevious = await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

                var dataToUpload = new BusinessUserModel
                {
                    id = userIfPrevious != null ? userIfPrevious.id : UnityEngine.Random.Range(0, 1000),
                    uuid = Guid.NewGuid().ToString(),
                    username = SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance
                        .SupabaseClient.Auth.CurrentUser.Email),
                    email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email,
                    firstName = Section1.FirstNameIF.text,
                    middleName = Section1.MiddleNameIF.text,
                    lastName = Section1.LastNameIF.text,
                    //address = Section1.AddressIF.text,
                    street = Util.CleanInput(Section1.StreetNoIF.text) + " " + Util.CleanInput(Section1.StreetIF.text),
                    city = Section1.CityIF.text,
                    state = Section1.StateIF.text,
                    profileAvatarIndex = _currentSelectedMenuAvatar == null
                        ? "0"
                        : _currentSelectedMenuAvatar.GetAvatarID().ToString(),
                    businessInitializationStatus = BusinessInitializationStatus.section1.ToString(),
                    businessName = "",
                    isBusinessActivated = false,
                    shopCategory = "",
                    zipCode = Section1.ZipCodeIF.text,
                    subscriptionInfo = userIfPrevious?.subscriptionInfo
                };


                // upload the data
                var isUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(dataToUpload, false);
                Debug.Log($"Profile uploading status: {isUploaded}, firstName {dataToUpload.firstName}");

                if (isUploaded)
                {
                    Section2.FillData(dataToUpload);
                    loadingUI.SetUI_Loading("", false);

                    // here the upload has been done, now move towards the next section
                    if (openShopSection)
                    {
                        Section1.DisableSection();
                        Section1.LockSection();
                        Section2.EnableSection();
                    }

                    if (shopNav != null) shopNav.CanUploadData = false;
                }
                else
                {
                    loadingUI.SetUI_Loading("Couldn't update, try again in a few minutes...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                    return false;
                }
            }
            else
            {
                loadingUI.SetUI_Loading("Uploading profile data...", true);

                // fetch the data and updata the profile part only
                var businessUserModel = await SocialLoginManager.Instance.FetchBusinessUserData(
                      SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email
                  );

                // check if the data isn't null
                if (businessUserModel != null)
                {
                    // modify the business user data
                    businessUserModel.firstName = Section1.FirstNameIF.text;
                    businessUserModel.middleName = Section1.MiddleNameIF.text;
                    businessUserModel.lastName = Section1.LastNameIF.text;
                    businessUserModel.street = Util.CleanInput(Section1.StreetNoIF.text) + " " + Util.CleanInput(Section1.StreetIF.text);
                    businessUserModel.city = Section1.CityIF.text;
                    businessUserModel.state = Section1.StateIF.text;
                    businessUserModel.zipCode = Section1.ZipCodeIF.text;

                    Section1.FillData(businessUserModel);

                    // fill section 2 manually 
                    Section2.StreetText.text = Section1.StreetNoIF.text + " " + Section1.StreetIF.text;
                    Section2.ZipCodeText.text = Section1.ZipCodeIF.text;

                    // now upload the new data as well
                    var isUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(businessUserModel, false);

                    if (isUploaded)
                    {
                        Debug.Log($"Profile reuploaded");

                    }
                    loadingUI.SetUI_Loading("", false);

                }


                // open it like normal
                if (openShopSection)
                {
                    Section1.DisableSection();
                    Section2.EnableSection();
                    Section3.DisableSection();
                    Section4.DisableSection();
                }
            }

            return true;
        }

        /// <summary>
        /// Save button on the Profile section: runs the same profile save process (stays on Profile).
        /// </summary>
        public async void OnClickSaveProfileBtn()
        {
            UI_BusinessNavigationBtn shopNav = null;
            if (BusinessNavigationUIs != null)
            {
                foreach (var navigationUI in BusinessNavigationUIs)
                {
                    if (navigationUI != null && navigationUI.CurrentNavigationType == UI.NavigationType.shop)
                    {
                        shopNav = navigationUI;
                        break;
                    }
                }
            }

            // same check as when leaving the Profile section
            var sectionToCheck = shopNav != null && shopNav.RespectiveSection != null ? shopNav.RespectiveSection : Section1;
            if (sectionToCheck.IsSectionCompleted() == false)
            {
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(isConfirmed => { }, "Make sure there's no field empty...", true);
                return;
            }

            await SaveProfileData(shopNav, false);
        }

        public void OnInputFieldChange_StreetNo(string newStr)
        {
            _streetNo = newStr;
        }

        public void OnInputFieldChange_FirstName(string newStr)
        {
            _firstName = newStr;
        }

        public void OnInputFieldChange_MiddleName(string newStr)
        {
            _middleName = newStr;
        }

        public void OnInputFieldChange_LastName(string newStr)
        {
            _lastName = newStr;
        }

        public void OnInputFieldChange_Address(string newStr)
        {
            _address = newStr;
        }

        public void OnInputFieldChange_Street(string newStr)
        {
            _street = newStr;
        }

        public void OnInputFieldChange_City(string newStr)
        {
            _city = newStr;
        }

        public void OnInputFieldChange_State(string newStr)
        {
            _state = newStr;
        }

        public async void OnClickNextFromSection1()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            // we need to check if all the strings are valid
            if (
                IsEmpty(_firstName)
                || IsEmpty(_middleName)
                || IsEmpty(_lastName)
                || IsEmpty(_address)
                || IsEmpty(_street)
                || IsEmpty(_city)
                || IsEmpty(_state)
            )
            {
                // condition body
                loadingUI.SetUI_Loading("Some fields are still missing...", true);

                await UniTask.WaitForSeconds(1.5f);

                loadingUI.SetUI_Loading("", false);
            }

            else
            {
                if (_currentSelectedMenuAvatar == null)
                {
                    var confirmUI = UserUIManager.Instance.ConfirmUI;
                    confirmUI.SetUI_Confirm(isConfirmed => { },
                        "You need to select an avatar first, just tap on the profile image to see a list of avatars for your business profile...",
                        true);
                    return;
                }

                // every field is ok, we can move forward
                // upload the data
                loadingUI.SetUI_Loading("One sec...", true);
                var dataUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(new BusinessUserModel
                {
                    username = SocialLoginManager.Instance.GetUsernameFromEmail(SimpleSigninManager.Instance
                        .CurrentEmail),
                    email = SimpleSigninManager.Instance.CurrentEmail,
                    firstName = _firstName,
                    middleName = _middleName,
                    lastName = _lastName,
                    //address = _address,
                    street = _street,
                    city = _city,
                    state = _state,
                    profileAvatarIndex = _currentSelectedMenuAvatar == null
                        ? "0"
                        : _currentSelectedMenuAvatar.GetAvatarID().ToString(),
                    businessInitializationStatus = BusinessInitializationStatus.section1.ToString()
                });

                if (dataUploaded)
                {
                    await UniTask.WaitForSeconds(1.0f);
                    loadingUI.SetUI_Loading("Almost there...", true);
                    await UniTask.WaitForSeconds(1.0f);
                    loadingUI.SetUI_Loading("", false);

                    // fill the data/vars first
                    _section2Address.text = _address;
                    _section2City.text = _city;
                    _section2State.text = _state;
                    _section2Street.text = _street;

                    Section1.DisableSection();
                    Section2.EnableSection();
                    //Section2.GetComponent<Animator>().CrossFade("Display", .1f);

                    // now at this place we need to move to the next navigation section
                }
                else
                {
                    await UniTask.WaitForSeconds(1.0f);
                    loadingUI.SetUI_Loading("We couldn't save your data for some reason, try again in a few minutes...",
                        true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                }
            }
        }

        #endregion


        private bool IsEmpty(string str)
        {
            return str == string.Empty;
        }


        void OnDestroy()
        {
            foreach (var navigationUI in BusinessNavigationUIs) navigationUI.ClickEvent -= OnClickBusinessNavigationUI;
            BusinessIntroductionNextBtn.onClick.RemoveAllListeners();

            SwitchUserBtn.onClick.RemoveAllListeners();

            // if (IAPManager.Instance != null)
            // {
            //     IAPManager.Instance.OnPurchaseSuccessful -= OnSubscriptionSuccessful;
            //     IAPManager.Instance.OnPurchaseFailed -= OnSubscriptionFailed;
            // }
        }
    }
}