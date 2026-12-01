using Cysharp.Threading.Tasks;
using Mapbox.Utils;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using DashingDuck.Scriptables;
using Supabase.Gotrue;
using TMPro;

namespace DashingDuck.UI
{

    public class TreasureHuntManager : MonoBehaviour
    {
        public static TreasureHuntManager Instance;
        public UI_TreasureHuntMenu TreasureHuntMenuUI;
        public UI_TreasureHuntInfo TreasureHuntInfoUI;
        public UI_TreasureHuntSetup TreasureHuntSetupUI;

        public UI_TreasureHunt TreasureHuntUIPrefab;

        public TMP_Text AllTresureText;
        public TMP_Text ActiveTreasureText;
        public TMP_Text InactiveTreasureText;

        public Button AllTreasureBtn;
        public Button ActiveTreasureBtn;
        public Button InactiveTreasureBtn;

        public GameObject[] DisplayTreasureSelectedBar;

        public Transform TreasureHuntUIParent;

        public Button AddTreasureHuntBtn;

        [Tooltip("Opens the map with all of this business's treasures (tap a treasure to edit it)")]
        public Button GoToMapBtnNew;

        [Header("Search Setup")]
        public TMP_InputField SearchInputField;
        private enum TreasureFilter
        {
            All,
            Active,
            Inactive
        }
        private TreasureFilter _currentFilter = TreasureFilter.All;

        [Tooltip(
            "This boolean is useful when we dont't want to pin the map location when not doing the treasure hunt related stuff, so we can avoid any accidental pinning of location when the user is just exploring the map for example")]
        public bool IsMapPinningAllowed = false;


        List<UI_TreasureHunt> _spawnedTreasureHuntsList = new List<UI_TreasureHunt>();
        List<CustomTreasureIcon> _spawnedCustomTreasuresList = new List<CustomTreasureIcon>();

        [SerializeField] CustomTreasureIcon _customTreasureIconPrefab;

        [SerializeField] BusinessIconsSO _businessIconsSO;
        public BusinessIconsSO GetBusinessIconsSO() => _businessIconsSO;
        [SerializeField] private float _mapDistanceThreshold = 20.0f;

        [Tooltip("How many treasures a business can add for free. After this, adding a treasure needs a purchase (coming later).")]
        public int FreeTreasureLimit = 2;

        [Header("Testing")]
        [Tooltip("TESTING ONLY: when ON, the free treasure limit is ignored and any number of treasures can be added. Turn OFF before release.")]
        public bool IgnoreFreeTreasureLimit = false;

        [Header("Treasure location")]
        [Tooltip("ON: a new treasure is placed at the business's registered address (no map tapping). OFF: old flow, pick a spot on the map.")]
        public bool UseBusinessAddressForTreasure = true;

        [Header("Coin limit / purchase")]
        [Tooltip("Popup shown when the business has used its free coins")]
        public UI_Confirm CoinLimitConfirmUI;
        [Tooltip("Get More Coins panel, opened from the coin limit popup")]
        public UI_PurchaseCoins PurchaseCoinsUI;


        private void Awake()
        {
            Instance = this;
        }


        async void Start()
        {
            AddTreasureHuntBtn.onClick.AddListener(OnClick_AddTreasure);
            // Treasure Setup X (CancelBtn): after closing the setup, open the Treasure Hunt Menu with the list loaded
            var setupCancelBtn = TreasureHuntSetupUI != null
                ? TreasureHuntSetupUI.transform.Find("Content/CancelBtn")?.GetComponent<Button>()
                : null;
            if (setupCancelBtn != null)
                setupCancelBtn.onClick.AddListener(OnClick_AddTreasure);
            else
                Debug.LogWarning("[TreasureSetup] CancelBtn not found, X will not reopen the Treasure Hunt Menu.");
            TreasureHuntMenuUI.OnClickAddTreasureHuntEvent.AddListener(OnClick_AddTreasureFinal);

            AllTreasureBtn.onClick.AddListener(ShowAllTreasures);
            ActiveTreasureBtn.onClick.AddListener(ShowActiveTreasures);
            InactiveTreasureBtn.onClick.AddListener(ShowInactiveTreasures);

            SearchInputField.onValueChanged.AddListener(OnSearchChanged);

            TreasureHuntSetupUI.OnUpdateEvent.RemoveAllListeners();
            TreasureHuntSetupUI.OnUpdateEvent.AddListener(UpdateTreasure);

            if (GoToMapBtnNew != null)
            {
                GoToMapBtnNew.onClick.RemoveAllListeners();
                GoToMapBtnNew.onClick.AddListener(OnClick_OpenBusinessTreasureMap);
            }
            else
                Debug.LogWarning("[BusinessMap] GoToMapBtnNew is not assigned on TreasureHuntManager.");

            await UniTask.WaitUntil(() => MapTapToPin.Instance != null);
            Debug.Log($"Maptap is pinned...");
            MapTapToPin.Instance.OnLocationPinned += HandleLocationPinned;
        }

        private void SetMainCanvasStatus(bool display)
        {
            var mainCanvas = UserUIManager.Instance.gameObject.GetComponent<Canvas>();
            var canvasGroup = mainCanvas.GetComponent<CanvasGroup>();
            canvasGroup.alpha = display ? 1.0f : 0.0f;
            // Alpha 0 alone still receives clicks — block UI while map pinning
            canvasGroup.interactable = display;
            canvasGroup.blocksRaycasts = display;
        }


        private bool IsLocationTooClose(
            Vector3 targetPosition,
            float threshold,
            out CustomTreasureIcon closestTreasure,
            out float closestDistance)
        {
            closestTreasure = null;

            closestDistance = Mathf.Infinity;

            foreach (var treasure in _spawnedCustomTreasuresList)
            {
                if (treasure == null)
                    continue;

                float distance =
                    Vector3.Distance(
                        targetPosition,
                        treasure.transform.position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;

                    closestTreasure = treasure;
                }
            }

            return closestTreasure != null &&
                   closestDistance < threshold;
        }

        #region Business street validation

        /// <summary>
        /// True if the pinned address is on the same street as the logged-in business's registered street.
        /// If the business has no registered street, validation is skipped.
        /// </summary>
        private async UniTask<bool> IsOnBusinessStreet(string pinnedAddress)
        {
            string businessStreet = null;
            try
            {
                var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser?.Email;
                if (!string.IsNullOrEmpty(email))
                {
                    var businessModel = await SocialLoginManager.Instance.FetchBusinessUserData(email);
                    businessStreet = businessModel?.street;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[StreetCheck] Could not load business street: {e.Message}");
            }

            string businessKey = NormalizeStreet(businessStreet);
            if (string.IsNullOrEmpty(businessKey))
            {
                Debug.LogWarning("[StreetCheck] No registered business street found, skipping street validation.");
                return true;
            }

            if (string.IsNullOrWhiteSpace(pinnedAddress))
            {
                Debug.LogWarning("[StreetCheck] Pinned location has no address, cannot confirm the street.");
                return false;
            }

            // Reverse geocoding gives "24 Bridge Street, St. Augustine, Florida 32084, United States"
            // (or a place name first), so check every comma part for the street.
            foreach (var part in pinnedAddress.Split(','))
            {
                if (NormalizeStreet(part) == businessKey)
                {
                    Debug.Log($"[StreetCheck] OK: '{pinnedAddress}' is on business street '{businessStreet}'");
                    return true;
                }
            }

            Debug.Log($"[StreetCheck] FAIL: '{pinnedAddress}' is not on business street '{businessStreet}'");
            return false;
        }

        static readonly Dictionary<string, string> StreetSuffixes = new Dictionary<string, string>
        {
            { "st", "street" }, { "str", "street" }, { "ave", "avenue" }, { "av", "avenue" },
            { "rd", "road" }, { "blvd", "boulevard" }, { "dr", "drive" }, { "ln", "lane" },
            { "ct", "court" }, { "pl", "place" }, { "pkwy", "parkway" }, { "hwy", "highway" },
            { "cir", "circle" }, { "ter", "terrace" }, { "sq", "square" }, { "trl", "trail" }
        };

        static readonly Dictionary<string, string> StreetDirections = new Dictionary<string, string>
        {
            { "n", "north" }, { "s", "south" }, { "e", "east" }, { "w", "west" },
            { "ne", "northeast" }, { "nw", "northwest" }, { "se", "southeast" }, { "sw", "southwest" }
        };

        /// "221 Bridge St." -> "bridge street", "St George Street" -> "saint george street"
        private static string NormalizeStreet(string street)
        {
            if (string.IsNullOrWhiteSpace(street)) return "";

            var cleaned = new System.Text.StringBuilder();
            foreach (char c in street.ToLowerInvariant())
                cleaned.Append(char.IsLetterOrDigit(c) ? c : ' ');

            var words = new List<string>(cleaned.ToString()
                .Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries));

            // remove the house number at the start: "221", "55a"
            while (words.Count > 0 && char.IsDigit(words[0][0]))
                words.RemoveAt(0);

            if (words.Count == 0) return "";

            for (int i = 0; i < words.Count; i++)
            {
                bool isLast = i == words.Count - 1;
                if (isLast && StreetSuffixes.TryGetValue(words[i], out var full))
                    words[i] = full;
                else if (!isLast && words[i] == "st")
                    words[i] = "saint";
                else if (StreetDirections.TryGetValue(words[i], out var dir))
                    words[i] = dir;
            }

            return string.Join(" ", words);
        }

        #endregion

        /// <summary>
        /// Opens Treasure Setup for the given location. When the owner taps Set, the treasure is saved at this location.
        /// (moved out of HandleLocationPinned so the business-address flow can use it too)
        /// </summary>
        private void OpenTreasureSetupFor(Vector2d d, string locationAddress)
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;

            // the user wants to proceed with this location/address 
            // at this place we need to add the treasure information into the business owner backend and give him a QR code as well
            // so he can download the QR and attach the QR at the exact location as well 

            // turn off the menu
            TreasureHuntMenuUI.SetUI_TreasureHuntMenu("", false);

            // open the Treasure hunt setup (empty, not the last treasure's data)
            TreasureHuntSetupUI.OpenForNewTreasure();
            TreasureHuntSetupUI.OnSetEvent.RemoveAllListeners();
            TreasureHuntSetupUI.OnSetEvent.AddListener(async (treasureInfo, texture2D) =>
            {
                // now make sure if there is anything missing, we don't proceed and show a message

                Debug.Log($"Treasure addition test, 1");
                if (treasureInfo.TreasureImageIndex == "-1" ||
                    string.IsNullOrEmpty(treasureInfo.TreasureName) ||
                    string.IsNullOrEmpty(treasureInfo.TreasureDescription) ||
                    treasureInfo.TreasureFrequency <= 0.0f)
                {
                    Debug.Log($"Treasure addition test, 2");
                    var loadingUI = UserUIManager.Instance.LoadingUI;
                    loadingUI.SetUI_Loading(
                        "Please make sure to fill in all the information and select an image for the treasure!",
                        true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                Debug.Log($"Treasure addition test, 3");
                // now since everything is ready and on point, let's save the information in the backend and give a final QR to the business owner
                // fetch the business model of the current user
                var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email;

                loadingUI.SetUI_Loading("Fetching information, please wait a few seconds...", true);
                var businessModel = await SocialLoginManager.Instance.FetchBusinessUserData(email);

                if (businessModel == null)
                {
                    loadingUI.SetUI_Loading(
                        "Something went wrong loading the business information, try again in a few minutes",
                        true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                // now since we got the business model, fetch the treasure info column
                var treasureInfoList = JsonHelper.ToJsonList<TreasureInfo>(businessModel.treasureInfo);

                if (treasureInfoList == null) treasureInfoList = new List<TreasureInfo>();

                // make sure to add the business UUID in this treasure info as well, so when a user scans it we can save information knowing whose busines is this
                treasureInfo.BusinessUUID = businessModel.uuid;

                treasureInfo.IsLocked = false;
                treasureInfo.LockedDateAndTime = DateTime.UtcNow.ToString("o"); // ISO 8601

                // Address, longitude, latitude
                treasureInfo.Address = locationAddress;
                // d is (lat, lon) -> x = latitude, y = longitude
                treasureInfo.Latitude = d.x;
                treasureInfo.Longitude = d.y;

                // now we need a new entry to add to this list and then save it back tot the list and the following the backend as well
                treasureInfoList.Add(treasureInfo);


                // save it to backened
                var treasureInfoJson = JsonHelper.FromJsonList(treasureInfoList);
                businessModel.treasureInfo = treasureInfoJson;

                loadingUI.SetUI_Loading("Saving information, please wait a few seconds...", true);
                //var isSuccess = await SocialLoginManager.Instance.UploadBusinessUserData(businessModel, false);


                // changing the treasure business address before inserting...
                string businessAddress =
                    $"{businessModel.street}, {businessModel.city}, {businessModel.state} {businessModel.zipCode}, United States";
                treasureInfo.BusinessAddress = businessAddress;


                var isSuccess = await SocialLoginManager.Instance.InsertTreasureIntoDB(treasureInfo);

                if (isSuccess)
                {
                    loadingUI.SetUI_Loading("Treasure uploaded...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);

                    if (Gameplay.TreasureInfoList.Contains(treasureInfo) == false)
                        Gameplay.TreasureInfoList.Add(treasureInfo);

                    // we basically need to disable the treasure UI here as well
                    TreasureHuntSetupUI.DisableScreen();

                    // disable the info as well
                    TreasureHuntInfoUI.DisableScreen();

                    // restore treasure hunt menu with updated list
                    OnClick_AddTreasure();
                }

                // if (isSuccess)
                // {
                //     // now save the image in the bucket as well
                //     var bucketName = SocialLoginManager.TREASURE_HUNT_BUCKET;

                //     loadingUI.SetUI_Loading("Uploading treasure icon, please wait a few seconds...", true);
                //     var isUploadedToBucket = await SocialLoginManager.Instance.UploadTexture(texture2D, treasureInfo.TreasureImageIndex, bucketName);

                //     if (isUploadedToBucket)
                //     {
                //         // finally, both the data in the business owner backend and the bucket image is uploaded as well...  
                //         loadingUI.SetUI_Loading("", false);

                //         // turn off the SetupUI
                //         TreasureHuntSetupUI.SetUI_TreasureHuntSetup(false);

                //         confirmUI.SetUI_Confirm(isCofirmed =>
                //         {
                //             if (isConfirmed)
                //             {
                //                 EmailSender.ShareQRPngViaEmail(treasureInfoJson, treasureInfo.TreasureName);
                //             }
                //         }, "Your treasure has been added successfully...\n\nHit confirm to share the QR", true);
                //     }
                //     else
                //     {
                //         // couldn't upload the treasure info to the backend, show an error message
                //         var loadingUI = UserUIManager.Instance.LoadingUI;
                //         loadingUI.SetUI_Loading("Something went wrong uploading the business information, try again in a few minutes", true);
                //         await UniTask.WaitForSeconds(2.0f);
                //         loadingUI.SetUI_Loading("", false);
                //         return;
                //     }
                // }

                else
                {
                    // couldn't upload the treasure info to the backend, show an error message
                    var loadingUI = UserUIManager.Instance.LoadingUI;
                    loadingUI.SetUI_Loading(
                        "Something went wrong uploading the business information, try again in a few minutes",
                        true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                    TreasureHuntSetupUI.DisableScreen();
                    OnClick_AddTreasure(); // open the menu WITH the treasure list loaded
                    return;
                }
            });

            loadingUI.SetUI_Loading("", false);
        }

        private async void HandleLocationPinned(Vector2d d, string locationAddress, Vector3 worldPoint)
        {
            if (IsMapPinningAllowed == false) return;

            var yesNoOptionUI = UserUIManager.Instance.YesNoOptionUI;
            var loadingUI = UserUIManager.Instance.LoadingUI;
            var confirmUI = UserUIManager.Instance.ConfirmUI;

            if (IsLocationTooClose(worldPoint, _mapDistanceThreshold, out var closestTreasure, out var closestDistance))
            {
                confirmUI.SetUI_Confirm(null, "Location is too close, try a different one...", true);
                SetMainCanvasStatus(true);
                IsMapPinningAllowed = false;
                _allTreasuresLoadedOnMap = false;
                return;
            }


            // The treasure must be on the same street as the registered business
            IsMapPinningAllowed = false;
            if (!await IsOnBusinessStreet(locationAddress))
            {
                confirmUI.SetUI_Confirm(null,
                    "You are not at your business location. Please select a location within your business street.",
                    true);
                SetMainCanvasStatus(true);
                IsMapPinningAllowed = false;
                _allTreasuresLoadedOnMap = false;
                return;
            }

            IsMapPinningAllowed = false; // turn it off immeidiately so that we don't have multiple pinning happening
            Debug.Log($"Location pinned is {d} with address {locationAddress}");

            // now since we got some location, display the UI (Canvas) again
            SetMainCanvasStatus(true);


            // here we need to check if this location is already being used...

            yesNoOptionUI.SetUI_Confirm(isConfirmed =>
                {
                    if (isConfirmed)
                    {
                        OpenTreasureSetupFor(d, locationAddress);
                    }
                    else
                    {
                        // User cancelled location — keep treasure hunt menu visible
                        SetMainCanvasStatus(true);
                        OnClick_AddTreasure(); // open the menu WITH the treasure list loaded
                    }
                }, $"Your selected location is {locationAddress}, you sure about this?", true);
        }


        private bool _allTreasuresLoadedOnMap = false;
        private int _addTreasureFinalRunId = 0;


        #region Treasure at business address

        /// <summary>
        /// Places the new treasure at the business's registered address and opens Treasure Setup directly.
        /// </summary>
        private async UniTask AddTreasureAtBusinessLocation()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            var confirmUI = UserUIManager.Instance.ConfirmUI;

            loadingUI.SetUI_Loading("Getting your business location...", true);

            BusinessUserModel businessModel = null;
            try
            {
                var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser?.Email;
                if (!string.IsNullOrEmpty(email))
                    businessModel = await SocialLoginManager.Instance.FetchBusinessUserData(email);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[BusinessLocation] Could not load business: {e.Message}");
            }

            if (businessModel == null || string.IsNullOrWhiteSpace(businessModel.street))
            {
                loadingUI.SetUI_Loading("", false);
                confirmUI.SetUI_Confirm(null,
                    "Couldn't find your business address. Please complete your business address in your profile first.",
                    true);
                return;
            }

            string businessAddress =
                $"{businessModel.street}, {businessModel.city}, {businessModel.state} {businessModel.zipCode}, United States";

            var latLon = await GeocodeLatLon(businessAddress);
            loadingUI.SetUI_Loading("", false);

            if (!latLon.HasValue)
            {
                confirmUI.SetUI_Confirm(null,
                    "Couldn't find your business address on the map. Please check your business address in your profile.",
                    true);
                return;
            }

            Debug.Log($"[BusinessLocation] Treasure will be placed at {businessAddress} ({latLon.Value})");
            OpenTreasureSetupFor(latLon.Value, businessAddress);
        }

        /// <summary>
        /// Address -> (lat, lon), same format MapTapToPin sends to HandleLocationPinned.
        /// </summary>
        private async UniTask<Vector2d?> GeocodeLatLon(string address)
        {
            // same lookup as the map (remembers found addresses, never waits forever)
            if (AddressToMapManager.Instance != null)
                return await AddressToMapManager.Instance.GeocodeLatLonAsync(address);

            var tcs = new UniTaskCompletionSource<Vector2d?>();
            try
            {
                var geocoder = global::Mapbox.Unity.MapboxAccess.Instance.Geocoder;
                var resource = new global::Mapbox.Geocoding.ForwardGeocodeResource(address);

                var map = AddressToMapManager.Instance != null ? AddressToMapManager.Instance.GetMap() : null;
                if (map != null)
                    resource.Proximity = map.CenterLatitudeLongitude;

                geocoder.Geocode(resource, (global::Mapbox.Geocoding.ForwardGeocodeResponse res) =>
                {
                    if (res?.Features != null && res.Features.Count > 0)
                    {
                        var center = res.Features[0].Center; // this SDK returns (lat, lon)
                        tcs.TrySetResult(new Vector2d(center.x, center.y));
                    }
                    else
                    {
                        Debug.LogWarning($"[BusinessLocation] No geocoding result for: {address}");
                        tcs.TrySetResult(null);
                    }
                });
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[BusinessLocation] Geocoding failed: {e.Message}");
                tcs.TrySetResult(null);
            }

            return await tcs.Task;
        }

        #endregion

        #region Free treasure limit

        /// <summary>
        /// True when this business already has FreeTreasureLimit (2) or more treasures.
        /// </summary>
        private async UniTask<bool> IsFreeTreasureLimitReached()
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;
            try
            {
                loadingUI.SetUI_Loading("Checking your treasures...", true);

                var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser?.Email;
                if (string.IsNullOrEmpty(email)) return false;

                var businessModel = await SocialLoginManager.Instance.FetchBusinessUserData(email);
                if (businessModel == null || string.IsNullOrEmpty(businessModel.uuid)) return false;

                var treasures = await SocialLoginManager.Instance.GetTreasuresByBusiness(businessModel.uuid);
                int count = treasures != null ? treasures.Count : 0;

                // each purchased coin allows one more treasure, on top of the free limit
                int purchasedCoins = await SocialLoginManager.Instance.GetPurchasedTreasureCoins(businessModel.id);
                int totalLimit = FreeTreasureLimit + purchasedCoins;

                Debug.Log($"[TreasureLimit] Business has {count} treasure(s), limit is {totalLimit} ({FreeTreasureLimit} free + {purchasedCoins} purchased)");
                return count >= totalLimit;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[TreasureLimit] Could not check treasure count: {e.Message}");
                return false;
            }
            finally
            {
                loadingUI.SetUI_Loading("", false);
            }
        }

        /// <summary>
        /// Called when the free limit is reached. The purchase flow will be added here later.
        /// </summary>
        private void OnFreeTreasureLimitReached()
        {
            string msg = $"You have used your {FreeTreasureLimit} free coins. Please purchase more coins to create additional treasures.";
            var popup = CoinLimitConfirmUI != null ? CoinLimitConfirmUI : UserUIManager.Instance.ConfirmUI;
            popup.SetUI_Confirm(isConfirmed =>
            {
                if (isConfirmed && PurchaseCoinsUI != null)
                    PurchaseCoinsUI.Open();
            }, msg, true);
        }

        #endregion

        /// <summary>
        /// Called when the business owner finally wants to add a treasure a+8rt from the list of the already shown treasures.
        /// </summary>
        public async void OnClick_AddTreasureFinal()
        {
            // Free limit: a business can add only FreeTreasureLimit treasures for free
            if (!IgnoreFreeTreasureLimit && await IsFreeTreasureLimitReached())
            {
                OnFreeTreasureLimitReached();
                return;
            }

            // Coins go where the business is: use the registered business address, no map tapping
            if (UseBusinessAddressForTreasure)
            {
                await AddTreasureAtBusinessLocation();
                return;
            }

            // make sure to hide the canvas and show the map
            SetMainCanvasStatus(false);

            _allTreasuresLoadedOnMap = true;

            int runId = ++_addTreasureFinalRunId;

            await UniTask.WaitForSeconds(1.0f);
            if (runId != _addTreasureFinalRunId) return;

            IsMapPinningAllowed = true;

            //MapTapToPin

            // since this is the place where the business owner wants to add treasures, we can show him previous treasures as well...
            // this will help him make new treasures without need to worry for overlapping on previous treasures

            foreach (var treasure in _spawnedCustomTreasuresList)
            {
                if (treasure != null)
                    Destroy(treasure.gameObject);
            }
            _spawnedCustomTreasuresList.Clear();

            var coinSpreader = new CoinSpreader(); // coins at the same place are drawn a little apart
            foreach (var info in Gameplay.TreasureInfoList)
            {
                if (runId != _addTreasureFinalRunId) return;

                if (_businessIconsSO == null || !_businessIconsSO.TryGetIcon(info.TreasureImageIndex, out var sprite))
                    continue;

                var newCustomTreasureIcon = Instantiate(_customTreasureIconPrefab);

                _spawnedCustomTreasuresList.Add(newCustomTreasureIcon);

                // AddressToMapManager
                var addressLocation = await AddressToMapManager.Instance.FindAddressOnMapAsync(info.Address, info.Latitude, info.Longitude);

                // Icon may have been destroyed if Add Treasure was pressed again during await
                if (newCustomTreasureIcon == null || runId != _addTreasureFinalRunId)
                    continue;

                if (addressLocation.HasValue)
                    newCustomTreasureIcon.transform.position = coinSpreader.Next(addressLocation.Value, newCustomTreasureIcon.transform);

                newCustomTreasureIcon.SetCustomTreasureIcon(info, sprite);
            }

            if (runId == _addTreasureFinalRunId)
                _allTreasuresLoadedOnMap = true;
        }

        public async void OnClick_AddTreasure()
        {
            Debug.Log($"Treaure Hunt Test, 1");
            var loadingUI = UserUIManager.Instance.LoadingUI;
            var confirmUI = UserUIManager.Instance.ConfirmUI;

            loadingUI.SetUI_Loading("Loading your treasures...", true);

            // opening the treasure menu panel and displaying the treasures first
            // get the business model
            var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email;
            var businessModel = await SocialLoginManager.Instance.FetchBusinessUserData(email);

            // if (businessModel == null)
            // {
            //     Debug.Log($"Treaure Hunt Test, 2");

            //     loadingUI.SetUI_Loading("We couldn't find any treasures...", true);
            //     await UniTask.WaitForSeconds(1.5f);
            //     loadingUI.SetUI_Loading("", false);
            //     return;
            // }

            // // now check for the column "treasureInfo"
            // // check if the string is empty
            // if (!string.IsNullOrEmpty(businessModel.treasureInfo))
            // {
            //     Debug.Log($"Treaure Hunt Test, 3");

            //     // destroy previous treasure hunts
            //     foreach (var treasureHuntUI in _spawnedTreasureHuntsList) Destroy(treasureHuntUI.gameObject);
            //     _spawnedTreasureHuntsList.Clear();

            //     var treasureInfoList = JsonHelper.ToJsonList<TreasureInfo>(businessModel.treasureInfo);

            //     // now we got a list of treasure info, we need to populate them in vertical order so the busniess owner can interact with them
            //     foreach (var info in treasureInfoList)
            //     {
            //         var newTreasureInfoUI = Instantiate(TreasureHuntUIPrefab, TreasureHuntUIParent);
            //         newTreasureInfoUI.SetUI_TreasureHunt(info);
            //         newTreasureInfoUI.OnClickEvent.AddListener(OnClick_TreasureInfo);

            //         _spawnedTreasureHuntsList.Add(newTreasureInfoUI);
            //     }
            // }

            // loadingUI.SetUI_Loading("", false);

            // // open the treasure hunt menu as well
            // TreasureHuntMenuUI.SetUI_TreasureHuntMenu("Treasure Hunt Menu", true);

            // //SetMainCanvasStatus(false);

            // await UniTask.WaitForSeconds(1.0f);


            // New logic

            foreach (var treasureHuntUI in _spawnedTreasureHuntsList) Destroy(treasureHuntUI.gameObject);
            _spawnedTreasureHuntsList.Clear();

            var dbList = await SocialLoginManager.Instance.GetTreasuresByBusiness(businessModel.uuid);

            if (dbList == null || dbList.Count < 1)
            {
                // no treasures data found for this business man
            }

            List<TreasureInfo> loadedTreasures = new List<TreasureInfo>();

            foreach (var dbEntry in dbList)
            {
                var newTreasureInfoUI = Instantiate(TreasureHuntUIPrefab, TreasureHuntUIParent);

                TreasureInfo info = new TreasureInfo
                {
                    TreasureID = dbEntry.uuid, // 🔥 IMPORTANT (use DB id now)
                    BusinessUUID = dbEntry.business_id,

                    TreasureName = dbEntry.treasure_name,
                    TreasureDescription = dbEntry.treasure_description,
                    TreasureImageIndex = dbEntry.image_index,

                    ImageUrl = dbEntry.image_url,

                    FreePrizeName = dbEntry.free_prize_name,

                    RewardType = dbEntry.reward_type,

                    TreasureFrequency = dbEntry.treasure_frequency,
                    TreasureDiscount = dbEntry.treasure_discount,

                    Address = dbEntry.address,
                    Longitude = dbEntry.longitude,
                    Latitude = dbEntry.latitude,

                    TreasureStatus = dbEntry.treasure_status,
                    BusinessAddress = dbEntry.business_address,

                    // not needed anymore but keep safe defaults
                    // IsLocked = false,
                    /*LockedDateAndTime = ""*/
                    LockedDateAndTime = dbEntry.created_at?.UtcDateTime.ToString("o") ?? "",
                    CreatedDateTime = dbEntry.created_date_time ?? DateTimeOffset.MinValue
                };

                loadedTreasures.Add(info);

                _spawnedTreasureHuntsList.Add(newTreasureInfoUI);

                // 👉 now pass to UI
                newTreasureInfoUI.SetUI_TreasureHunt(info, _businessIconsSO);

                newTreasureInfoUI.OnClickEvent.RemoveAllListeners();
                newTreasureInfoUI.OnClickEvent.AddListener(OnClick_TreasureInfo);

                //_spawnedTreasureHuntsList.Add(newTreasureInfoUI)
            }

            UpdateTreasureCounts(loadedTreasures);

            loadingUI.SetUI_Loading("", false);

            TreasureHuntMenuUI.SetUI_TreasureHuntMenu("Treasure Hunt Menu", true);

            switch (_currentFilter)
            {
                case TreasureFilter.All:
                    ShowAllTreasures();
                    break;

                case TreasureFilter.Active:
                    ShowActiveTreasures();
                    break;

                case TreasureFilter.Inactive:
                    ShowInactiveTreasures();
                    break;
            }

            // Keep few items pinned to the top of the scroller
            var scroll = TreasureHuntUIParent != null
                ? TreasureHuntUIParent.GetComponentInParent<ScrollRect>()
                : null;
            if (scroll != null)
            {
                // Content's saved position in the scene is far off-screen (y = 69,161,496) — reset it
                scroll.StopMovement();
                if (scroll.content != null)
                    scroll.content.anchoredPosition = new Vector2(scroll.content.anchoredPosition.x, 0f);
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1f;
            }

            await UniTask.WaitForSeconds(1.0f);


            //IsMapPinningAllowed = true;
        }
        private async void UpdateTreasure(TreasureInfo treasureInfo, Texture2D texture2D)
        {
            var loadingUI = UserUIManager.Instance.LoadingUI;

            loadingUI.SetUI_Loading("Updating treasure...", true);

            bool success = await SocialLoginManager.Instance.UpdateTreasure(treasureInfo);

            loadingUI.SetUI_Loading("", false);

            if (!success)
            {
                loadingUI.SetUI_Loading("Failed to update treasure.", true);
                await UniTask.WaitForSeconds(2);
                loadingUI.SetUI_Loading("", false);
                return;
            }

            TreasureHuntSetupUI.DisableScreen();
            TreasureHuntInfoUI.DisableScreen();

            OnClick_AddTreasure();
        }
        private void UpdateTreasureCounts(List<TreasureInfo> treasures)
        {
            int total = treasures.Count;
            int active = 0;
            int inactive = 0;

            foreach (var treasure in treasures)
            {
                if (treasure.TreasureStatus)
                    active++;
                else
                    inactive++;
            }

            AllTresureText.text = $"All({total})";
            ActiveTreasureText.text = $"Active({active})";
            InactiveTreasureText.text = $"Inactive({inactive})";
        }
        public void RefreshTreasureCountsFromUI()
        {
            List<TreasureInfo> treasures = new List<TreasureInfo>();

            foreach (var item in _spawnedTreasureHuntsList)
            {
                if (item != null)
                    treasures.Add(item.GetTreasureInfo());
            }

            UpdateTreasureCounts(treasures);
        }
        private void ShowAllTreasures()
        {
            UpdateSelectedBar(0);

            _currentFilter = TreasureFilter.All;



           /* foreach (var item in _spawnedTreasureHuntsList)
            {
                item.gameObject.SetActive(true);
            }*/

            RefreshTreasureList();
        }
        private void ShowActiveTreasures()
        {
            UpdateSelectedBar(1);

            _currentFilter = TreasureFilter.Active;


          /*  foreach (var item in _spawnedTreasureHuntsList)
            {
                TreasureInfo info = item.GetTreasureInfo();

                bool isActive = !info.IsLocked;

                item.gameObject.SetActive(isActive);
            }*/
            RefreshTreasureList();
        }
        private void ShowInactiveTreasures()
        {
            UpdateSelectedBar(2);

            _currentFilter = TreasureFilter.Inactive;


           /* foreach (var item in _spawnedTreasureHuntsList)
            {
                TreasureInfo info = item.GetTreasureInfo();

                bool isInactive = info.IsLocked;

                item.gameObject.SetActive(isInactive);
            }*/
            RefreshTreasureList();
        }
        private void UpdateSelectedBar(int selectedIndex)
        {
            for (int i = 0; i < DisplayTreasureSelectedBar.Length; i++)
            {
                DisplayTreasureSelectedBar[i].SetActive(i == selectedIndex);
            }
        }
        private void OnSearchChanged(string value)
        {
            RefreshTreasureList();
        }
        private void RefreshTreasureList()
        {
            string search = SearchInputField.text.Trim().ToLower();

            foreach (var item in _spawnedTreasureHuntsList)
            {
                TreasureInfo info = item.GetTreasureInfo();

                bool statusMatch = true;

                switch (_currentFilter)
                {
                    case TreasureFilter.All:
                        statusMatch = true;
                        break;

                    case TreasureFilter.Active:
                        statusMatch = info.TreasureStatus;
                        break;

                    case TreasureFilter.Inactive:
                        statusMatch = !info.TreasureStatus;
                        break;
                }

                bool searchMatch =
                    string.IsNullOrEmpty(search) ||
                    info.TreasureName.ToLower().Contains(search);

                item.gameObject.SetActive(statusMatch && searchMatch);
            }
        }
        private void OnClick_TreasureInfo(UI_TreasureHunt treasureHuntUI)
        {
            // setting the deletion callback
            TreasureHuntInfoUI.OnClick_DeleteTreasure.RemoveAllListeners();
            TreasureHuntInfoUI.OnClick_DeleteTreasure.AddListener(async (info) =>
            {
                bool isSuccess = await SocialLoginManager.Instance.DeleteTreasure(info.TreasureID);
                var loading = UserUIManager.Instance.LoadingUI;

                loading.SetUI_Loading($"Deleting treasure {info.TreasureName}");
                if (isSuccess)
                {
                    loading.SetUI_Loading("Deleted...", true);
                    await UniTask.WaitForSeconds(1.0f);
                    loading.SetUI_Loading("", false);

                    var treasureUI = _spawnedTreasureHuntsList
                        .FirstOrDefault(tr => tr.GetTreasureInfo().TreasureID == info.TreasureID);

                    var treasureMap = _spawnedCustomTreasuresList
                        .FirstOrDefault(tr => tr.GetTreasureInfo().TreasureID == info.TreasureID);

                    // UI
                    if (treasureUI != null)
                    {
                        _spawnedTreasureHuntsList.Remove(treasureUI);
                        treasureUI.gameObject.SetActive(false); // or your cleanup logic

                        Debug.Log($"[UI] Removed treasure UI for ID: {info.TreasureID}");
                    }
                    else
                    {
                        Debug.LogWarning($"[UI] Treasure UI NOT FOUND for ID: {info.TreasureID}");
                    }

                    // Map
                    if (treasureMap != null)
                    {
                        _spawnedCustomTreasuresList.Remove(treasureMap);
                        Destroy(treasureMap.gameObject);

                        Debug.Log($"[Map] Removed treasure map for ID: {info.TreasureID}");
                    }
                    else
                    {
                        Debug.LogWarning($"[Map] Treasure map NOT FOUND for ID: {info.TreasureID}");
                    }

                    if (treasureUI != null)
                    {
                        Destroy(treasureUI.gameObject);
                    }
                    else
                    {
                        Debug.LogWarning($"[UI] Tried to destroy but was NULL for ID: {info.TreasureID}");
                    }

                    if (treasureMap != null)
                    {
                        Destroy(treasureMap.gameObject);
                    }
                    else
                    {
                        Debug.LogWarning($"[Map] Tried to destroy but was NULL for ID: {info.TreasureID}");
                    }

                    // DOWN

                    int removedCount = Gameplay.TreasureInfoList
                        .RemoveAll(c => c.TreasureID == info.TreasureID);

                    Debug.Log(
                        $"Removed {removedCount} entries from Gameplay.TreasureInfoList for TreasureID: {info.TreasureID}");

                    // now lose the info UI in the end
                    TreasureHuntInfoUI.DisableScreen();

                    // Refresh counters
                    RefreshTreasureCountsFromUI();

                    // load the UserUI content again
                    UserUIManager.Instance.SetTreasureHuntContent();

                    //return;
                }
                else
                {
                    loading.SetUI_Loading("Couldn't delete, try again in a few minutes...", true);
                    await UniTask.WaitForSeconds(1.0f);
                    loading.SetUI_Loading("", false);
                }
            });


            TreasureHuntInfoUI.OnClick_EditTreasure.RemoveAllListeners();
            TreasureHuntInfoUI.OnClick_EditTreasure.AddListener((info) =>
            {
                TreasureHuntInfoUI.DisableScreen();

                TreasureHuntSetupUI.OpenForEdit(info);
            });


            // Open the treasure hunt info panel
            Debug.Log("Treasure Hunt Test, 4");

            var treasureInfo = treasureHuntUI.GetTreasureInfo();

            TreasureHuntInfoUI.SetUI_TreasureHuntInfo(treasureInfo, true);
            TreasureHuntInfoUI.IsSharable = true;

            // Parse stored UTC time safely (ISO 8601 "o")
            if (string.IsNullOrEmpty(treasureInfo.LockedDateAndTime))
            {
                TreasureHuntInfoUI.SetExtraInformation("This treasure is available now.");
                return;
            }

            DateTime lockedTime = DateTime.Parse(
                treasureInfo.LockedDateAndTime,
                null,
                System.Globalization.DateTimeStyles.RoundtripKind);

            // Calculate next unlock time
            DateTime nextUnlockTime = lockedTime.AddHours(treasureInfo.TreasureFrequency);

            // Calculate remaining time
            TimeSpan remaining = nextUnlockTime - DateTime.UtcNow;

            string message;

            if (!treasureInfo.IsLocked || remaining <= TimeSpan.Zero)
            {
                message = "This treasure is available now.";
            }
            else
            {
                // Use TotalHours to avoid wrong values after 24h+
                int hours = (int)remaining.TotalHours;
                int minutes = remaining.Minutes;

                message = $"This treasure is locked. Available in {hours}h {minutes}m.";
            }

            TreasureHuntInfoUI.SetExtraInformation(message);
        }


        #region Business treasure map (GoToMapBtnNew)

        private bool _isBusinessTreasureMapOpen = false;
        private int _businessTreasureMapRunId = 0;
        private readonly List<CustomTreasureIcon> _businessMapIcons = new List<CustomTreasureIcon>();
        private GameObject _businessMapBackCanvas;

        /// <summary>
        /// Opens the same map used while adding a treasure and shows all of this business's treasures on it.
        /// Tapping a treasure opens Edit Treasure.
        /// </summary>
        public async void OnClick_OpenBusinessTreasureMap()
        {
            if (_isBusinessTreasureMapOpen) return;

            var loadingUI = UserUIManager.Instance.LoadingUI;
            var confirmUI = UserUIManager.Instance.ConfirmUI;

            int runId = ++_businessTreasureMapRunId;
            loadingUI.SetUI_Loading("Loading your treasures...", true);

            List<TreasureInfo> treasures = new List<TreasureInfo>();
            string myBusinessUUID = null;
            string myBusinessAddress = null;
            try
            {
                var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser?.Email;
                var businessModel = string.IsNullOrEmpty(email)
                    ? null
                    : await SocialLoginManager.Instance.FetchBusinessUserData(email);

                if (businessModel == null || string.IsNullOrEmpty(businessModel.uuid))
                {
                    loadingUI.SetUI_Loading("", false);
                    confirmUI.SetUI_Confirm(null, "Couldn't load your business information, try again in a few minutes.", true);
                    return;
                }

                myBusinessUUID = businessModel.uuid;
                if (!string.IsNullOrWhiteSpace(businessModel.street))
                    myBusinessAddress =
                        $"{businessModel.street}, {businessModel.city}, {businessModel.state} {businessModel.zipCode}, United States";
                var dbList = await SocialLoginManager.Instance.GetTreasuresByBusiness(businessModel.uuid);
                if (dbList != null)
                {
                    foreach (var dbEntry in dbList)
                    {
                        if (dbEntry == null) continue;
                        // same mapping as OnClick_AddTreasure, so Edit Treasure keeps every field
                        treasures.Add(new TreasureInfo
                        {
                            TreasureID = dbEntry.uuid,
                            BusinessUUID = dbEntry.business_id,
                            TreasureName = dbEntry.treasure_name,
                            TreasureDescription = dbEntry.treasure_description,
                            TreasureImageIndex = dbEntry.image_index,
                            ImageUrl = dbEntry.image_url,
                            FreePrizeName = dbEntry.free_prize_name,
                            RewardType = dbEntry.reward_type,
                            TreasureFrequency = dbEntry.treasure_frequency,
                            TreasureDiscount = dbEntry.treasure_discount,
                            Address = dbEntry.address,
                            Longitude = dbEntry.longitude,
                            Latitude = dbEntry.latitude,
                            TreasureStatus = dbEntry.treasure_status,
                            BusinessAddress = dbEntry.business_address,
                            LockedDateAndTime = dbEntry.created_at?.UtcDateTime.ToString("o") ?? "",
                            CreatedDateTime = dbEntry.created_date_time ?? global::System.DateTimeOffset.MinValue
                        });
                    }
                }
            }
            catch (global::System.Exception e)
            {
                Debug.LogWarning($"[BusinessMap] Could not load treasures: {e.Message}");
            }

            if (runId != _businessTreasureMapRunId) return;
            loadingUI.SetUI_Loading("", false);

            // same as Add Treasure: hide the UI and show the map (no pinning here)
            IsMapPinningAllowed = false;
            SetMainCanvasStatus(false);
            _isBusinessTreasureMapOpen = true;
            ShowBusinessMapBackButton(true);
            KeepBusinessNavigationVisible(true); // bottom navigation buttons stay on the map

            ClearBusinessMapIcons();

            // open the map on the saved business location
            await CenterBusinessMapOnBusiness(runId, myBusinessAddress);
            if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;

            var coinSpreader = new CoinSpreader(); // coins at the same place are drawn a little apart
            foreach (var info in treasures)
            {
                if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;

                if (_businessIconsSO == null || !_businessIconsSO.TryGetIcon(info.TreasureImageIndex, out var sprite))
                    continue;

                // same placement as the Add Treasure map (saved address -> map position)
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(info.Address, info.Latitude, info.Longitude);
                if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;

                var icon = Instantiate(_customTreasureIconPrefab);
                if (position.HasValue)
                    icon.transform.position = coinSpreader.Next(position.Value, icon.transform);

                icon.SetCustomTreasureIcon(info, sprite);

                foreach (var canvas in icon.GetComponentsInChildren<Canvas>(true))
                    if (canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null)
                        canvas.worldCamera = Camera.main;

                icon.OnClickEvent.RemoveAllListeners();
                icon.OnClickEvent.AddListener((treasureInfo, _) => OnClick_BusinessMapTreasure(treasureInfo));

                _businessMapIcons.Add(icon);
            }

            int coinCount = _businessMapIcons.Count;

            // white circle at every business that has no treasure yet (same image as the user map)
            await SpawnBusinessMapCircles(runId, treasures, myBusinessUUID);

            Debug.Log($"[BusinessMap] Showing {coinCount} treasure(s) and {_businessMapIcons.Count - coinCount} business circle(s) on the map.");
        }

        /// <summary>
        /// Points the map camera at the business's saved location (same address -> map position
        /// lookup as the business circle), so the business is visible as soon as the map opens.
        /// </summary>
        private async UniTask CenterBusinessMapOnBusiness(int runId, string businessAddress)
        {
            if (string.IsNullOrWhiteSpace(businessAddress) || AddressToMapManager.Instance == null) return;

            Vector3? position = null;
            try
            {
                position = await AddressToMapManager.Instance.FindAddressOnMapAsync(businessAddress);
            }
            catch (global::System.Exception e)
            {
                Debug.LogWarning($"[BusinessMap] Could not find the business location: {e.Message}");
            }
            if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;
            if (!position.HasValue) return;

            var mapCamera = Camera.main != null ? Camera.main.GetComponent<MapCamera2>() : null;
            if (mapCamera == null) mapCamera = FindFirstObjectByType<MapCamera2>();
            if (mapCamera != null)
                mapCamera.CenterOn(position.Value);
        }

        /// <summary>
        /// Same circles as the user map: placed at the registered address of every business with no treasure.
        /// </summary>
        private async UniTask SpawnBusinessMapCircles(int runId, List<TreasureInfo> ownTreasures, string myBusinessUUID)
        {
            // only the logged-in business, and only when it has no treasure yet
            if (string.IsNullOrEmpty(myBusinessUUID)) return;
            if (ownTreasures != null && ownTreasures.Count > 0) return;

            var sprite = (Resources.Load<Sprite>("GreyStorefrontCoin") ?? Resources.Load<Sprite>("BusinessCircleMarker"));
            if (sprite == null)
            {
                Debug.LogWarning("[BusinessMap] Marker image not found (Resources/GreyStorefrontCoin).");
                return;
            }

            // businesses that already have a treasure (active or not)
            var businessesWithTreasure = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (Gameplay.TreasureInfoList != null)
                foreach (var t in Gameplay.TreasureInfoList)
                    if (t != null && !string.IsNullOrEmpty(t.BusinessUUID))
                        businessesWithTreasure.Add(t.BusinessUUID.Trim());
            foreach (var t in ownTreasures)
                if (t != null && !string.IsNullOrEmpty(t.BusinessUUID))
                    businessesWithTreasure.Add(t.BusinessUUID.Trim());

            List<BusinessUserModel> businesses = null;
            try
            {
                businesses = await SocialLoginManager.Instance.FetchAllBusinessUsers();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[BusinessMap] Could not load businesses: {e.Message}");
            }
            if (businesses == null) return;

            // coin size, so a circle never sits on top of a coin
            float coinWidth = 5f;
            foreach (var c in _businessMapIcons)
            {
                if (c == null) continue;
                var rt = c.transform.Find("Canvas/IconImg") as RectTransform;
                if (rt != null)
                {
                    var corners = new Vector3[4];
                    rt.GetWorldCorners(corners);
                    float w = Vector3.Distance(corners[0], corners[3]);
                    if (w > 0.0001f) coinWidth = w;
                }
                break;
            }
            var coins = new List<CustomTreasureIcon>(_businessMapIcons);

            foreach (var business in businesses)
            {
                if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;
                if (business == null || string.IsNullOrWhiteSpace(business.street)) continue;
                if (string.IsNullOrEmpty(business.uuid) ||
                    !string.Equals(business.uuid.Trim(), myBusinessUUID.Trim(), System.StringComparison.OrdinalIgnoreCase))
                    continue; // other businesses are not shown on this map
                if (businessesWithTreasure.Contains(business.uuid.Trim()))
                    continue;

                string address =
                    $"{business.street}, {business.city}, {business.state} {business.zipCode}, United States";
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(address);
                if (runId != _businessTreasureMapRunId || !_isBusinessTreasureMapOpen) return;
                if (!position.HasValue) continue;

                bool onCoin = false;
                foreach (var c in coins)
                    if (c != null && Vector3.Distance(c.transform.position, position.Value) < coinWidth)
                    {
                        onCoin = true;
                        break;
                    }
                if (onCoin) continue;

                var circle = Instantiate(_customTreasureIconPrefab);
                circle.transform.position = position.Value;
                circle.transform.localScale *= BusinessCircleSize;
                circle.SetCustomTreasureIcon(null, sprite);
                LayCircleFlatOnMap(circle);
                circle.OnClickEvent.RemoveAllListeners();

                bool isMyBusiness = !string.IsNullOrEmpty(myBusinessUUID) && !string.IsNullOrEmpty(business.uuid) &&
                                    string.Equals(business.uuid.Trim(), myBusinessUUID.Trim(),
                                        System.StringComparison.OrdinalIgnoreCase);
                if (isMyBusiness)
                {
                    // own business circle: open Add Treasure (same as the Add button)
                    foreach (var canvas in circle.GetComponentsInChildren<Canvas>(true))
                        if (canvas.renderMode == RenderMode.WorldSpace && canvas.worldCamera == null)
                            canvas.worldCamera = Camera.main;
                    circle.OnClickEvent.AddListener((_, __) => OnClick_MyBusinessCircle());
                }
                // other businesses' circles are only markers

                _businessMapIcons.Add(circle);
            }
        }

        [Tooltip("Size of the white business circle compared to a coin (same as the user map).")]
        public float BusinessCircleSize = 0.45f;

        /// Same look as the user map circle: flat on the map, no spinning, no shadow.
        private static void LayCircleFlatOnMap(CustomTreasureIcon marker)
        {
            foreach (var anim in marker.GetComponentsInChildren<Animator>(true))
                anim.enabled = false;

            var shadow = marker.transform.Find("Canvas/Shadow");
            if (shadow != null) shadow.gameObject.SetActive(false);

            var canvas = marker.transform.Find("Canvas");
            if (canvas != null)
                canvas.rotation = Quaternion.Euler(90f, 0f, 0f);

            var icon = marker.transform.Find("Canvas/IconImg");
            if (icon != null)
            {
                icon.localRotation = Quaternion.identity;
                icon.localScale = new Vector3(1.7f, 1.7f, 1.7f);
                var p = icon.localPosition;
                icon.localPosition = new Vector3(p.x, p.y, -2f);
            }
        }

        private void OnClick_MyBusinessCircle()
        {
            if (!_isBusinessTreasureMapOpen) return;

            CloseBusinessTreasureMap();
            OnClick_AddTreasureFinal();
        }

        private void OnClick_BusinessMapTreasure(TreasureInfo info)
        {
            if (!_isBusinessTreasureMapOpen || info == null) return;

            CloseBusinessTreasureMap();

            // open Edit Treasure for this treasure (location stays the same)
            TreasureHuntSetupUI.OpenForEdit(info);
        }

        /// <summary>
        /// Leaves the business treasure map and shows the UI again.
        /// </summary>
        public void CloseBusinessTreasureMap()
        {
            _businessTreasureMapRunId++;
            _isBusinessTreasureMapOpen = false;
            ClearBusinessMapIcons();
            ShowBusinessMapBackButton(false);
            KeepBusinessNavigationVisible(false);
            SetMainCanvasStatus(true);
        }

        // ───────────── bottom navigation on the business map ─────────────
        private CanvasGroup _businessNavGroup;
        private bool _businessNavGroupAdded;
        private bool _businessNavIgnoredParentBefore;
        private bool _businessNavButtonsHooked;
        // while the map is open the navigation is drawn on its own canvas so the hidden UI can't hide it
        private GameObject _businessNavCanvas;
        private Transform _businessNavOriginalParent;
        private int _businessNavSiblingIndex;

        /// <summary>
        /// The whole UI is hidden while the map is shown; the bottom navigation (BusinessPart/ProfilePart/Navigation)
        /// stays visible by ignoring the hidden parent. Tapping one of its buttons closes the map first.
        /// </summary>
        private void KeepBusinessNavigationVisible(bool keep)
        {
            if (_businessNavGroup == null)
            {
                var nav = UserUIManager.Instance != null
                    ? UserUIManager.Instance.transform.Find("BusinessPart/ProfilePart/Navigation")
                    : null;
                if (nav == null)
                {
                    if (keep) Debug.LogWarning("[BusinessMap] Bottom navigation not found.");
                    return;
                }

                _businessNavGroup = nav.GetComponent<CanvasGroup>();
                if (_businessNavGroup == null)
                {
                    _businessNavGroup = nav.gameObject.AddComponent<CanvasGroup>();
                    _businessNavGroupAdded = true;
                }
                _businessNavIgnoredParentBefore = _businessNavGroup.ignoreParentGroups;
            }

            if (keep && !_businessNavButtonsHooked)
            {
                _businessNavButtonsHooked = true;
                foreach (var btn in _businessNavGroup.GetComponentsInChildren<Button>(true))
                    btn.onClick.AddListener(() =>
                    {
                        if (_isBusinessTreasureMapOpen) CloseBusinessTreasureMap();
                    });
            }

            _businessNavGroup.ignoreParentGroups = keep || _businessNavIgnoredParentBefore;
            if (keep)
            {
                _businessNavGroup.alpha = 1f;
                _businessNavGroup.interactable = true;
                _businessNavGroup.blocksRaycasts = true;
            }

            MoveBusinessNavigationToMapCanvas(keep);
        }

        /// <summary>
        /// keep = true: puts the bottom navigation on its own on-screen canvas (above the map), same size and place.
        /// keep = false: puts it back where it was in the UI.
        /// </summary>
        private void MoveBusinessNavigationToMapCanvas(bool keep)
        {
            if (_businessNavGroup == null) return;
            var nav = _businessNavGroup.transform;

            if (!keep)
            {
                if (_businessNavOriginalParent != null && nav.parent != _businessNavOriginalParent)
                {
                    nav.SetParent(_businessNavOriginalParent, false);
                    nav.SetSiblingIndex(_businessNavSiblingIndex);
                }
                if (_businessNavCanvas != null) _businessNavCanvas.SetActive(false);
                return;
            }

            if (_businessNavCanvas == null)
            {
                _businessNavCanvas = new GameObject("[BusinessTreasureMapNavigation]");
                var canvas = _businessNavCanvas.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 499; // above the map, below the back button

                // same scaling as the main UI so the navigation looks exactly the same
                var scaler = _businessNavCanvas.AddComponent<CanvasScaler>();
                var mainScaler = UserUIManager.Instance != null ? UserUIManager.Instance.GetComponent<CanvasScaler>() : null;
                if (mainScaler != null)
                {
                    scaler.uiScaleMode = mainScaler.uiScaleMode;
                    scaler.referenceResolution = mainScaler.referenceResolution;
                    scaler.screenMatchMode = mainScaler.screenMatchMode;
                    scaler.matchWidthOrHeight = mainScaler.matchWidthOrHeight;
                    scaler.referencePixelsPerUnit = mainScaler.referencePixelsPerUnit;
                }
                else
                {
                    scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    scaler.referenceResolution = new Vector2(1080, 1920);
                    scaler.matchWidthOrHeight = 0.5f;
                }
                _businessNavCanvas.AddComponent<GraphicRaycaster>();
            }

            _businessNavCanvas.SetActive(true);

            if (nav.parent != _businessNavCanvas.transform)
            {
                _businessNavOriginalParent = nav.parent;
                _businessNavSiblingIndex = nav.GetSiblingIndex();
                nav.SetParent(_businessNavCanvas.transform, false);
            }
            nav.gameObject.SetActive(true);
        }

        private void ClearBusinessMapIcons()
        {
            foreach (var icon in _businessMapIcons)
                if (icon != null) Destroy(icon.gameObject);
            _businessMapIcons.Clear();
        }

        private void Update()
        {
            // Android back button / Escape closes the business treasure map
            if (_isBusinessTreasureMapOpen && Input.GetKeyDown(KeyCode.Escape))
                CloseBusinessTreasureMap();
        }

        /// <summary>
        /// Small X button (copy of the Treasure Setup X) shown on top of the map to go back.
        /// </summary>
        private void ShowBusinessMapBackButton(bool show)
        {
            if (!show)
            {
                if (_businessMapBackCanvas != null) _businessMapBackCanvas.SetActive(false);
                return;
            }

            if (_businessMapBackCanvas == null)
            {
                _businessMapBackCanvas = new GameObject("[BusinessTreasureMapBack]");
                var canvas = _businessMapBackCanvas.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 500;
                var scaler = _businessMapBackCanvas.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080, 2338);
                scaler.matchWidthOrHeight = 0.5f;
                _businessMapBackCanvas.AddComponent<GraphicRaycaster>();

                var template = TreasureHuntSetupUI != null
                    ? TreasureHuntSetupUI.transform.Find("Content/CancelBtn")?.GetComponent<Button>()
                    : null;

                Button backBtn;
                if (template != null)
                {
                    backBtn = Instantiate(template, _businessMapBackCanvas.transform, false);
                    for (int i = 0; i < backBtn.onClick.GetPersistentEventCount(); i++)
                        backBtn.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
                    backBtn.onClick.RemoveAllListeners();
                    backBtn.gameObject.SetActive(true);
                    foreach (var g in backBtn.GetComponentsInChildren<Graphic>(true)) g.enabled = true;

                    // Hide the "Cancel" label so only the X icon shows on the map
                    foreach (var t in backBtn.GetComponentsInChildren<TMP_Text>(true))
                        t.gameObject.SetActive(false);
                }
                else
                {
                    var go = new GameObject("BackBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                    go.transform.SetParent(_businessMapBackCanvas.transform, false);
                    go.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);
                    var label = new GameObject("X", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
                    label.transform.SetParent(go.transform, false);
                    label.text = "X";
                    label.fontSize = 60;
                    label.alignment = TextAlignmentOptions.Center;
                    label.rectTransform.anchorMin = Vector2.zero;
                    label.rectTransform.anchorMax = Vector2.one;
                    label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
                    backBtn = go.GetComponent<Button>();
                    ((RectTransform)go.transform).sizeDelta = new Vector2(130, 130);
                }

                var rt = (RectTransform)backBtn.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-50f, -140f);
                rt.localScale = Vector3.one;
                rt.localRotation = Quaternion.identity;

                // X button: 2x bigger, plain white cross on top of the map (no outline / shadow / effects)
                rt.sizeDelta *= 2f;
                var xImage = backBtn.GetComponent<Image>();
                if (xImage != null)
                {
                    // white copy of the same cross sprite (Image color can only darken the green original)
                    var whiteCross = Resources.Load<Sprite>("MapCloseCrossWhite");
                    if (whiteCross != null) xImage.sprite = whiteCross;
                    xImage.color = Color.white;
                }

                // turn off any visual effects (outline, shadow, etc.) on the button and its children
                foreach (var effect in backBtn.GetComponentsInChildren<UnityEngine.UI.BaseMeshEffect>(true))
                    effect.enabled = false;

                backBtn.onClick.AddListener(CloseBusinessTreasureMap);
            }

            _businessMapBackCanvas.SetActive(true);
        }

        #endregion

        [SerializeField] private TMP_FontAsset _fontAsset;

        [ContextMenu("Change Full Scene Font")]
        private void Change()
        {
            if (_fontAsset == null)
            {
                Debug.LogWarning("No font asset assigned!");
                return;
            }

            // Find all TMP text components in the scene (including inactive ones)
            TMP_Text[] texts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            int changedCount = 0;

            foreach (TMP_Text text in texts)
            {
                if (text == null)
                    continue;

                text.font = _fontAsset;

#if UNITY_EDITOR
                // Mark object dirty so changes save in editor
                UnityEditor.EditorUtility.SetDirty(text);
#endif

                changedCount++;
            }

            Debug.Log($"Changed font for {changedCount} TMP text objects.");
        }
    }
}