using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using DashingDuck.Business;
using DashingDuck.Enums;
using DashingDuck.IAP;
using DashingDuck.UI;
using Mapbox.Map;
using Mapbox.Unity.Map;
// using Mapbox.Unity.MeshGeneration.Data;
// using Mono.Cecil;
using Supabase.Storage.Exceptions;
using TMPro;
using Unity.VisualScripting;
// using UnityEditor.Purchasing;
using UnityEngine;
using UnityEngine.Analytics;
using UnityEngine.Events;

// using UnityEngine.Purchasing.MiniJSON;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using ZXing.QrCode.Internal;

namespace DashingDuck
{
    public class CitySimulatorUIManager : MonoBehaviour
    {
        public static CitySimulatorUIManager Instance;
        [SerializeField] UI_Confirm _confirmUI;
        [SerializeField] UI_Loading _loadingUI;
        [SerializeField] UI_BlackWindowLoading _blackWindowLoadingUI;
        [Header("Historic Landmarks")]
        [Tooltip("Testing phase: at the landmark, 'Scan Now' acts as if its QR was scanned (no camera on the computer).")]
        public bool LandmarkTestingPhase = false;

        public UI_Confirm GetConfirmUI() => _confirmUI;
        public UI_Loading GetLoadingUI() => _loadingUI;
        public UI_BlackWindowLoading GetBlackWindowLoadingUI() => _blackWindowLoadingUI;
        bool _mapRevealDone;
        AbstractMapVisualizer _boundMapVisualizer;
        public UI_Pouch PouchUI;

        [Tooltip("When we select some state/city, we can see the info on all the shops in that area")]
        public Button ListViewBtn;
        bool _listViewWasOnBeforePouch;
        bool _pouchHidingListView;

        public GameObject duckPanel;

        public Button MapViewBtn;
        public GameObject ListViewPanel;
        public GameObject ListViewItemParent; // for spawning these list view items
        public UI_ListViewItem ListViewItemUIPrefab;
        private List<UI_ListViewItem> _spawnedListViewItems = new List<UI_ListViewItem>();


        private string _currentlySearchedShopName = "";
        private AbstractMap _map;

        // for navigation of shop images on the map

        private ShopImageOnMap _currentActiveShopOnMap;
        [SerializeField] private UI_ShopMarkerInfo _shopMarkerInfo;
        public UI_ShopMarkerInfo GetShopMarkerInfo() => _shopMarkerInfo;

        public UI_Leaderboard LeaderboardPrefabUI;
        public Transform LeaderboardParent;

        [SerializeField] private UI_ShopItem _shopItemUIPrefab;
        [SerializeField] private Transform _shopItemParentHeadWear;
        [SerializeField] private Transform _shopItemParentFaceWear;
        [SerializeField] private Transform _shopItemParentBottomWear;

        private List<UI_ShopItem> _spawnedShopItems = new List<UI_ShopItem>();

        [SerializeField] private UI_ShopProfile _shopProfileUI;
        public UI_ShopProfile GetShopProfileIU => _shopProfileUI;
        [SerializeField] TMP_Text _profileUsernameText;
        [SerializeField] GameObject _scannerPanel;


        public Transform WearIcon3DSpawnTransform; // the place where the 3D thing is going to be spawned
        public Canvas MainCanvas;
        public Canvas SecondayCanvas;
        public Button SecondayCanvasBackBtn;
        public Button MainProfileBtn;
        public bool IsTestingForIAP = true;
        private bool _isLoadingScanner = false;
        public Transform duckGameObjectContainer;
        [SerializeField] TMP_Text _leaderBoardUserNameText;
        public void SetLeaderBoardUserNameText(string username) => _leaderBoardUserNameText.text = username;


        // New
        [SerializeField] private MapAeroplane _mapAeroplane;
        private List<BroadcastPopupInfo> _broadcastPopupInfoList = new List<BroadcastPopupInfo>();
        private Dictionary<string, Texture2D> _broadcastingTexturesDictionary = new Dictionary<string, Texture2D>();

        // Custom Icons
        [SerializeField] private CustomIconMarker _customIconMarkerPrefab;
        [SerializeField] private UI_CustomIconMarkerDetail _customIconMarkerDetaulUI;
        private List<CustomIconMarker> _spawnedCustomIconMarkersList = new List<CustomIconMarker>();


        // Notification
        [SerializeField] private UI_NotificationPopup _notificatinPopupUI;
        public UI_NotificationPopup NotificationPopUI => _notificatinPopupUI;

        [SerializeField] private UI_ImageDisplay _ImageDisplayUI;
        public UI_ImageDisplay GetImageDisplayUI() => _ImageDisplayUI;

        [SerializeField] UI_GuestMessage _guestMsgUI;
        public UI_GuestMessage GuestMessageUI => _guestMsgUI;

        [SerializeField] UI_TreasureHuntInfo _treasureHuntInfoUI;
        public UI_TreasureHuntInfo GetTreasureHuntInfoUI() => _treasureHuntInfoUI;
        [SerializeField] CustomTreasureIcon _customTreasureIconPrefab;
        [SerializeField] UI_TreasureWallet _treasureWalletPrefabUI;
        [SerializeField] Transform _treasureWalletParent;
        [SerializeField] GameObject _pouchItemImage;
        [SerializeField] GameObject _pouchEmptyImage;
        [SerializeField] Button _findTreasureBtn;

        List<UI_TreasureWallet> _spawnedTreasureWalletList = new List<UI_TreasureWallet>();
        readonly List<CustomTreasureIcon> _spawnedTreasureIcons = new List<CustomTreasureIcon>();

        public UnityEvent<TreasureInfo> OnTreasureScanned;
        public UnityEvent<TreasureInfo> OnTreasureRedeemed;

        // after claim
        [SerializeField] private UI_AfterClaim _afterClaimUI;
        public UI_AfterClaim GetAfterClaimUI() => _afterClaimUI;

        [SerializeField] Animator _whiteScreenAnim;
        public Animator GetWhiteScreenAnim() => _whiteScreenAnim;

        [SerializeField] UI_YesNoOption _yesNoOptionUI;
        public UI_YesNoOption GetYesNoOptionUI() => _yesNoOptionUI;

        [SerializeField] UI_MarkTrailItem _markTrailItemPrefab;
        [SerializeField] Transform _markTrailItemParent;
        readonly List<UI_MarkTrailItem> _spawnedMarkTrailItems = new List<UI_MarkTrailItem>();


        void Awake()
        {
            Instance = this;
            if (ListViewBtn != null) ListViewBtn.onClick.AddListener(OnClickListView);
            if (MapViewBtn != null) MapViewBtn.onClick.AddListener(OnClickMapView);
            if (_findTreasureBtn != null)
            {
                _findTreasureBtn.onClick.RemoveAllListeners();
                _findTreasureBtn.onClick.AddListener(ClosePouchLikeBack);
            }
            InitBindings();
        }

        async void Start()
        {
            if (_blackWindowLoadingUI != null)
                _blackWindowLoadingUI.SetUI_Loading("Give us a few seconds so we can get the MAP ready...", true);

            if (_mapRevealDone)
                RevealInitialMap();
            else
                HoldLoadingUntilMapReady().Forget();

            SetBroadcastingContent();
            SetCustomIconContent();
            SetNotificationPopupContent();
            SetTreasureHuntContent();
            await RefreshWalletScrath();
        }


        async void OnEnable()
        {
            // CitySimulatorManager.Awake may not have run yet (no guaranteed Awake/OnEnable order between objects)
            if (CitySimulatorManager.Instance == null)
            {
                bool isCanceled = await UniTask.WaitUntil(() => CitySimulatorManager.Instance != null,
                    cancellationToken: this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow();
                if (isCanceled || !isActiveAndEnabled) return;
            }

            OnClickMainProfile_JustMakeDuck();
        }

        private void OnClickMainProfile_JustMakeDuck()
        {
            if (CitySimulatorManager.Instance.SecondayCamera.gameObject.activeSelf) return;

            Debug.LogError("Just make duck");
            foreach (Transform child in CitySimulatorUIManager.Instance.duckGameObjectContainer)
                Destroy(child.gameObject);

            // await UniTask.WaitForSeconds(UnityEngine.Random.Range(1f, 3f));
            // now at this place we need to hide the canvas and display the original 3D thing appearing in the center of the screen
            Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            var mainDuckToSpawn = CitySimulatorManager.Instance.MainDuckAvatar;

            var duckAvatar = Instantiate(mainDuckToSpawn, spawnTransform.position, Quaternion.identity,
                CitySimulatorUIManager.Instance.duckGameObjectContainer);
            duckAvatar.transform.position = spawnTransform.position;
            duckAvatar.transform.localRotation = Quaternion.identity;
            duckAvatar.transform.Rotate(Vector3.up, -180f, Space.World);


            // now we have to spawn the head, face and the body wearable that he's currently wearing
            // fetch those by using sprites since those sprites are already being applied to the main 2D image
            var headSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.HeadWearImg;
            var faceSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.FaceWearImg;
            var bottomSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.BottomWearImg;

            // now fetch the main SO so we can easily access the whole data later on
            var duckWearCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();
            var headSO = duckWearCollection != null && headSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(headSpriteApplied.sprite)
                : null;
            var faceSO = duckWearCollection != null && faceSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(faceSpriteApplied.sprite)
                : null;
            var bottomSO = duckWearCollection != null && bottomSpriteApplied != null
                ? duckWearCollection.GetDuckWearBasedOnSprite(bottomSpriteApplied.sprite)
                : null;

            // now spawn the actual 3D wearables
            Transform mainParent = null;
            if (headSO != null && headSO.Icon3D != null && duckAvatar.HeadSpawnTransform != null)
            {
                mainParent = duckAvatar.HeadSpawnTransform
                    .FirstOrDefault(tr => tr != null && tr.name == headSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var head3D = Instantiate(headSO.Icon3D, mainParent.position, Quaternion.identity);
                    head3D.SetRotatableStatus(false);
                    head3D.transform.position = duckAvatar.transform.position;
                    head3D.transform.SetParent(mainParent);
                    head3D.transform.localPosition = Vector3.zero;
                    head3D.transform.localRotation = Quaternion.identity;
                    if (int.Parse(headSO.ProductID) == 7)
                    {
                        head3D.transform.localScale *= 2.5f;
                    }
                    else
                    {
                        head3D.transform.localScale *= 1.5f;
                    }
                }
            }

            Debug.Log(
                $"DuckStatus, mainParent:{mainParent != null}, duckAvatar:{duckAvatar != null}, faceSO{faceSO != null}");


            if (faceSO != null && faceSO.Icon3D != null && duckAvatar.FaceSpawnTransform != null)
            {
                mainParent = duckAvatar.FaceSpawnTransform
                    .FirstOrDefault(tr => tr != null && tr.name == faceSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var face3D = Instantiate(faceSO.Icon3D, mainParent.position, Quaternion.identity);
                    face3D.SetRotatableStatus(false);
                    face3D.transform.SetParent(mainParent);
                    face3D.transform.position = duckAvatar.transform.position;
                    face3D.transform.localPosition = Vector3.zero;
                    face3D.transform.localRotation = Quaternion.identity;
                    face3D.transform.localScale *= 2f;
                }
            }


            if (bottomSO != null && bottomSO.Icon3D != null && duckAvatar.BottomSpawnTransform != null)
            {
                mainParent = duckAvatar.BottomSpawnTransform
                    .FirstOrDefault(tr => tr != null && tr.name == bottomSO.ProductID.ToString())?.transform;
                if (mainParent != null)
                {
                    var bottom3D = Instantiate(bottomSO.Icon3D, mainParent.position, Quaternion.identity);
                    bottom3D.SetRotatableStatus(false);
                    bottom3D.transform.SetParent(mainParent);
                    bottom3D.transform.position = duckAvatar.transform.position;
                    bottom3D.transform.localPosition = Vector3.zero;
                    bottom3D.transform.localRotation = Quaternion.identity;
                }
            }

            // bottom3D.transform.localScale *= 1.5f;

            // Transform spawnTransform = CitySimulatorUIManager.Instance.WearIcon3DSpawnTransform;
            // var mainDuckToSpawn = CitySimulatorManager.Instance.MainDuckAvatar;

            // var duckAvatar = Instantiate(mainDuckToSpawn, spawnTransform.position, Quaternion.identity, CitySimulatorUIManager.Instance.duckGameObjectContainer);
            // duckAvatar.gameObject.layer = LayerMask.NameToLayer("renderLayer");
            // duckAvatar.transform.position = spawnTransform.position;
            // duckAvatar.transform.localRotation = Quaternion.identity;
            // duckAvatar.transform.Rotate(Vector3.up, -180f, Space.World);

            // var headSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.HeadWearImg;
            // var faceSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.FaceWearImg;
            // var bottomSpriteApplied = CitySimulatorUIManager.Instance.GetShopProfileIU.BottomWearImg;

            // var duckWearCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();
            // var headSO = duckWearCollection.GetDuckWearBasedOnSprite(headSpriteApplied.sprite);
            // var faceSO = duckWearCollection.GetDuckWearBasedOnSprite(faceSpriteApplied.sprite);
            // var bottomSO = duckWearCollection.GetDuckWearBasedOnSprite(bottomSpriteApplied.sprite);

            // Transform mainParent = duckAvatar.HeadSpawnTransform
            //     .FirstOrDefault(tr => tr.name == headSO.ProductID.ToString());

            // var head3D = Instantiate(headSO.Icon3D, mainParent.position, Quaternion.identity);
            // head3D.SetRotatableStatus(false);
            // head3D.transform.SetParent(mainParent);
            // head3D.transform.localPosition = Vector3.zero;
            // head3D.transform.localRotation = Quaternion.identity;
            // head3D.transform.localScale *= 1.5f;

            // mainParent = duckAvatar.FaceSpawnTransform
            //     .FirstOrDefault(tr => tr.name == faceSO.ProductID.ToString());

            // var face3D = Instantiate(faceSO.Icon3D, mainParent.position, Quaternion.identity);
            // face3D.SetRotatableStatus(false);
            // face3D.transform.SetParent(mainParent);
            // face3D.transform.localPosition = Vector3.zero;
            // face3D.transform.localRotation = Quaternion.identity;
            // face3D.transform.localScale *= 1.5f;

            // mainParent = duckAvatar.BottomSpawnTransform
            //     .FirstOrDefault(tr => tr.name == bottomSO.ProductID.ToString());

            // var bottom3D = Instantiate(bottomSO.Icon3D, mainParent.position, Quaternion.identity);
            // bottom3D.SetRotatableStatus(false);
            // bottom3D.transform.SetParent(mainParent);
            // bottom3D.transform.localPosition = Vector3.zero;
            // bottom3D.transform.localRotation = Quaternion.identity;
        }


        /// <summary>
        /// For opening up camera
        /// </summary>
        public async void OnClickScanner()
        {
            if (Session.IsGuest)
            {
                CitySimulatorUIManager.Instance.GuestMessageUI.SetUI_GuesMessage("Sign in to access your pouch and redeem rewards...", true);
                return;
            }

            if (_isLoadingScanner) return;
            _isLoadingScanner = true;
            _blackWindowLoadingUI.SetAnimator();
            _blackWindowLoadingUI.SetUI_Loading("Loading camera for scanning...", true);

            bool activeValue = true;
            int times = 5;

            while (true)
            {
                await UniTask.WaitForSeconds(.5f);
                _scannerPanel.SetActive(activeValue);
                activeValue = !activeValue;
                times++;

                if (times >= 10f) break;
            }

            // finally open the scanner
            _scannerPanel.SetActive(true);
            _isLoadingScanner = false;
            _blackWindowLoadingUI.SetUI_Loading("", false);
        }

        public void ShowScannerPanel()
        {
            if (_scannerPanel != null) _scannerPanel.SetActive(true);
        }

        public void HideScannerPanel()
        {
            if (_scannerPanel != null) _scannerPanel.SetActive(false);
        }


        // public void OnClickMainMenuBtn()
        // {
        //     //tWork
        //     // Debug.LogError("AutoLoginOnBusinessMainMenu");

        //     // if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
        //     // {
        //     Debug.LogError("AutoLoginOnBusinessMainMenu");
        //     SupabaseManager.Instance.AutoLoginOnBusinessMainMenu = true;
        //     SceneManager.LoadScene(0);
        //     // }
        // }


        // public async void OnClickMainMenuBtn()
        // {
        //     Debug.LogError("AutoLoginOnBusinessMainMenu");

        //     SupabaseManager.Instance.AutoLoginOnBusinessMainMenu = true;

        //     _loadingUI.SetUI_Loading("Returning to main menu...", true, true, 0);

        //     AsyncOperation operation = SceneManager.LoadSceneAsync(0);
        //     operation.allowSceneActivation = false;

        //     float displayedProgress = 0f;

        //     while (!operation.isDone)
        //     {
        //         float targetProgress = Mathf.Clamp01(operation.progress / 0.9f);

        //         displayedProgress = Mathf.MoveTowards(displayedProgress, targetProgress, Time.deltaTime);

        //         _loadingUI.SetUI_Loading(
        //             "Returning to main menu...",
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

        public async void OnClickMainMenuBtn()
        {
            Debug.LogError("AutoLoginOnBusinessMainMenu");

            SupabaseManager.Instance.AutoLoginOnBusinessMainMenu = true;

            _loadingUI.SetUI_Loading("Returning to main menu...", true, true, 0f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(0);
            operation.allowSceneActivation = false;

            float minLoadDuration = 4f; // change to 3f, 4f, or 5f
            float elapsedTime = 0f;
            await UniTask.Delay(800);


            while (elapsedTime < minLoadDuration || operation.progress < 0.9f)
            {
                elapsedTime += Time.deltaTime;

                float displayedProgress = Mathf.Clamp01(elapsedTime / minLoadDuration);

                _loadingUI.SetUI_Loading(
                    "Returning to main menu...",
                    true,
                    true,
                    displayedProgress
                );

                await UniTask.Yield();
            }

            _loadingUI.SetUI_Loading("Returning to main menu...", true, true, 1f);

            await UniTask.Delay(200);
            operation.allowSceneActivation = true;
        }

        async void InitBindings()
        {
            // Wait for AbstractMap.Instance to exist
            await UniTask.WaitUntil(() => AbstractMap.Instance != null);
            IAPManager.Instance.OnPurchaseFailed += HandlePurchaseFailed;
            IAPManager.Instance.OnPurchaseSuccessful += HandlePurchaseSuccessful;
            var _map = AbstractMap.Instance;

            // Subscribe *before* map starts initializing
            _map.OnTilesStarting += OnTilesStarting;
            _map.OnInitialized += OnMapInitialized;
            _map.OnTileFinished += OnTileFinished;
            _boundMapVisualizer = _map.MapVisualizer;
            if (_boundMapVisualizer != null)
                _boundMapVisualizer.OnMapVisualizerStateChanged += OnMapVisualizerStateChanged;

            Debug.Log("✅ Subscribed to map events");

            if (_boundMapVisualizer != null && _boundMapVisualizer.State == ModuleState.Finished)
                RevealInitialMap();
        }

        private void OnTilesStarting(List<UnwrappedTileId> list)
        {
            Debug.Log($"🟡 OnTilesStarting → {list.Count} tiles queued");
            if (_mapRevealDone)
                return;

            if (_blackWindowLoadingUI != null)
                _blackWindowLoadingUI.SetUI_Loading("Give us a few seconds so we can get the MAP ready...", true);
        }

        private void OnMapInitialized()
        {
            Debug.Log("🌍 Map initialized (OnInitialized fired)");
        }

        private void OnTileFinished(Mapbox.Unity.MeshGeneration.Data.UnityTile tile)
        {
            Debug.Log($"✅ Tile finished: {tile.name}");
            if (_boundMapVisualizer != null && _boundMapVisualizer.State == ModuleState.Finished)
                RevealInitialMap();
        }

        void OnMapVisualizerStateChanged(ModuleState state)
        {
            if (state == ModuleState.Finished)
                RevealInitialMap();
        }

        async UniTaskVoid HoldLoadingUntilMapReady()
        {
            await UniTask.WaitForSeconds(15f);
            if (!_mapRevealDone)
                RevealInitialMap();
        }

        void RevealInitialMap()
        {
            if (_mapRevealDone)
                return;

            _mapRevealDone = true;
            if (_blackWindowLoadingUI != null)
                _blackWindowLoadingUI.SetUI_Loading("", false);
            if (_loadingUI != null)
                _loadingUI.SetUI_Loading("", false);
        }


        #region Business markers (businesses without a treasure)

        [Header("Business Markers")]
        [Tooltip("Show a grey circle where a business has no treasure (coin) yet.")]
        public bool ShowBusinessMarkers = true;

        [Tooltip("Size of the grey circle compared to a coin (1 = same size).")]
        public float BusinessCircleSize = 0.45f;

        [Tooltip("Optional: marker image. If empty, Resources/GreyStorefrontCoin (shop icon) is used.")]
        [SerializeField] Sprite _businessMarkerSprite;

        readonly List<CustomTreasureIcon> _businessMarkers = new List<CustomTreasureIcon>();

        /// Makes the circle lie flat on the map like a map label: no spinning, no shadow, not floating.
        /// Only used on the grey circles, gold coins are not changed.
        static void LayMarkerFlatOnMap(CustomTreasureIcon marker)
        {
            foreach (var anim in marker.GetComponentsInChildren<Animator>(true))
                anim.enabled = false;

            var shadow = marker.transform.Find("Canvas/Shadow");
            if (shadow != null) shadow.gameObject.SetActive(false);

            var canvas = marker.transform.Find("Canvas");
            if (canvas != null)
                canvas.rotation = Quaternion.Euler(90f, 0f, 0f); // face straight up, flat on the ground

            var icon = marker.transform.Find("Canvas/IconImg");
            if (icon != null)
            {
                icon.localRotation = Quaternion.identity;
                icon.localScale = new Vector3(1.7f, 1.7f, 1.7f);   // round, not oval
                var p = icon.localPosition;
                icon.localPosition = new Vector3(p.x, p.y, -2f);   // just above the ground
            }
        }

        /// Grey circle at every business that has no treasure. Gold coins are not touched.
        async UniTask SpawnBusinessMarkers()
        {
            foreach (var old in _businessMarkers)
                if (old != null) Destroy(old.gameObject);
            _businessMarkers.Clear();

            if (!ShowBusinessMarkers) return;

            var sprite = _businessMarkerSprite != null
                ? _businessMarkerSprite
                : (Resources.Load<Sprite>("GreyStorefrontCoin") ?? Resources.Load<Sprite>("BusinessCircleMarker"));
            if (sprite == null)
            {
                Debug.LogWarning("[BusinessMarkers] Marker image not found (Resources/GreyStorefrontCoin).");
                return;
            }

            // every business that has at least one treasure (active or not, claimed or not)
            var businessesWithTreasure = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (Gameplay.TreasureInfoList != null)
                foreach (var t in Gameplay.TreasureInfoList)
                    if (t != null && !string.IsNullOrEmpty(t.BusinessUUID))
                        businessesWithTreasure.Add(t.BusinessUUID.Trim());

            // never put a circle on top of a gold coin
            float coinWidth = 5f;
            foreach (var c in _spawnedTreasureIcons)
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

            List<BusinessUserModel> businesses = null;
            try
            {
                businesses = await SocialLoginManager.Instance.FetchAllBusinessUsers();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[BusinessMarkers] Could not load businesses: {e.Message}");
            }
            if (businesses == null) return;

            int skipped = 0;
            foreach (var business in businesses)
            {
                if (business == null || string.IsNullOrWhiteSpace(business.street)) continue;
                if (!string.IsNullOrEmpty(business.uuid) && businessesWithTreasure.Contains(business.uuid.Trim()))
                {
                    skipped++;
                    continue;
                }

                string address =
                    $"{business.street}, {business.city}, {business.state} {business.zipCode}, United States";
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(address);
                if (!position.HasValue) continue;

                bool onCoin = false;
                foreach (var c in _spawnedTreasureIcons)
                {
                    if (c != null && Vector3.Distance(c.transform.position, position.Value) < coinWidth)
                    {
                        onCoin = true;
                        break;
                    }
                }
                if (onCoin)
                {
                    skipped++;
                    continue;
                }

                var marker = Instantiate(_customTreasureIconPrefab);
                marker.transform.position = position.Value;
                marker.transform.localScale *= BusinessCircleSize;
                marker.SetCustomTreasureIcon(null, sprite);
                LayMarkerFlatOnMap(marker);

                marker.OnClickEvent.RemoveAllListeners();
                string title = !string.IsNullOrWhiteSpace(business.businessName) ? business.businessName : "This business";
                // heading = business name, address below
                string msg = $"{business.street}, {business.city}\n\nNo treasures here yet. Check back soon!";
                marker.OnClickEvent.AddListener((_, __) => _confirmUI.SetUI_Confirm(null, msg, true, business.businessName, "Close")); // no name -> "CONFIRM"; button says Close

                _businessMarkers.Add(marker);
            }

            Debug.Log($"[BusinessMarkers] Grey circles: {_businessMarkers.Count}, businesses with treasures skipped: {skipped}, gold coins: {_spawnedTreasureIcons.Count}");
        }

        #endregion

        async void SetTreasureHuntContent()
        {
            var loadingUI = _loadingUI;
            var confirmUI = _confirmUI;
            var iconsSO = CitySimulatorManager.Instance != null
                ? CitySimulatorManager.Instance.GetBusinessIconsSO()
                : null;
            Debug.Log($"IconsSO null status {iconsSO == null}");

            if (iconsSO == null)
                return;

            // Clear previous map icons (e.g. scene reload / re-init)
            for (int i = 0; i < _spawnedTreasureIcons.Count; i++)
            {
                if (_spawnedTreasureIcons[i] != null)
                    Destroy(_spawnedTreasureIcons[i].gameObject);
            }
            _spawnedTreasureIcons.Clear();

            // Treasures this user already scanned/claimed → stay off for them
            var claimedTreasureIds = new HashSet<string>();
            var currentUser = SupabaseManager.Instance?.SupabaseClient?.Auth?.CurrentUser;
            if (currentUser != null)
            {
                var claims = await SocialLoginManager.Instance.GetUserClaims(currentUser.Id);
                if (claims != null)
                {
                    for (int i = 0; i < claims.Count; i++)
                    {
                        if (!string.IsNullOrEmpty(claims[i].treasure_id))
                            claimedTreasureIds.Add(claims[i].treasure_id);
                    }
                }
            }

            var coinSpreader = new CoinSpreader(); // coins at the same place are drawn a little apart

            // fetch the data from the static Gameplay class and populate the treasure info
            foreach (var info in Gameplay.TreasureInfoList)
            {
                if (info == null || string.IsNullOrEmpty(info.TreasureID))
                    continue;

                // Already finished for this user — do not show on map
                if (claimedTreasureIds.Contains(info.TreasureID))
                    continue;

                if (!iconsSO.TryGetIcon(info.TreasureImageIndex, out var mainSprite))
                    continue;

                var newTreasureIconOnMap = Instantiate(_customTreasureIconPrefab);

                // now reposition this new treasure icon on the map using the address to map manager
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(info.Address, info.Latitude, info.Longitude);

                if (position.HasValue)
                    newTreasureIconOnMap.transform.position = coinSpreader.Next(position.Value, newTreasureIconOnMap.transform);

                Debug.Log($"MainSprite null status {mainSprite == null}");

                newTreasureIconOnMap.SetCustomTreasureIcon(info, mainSprite);
                _spawnedTreasureIcons.Add(newTreasureIconOnMap);


                newTreasureIconOnMap.OnClickEvent.RemoveAllListeners();
                newTreasureIconOnMap.OnClickEvent.AddListener((info, texture) =>
                {
                    // 🔥 Set basic UI
                    _treasureHuntInfoUI.SetUI_TreasureHuntInfo(info, true);
                    _treasureHuntInfoUI.IsSharable = false;

                    Debug.Log($"Opening treasure: {info.TreasureName}, Discount: {info.TreasureDiscount}");

                    // 🔥 No lock logic here anymore (map is stateless)
                    _treasureHuntInfoUI.SetExtraInformation("Tap to scan this treasure.");

                    // bind the test scan event
                    _treasureHuntInfoUI.OnClick_TestScanEvent.RemoveAllListeners();
                    _treasureHuntInfoUI.OnClick_TestScanEvent.AddListener(async info =>
                    {
                        var loadingUI = _loadingUI;
                        var confirmUI = _confirmUI;


                        Debug.Log($"Test scanning...");


                        loadingUI.SetUI_Loading("Scanning the treasure...", true);

                        // before scanning the treasure we need to check if it's already been scanned by someone else or not
                        var lastScanned = await SocialLoginManager.Instance.GetLatestScanTime(info.TreasureID);

                        if (lastScanned != null)
                        {
                            Debug.Log($"Last scanned test, lastScanned => {lastScanned}");
                            // this is already scanned by someone, we just need to check date and compare with frequency...
                            DateTimeOffset nextAvailable = lastScanned.Value.AddHours(info.TreasureFrequency);

                            var remaining = nextAvailable - DateTimeOffset.UtcNow;

                            Debug.Log($"Last scanned test, remaining => {remaining}");

                            if (remaining <= TimeSpan.Zero)
                            {
                                // cooldown finished → allowed
                                _treasureHuntInfoUI.SetExtraInformation("Available now!");
                                Debug.Log($"Last scanned test, available now");
                            }
                            else
                            {
                                int hours = (int)remaining.TotalHours;
                                int minutes = remaining.Minutes;

                                Debug.Log($"Last scanned test, not abailable, h{hours}, m{minutes} left");

                                confirmUI.SetUI_Confirm(null, $"This treasure is scanned by somebody else, will be available in {hours}h, {minutes}m", true);
                                loadingUI.SetUI_Loading("", false);

                                // optionally block scan button here
                                return;
                            }
                        }

                        // we need to pass the treasure ID into the ScanTreasure API
                        var scanResult = await SocialLoginManager.Instance.ScanTreasure(info.TreasureID);

                        loadingUI.SetUI_Loading("", false);

                        switch (scanResult)
                        {
                            case ScanResult.AlreadyScanned:
                                TurnOffTreasureForCurrentUser(info);
                                confirmUI.SetUI_Confirm(null, "This is already scanned...", true);
                                break;
                            case ScanResult.Success:
                                TurnOffTreasureForCurrentUser(info);
                                confirmUI.SetUI_Confirm(async isConfirmed =>
                            {
                                if (isConfirmed)
                                {
                                    _treasureHuntInfoUI.DisableScreen();
                                    await CitySimulatorManager.Instance.PlayTreasureReward();

                                    // play the white screen animation
                                    _whiteScreenAnim.CrossFade("Appear", .1f);
                                    await UniTask.WaitForSeconds(0.5f);
                                    _whiteScreenAnim.CrossFade("Disappear", .1f);

                                    await RefreshWalletScrath();

                                    var afterClaimUI = _afterClaimUI;
                                    afterClaimUI.SetUI_AfterClaim(info, async () =>
                                    {
                                        // Add to Pouch
                                        await RefreshWalletScrath();
                                        afterClaimUI.DisableScreen();
                                        QRScanner.Instance.OnClickPouchBtn();
                                    },
                                    () =>
                                    {
                                        // Redeem Now — same flow as wallet redeem
                                        afterClaimUI.DisableScreen();
                                        RedeemTreasureFromPopup(info).Forget();
                                    }, true);
                                }
                            }, "Scanning successful...", true); break;
                            case ScanResult.Failed: confirmUI.SetUI_Confirm(null, "Couldn't scan, try again in a few minutes...", true); break;
                        }

                        OnTreasureScanned?.Invoke(info);

                    });
                });
            }
            // Businesses without any treasure get a grey circle marker (gold coins above are unchanged)
            await SpawnBusinessMarkers();
        }

        /// <summary>
        /// Hides/removes a treasure from the map for the current user after they scan/claim it.
        /// Other users still see it (their own map session).
        /// </summary>
        public void TurnOffTreasureForCurrentUser(TreasureInfo info)
        {
            if (info == null || string.IsNullOrEmpty(info.TreasureID))
                return;

            for (int i = _spawnedTreasureIcons.Count - 1; i >= 0; i--)
            {
                var icon = _spawnedTreasureIcons[i];
                if (icon == null)
                {
                    _spawnedTreasureIcons.RemoveAt(i);
                    continue;
                }

                var treasure = icon.GetTreasureInfo();
                if (treasure != null && treasure.TreasureID == info.TreasureID)
                {
                    Destroy(icon.gameObject);
                    _spawnedTreasureIcons.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// During live tracking: hide all map treasures (including the one being navigated to) until arrive/stop.
        /// </summary>
        public void SetTreasureFocusForNavigation(string keepTreasureId)
        {
            for (int i = _spawnedTreasureIcons.Count - 1; i >= 0; i--)
            {
                var icon = _spawnedTreasureIcons[i];
                if (icon == null)
                {
                    _spawnedTreasureIcons.RemoveAt(i);
                    continue;
                }

                icon.gameObject.SetActive(false);
            }

            foreach (var marker in _businessMarkers)
                if (marker != null) marker.gameObject.SetActive(false);

            // historic landmarks go off too while the user walks to the coin
            foreach (var landmark in _spawnedCustomIconMarkersList)
                if (landmark != null) landmark.gameObject.SetActive(false);
        }

        /// <summary>
        /// After tracking ends (arrive / stop): show all remaining map treasures again.
        /// </summary>
        public void ClearTreasureFocusAfterNavigation()
        {
            for (int i = _spawnedTreasureIcons.Count - 1; i >= 0; i--)
            {
                var icon = _spawnedTreasureIcons[i];
                if (icon == null)
                {
                    _spawnedTreasureIcons.RemoveAt(i);
                    continue;
                }

                if (!icon.gameObject.activeSelf)
                    icon.gameObject.SetActive(true);
            }

            foreach (var marker in _businessMarkers)
                if (marker != null && !marker.gameObject.activeSelf) marker.gameObject.SetActive(true);

            // landmarks come back with the coins
            foreach (var landmark in _spawnedCustomIconMarkersList)
                if (landmark != null && !landmark.gameObject.activeSelf) landmark.gameObject.SetActive(true);
        }

        /// <summary>
        /// Leaderboard list should open scrolled to the top (first / #1 entry).
        /// </summary>
        public async void ResetLeaderboardScrollToTop()
        {
            if (LeaderboardParent == null) return;

            LeaderboardManager.PinListToTop(LeaderboardParent); // first player at the top, not in the middle

            var scroll = LeaderboardParent.GetComponentInParent<ScrollRect>();
            if (scroll == null) return;

            // Wait for layout rebuild after spawning rows
            await UniTask.Yield();
            Canvas.ForceUpdateCanvases();

            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;

            await UniTask.Yield();
            Canvas.ForceUpdateCanvases();

            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
        }

        /// <summary>
        /// Called when GPS navigation reaches the treasure (~20m).
        /// Scans/claims treasure → coin animation → AfterClaim (Add to Pouch / Redeem Now).
        /// </summary>
        public async void HandleTreasureArrival(TreasureInfo info)
        {
            if (info == null) return;

            if (_treasureHuntInfoUI != null)
                _treasureHuntInfoUI.DisableScreen();

            var loadingUI = _loadingUI;
            var confirmUI = _confirmUI;

            loadingUI.SetUI_Loading("Scanning the treasure...", true);

            // Cooldown check (same as map test-scan)
            var lastScanned = await SocialLoginManager.Instance.GetLatestScanTime(info.TreasureID);
            if (lastScanned != null)
            {
                DateTimeOffset nextAvailable = lastScanned.Value.AddHours(info.TreasureFrequency);
                var remaining = nextAvailable - DateTimeOffset.UtcNow;

                if (remaining > TimeSpan.Zero)
                {
                    int hours = (int)remaining.TotalHours;
                    int minutes = remaining.Minutes;
                    loadingUI.SetUI_Loading("", false);
                    confirmUI.SetUI_Confirm(null,
                        $"This treasure is scanned by somebody else, will be available in {hours}h, {minutes}m",
                        true);
                    return;
                }
            }

            var scanResult = await SocialLoginManager.Instance.ScanTreasure(info.TreasureID);
            loadingUI.SetUI_Loading("", false);

            switch (scanResult)
            {
                case ScanResult.AlreadyScanned:
                    TurnOffTreasureForCurrentUser(info);
                    confirmUI.SetUI_Confirm(null, "This is already scanned...", true);
                    return;

                case ScanResult.Failed:
                    confirmUI.SetUI_Confirm(null, "Couldn't scan, try again in a few minutes...", true);
                    return;

                case ScanResult.Success:
                    TurnOffTreasureForCurrentUser(info);
                    break;

                default:
                    return;
            }

            OnTreasureScanned?.Invoke(info);

            // Coin / reward animation (previous flow)
            await CitySimulatorManager.Instance.PlayTreasureReward();

            if (_whiteScreenAnim != null)
            {
                _whiteScreenAnim.CrossFade("Appear", .1f);
                await UniTask.WaitForSeconds(0.5f);
                _whiteScreenAnim.CrossFade("Disappear", .1f);
            }

            // Put claim into wallet UI, then show Add to Pouch / Redeem Now
            await RefreshWalletScrath();

            _afterClaimUI.SetUI_AfterClaim(
                info,
                async () =>
                {
                    // Add to Pouch
                    await RefreshWalletScrath();
                    _afterClaimUI.DisableScreen();
                    if (QRScanner.Instance != null)
                        QRScanner.Instance.OnClickPouchBtn();
                },
                () =>
                {
                    // Redeem Now — same flow as wallet redeem
                    _afterClaimUI.DisableScreen();
                    RedeemTreasureFromPopup(info).Forget();
                },
                true);
        }

        /// <summary>
        /// Same redeem flow used by wallet/pouch and AfterClaim "Redeem Now".
        /// Direct redeem is testing-only — camera QR scan redeems instead.
        /// </summary>
        private async UniTask RedeemTreasureFromPopup(TreasureInfo info)
        {
            if (info == null) return;

            /*
            if (_yesNoOptionUI == null)
            {
                Debug.LogError("RedeemTreasureFromPopup: Yes/No UI missing");
                return;
            }

            _loadingUI.SetUI_Loading("Redeeming...", true);

            _yesNoOptionUI.SetUI_Confirm(async isConfirmed =>
            {
                if (!isConfirmed)
                {
                    _loadingUI.SetUI_Loading("", false);
                    return;
                }

                var result = await SocialLoginManager.Instance.RedeemTreasure(info.TreasureID);
                _loadingUI.SetUI_Loading("", false);

                switch (result)
                {
                    case RedeemedResult.Success:
                        await CitySimulatorManager.Instance.PlayTreasureReward();
                        OnTreasureRedeemed?.Invoke(info);
                        await RefreshWalletScrath();
                        _confirmUI.SetUI_Confirm(null, "Redeemed successfully...", true);
                        break;

                    case RedeemedResult.AlreadyRedeemed:
                        _loadingUI.SetUI_Loading("Already redeemed", true);
                        await UniTask.WaitForSeconds(2f);
                        _loadingUI.SetUI_Loading("", false);
                        break;

                    case RedeemedResult.NotScanned:
                        _loadingUI.SetUI_Loading("Scan first!", true);
                        await UniTask.WaitForSeconds(2f);
                        _loadingUI.SetUI_Loading("", false);
                        break;

                    case RedeemedResult.Failed:
                        _loadingUI.SetUI_Loading("Something went wrong", true);
                        await UniTask.WaitForSeconds(2f);
                        _loadingUI.SetUI_Loading("", false);
                        break;
                }
            }, $"Make sure you're at {info.TreasureName} before you redeem...", true);
            */

            if (QRScanner.Instance != null)
                QRScanner.Instance.StartRedeemScan(info);
            await UniTask.Yield();
        }

        /// <summary>"Start Tracking": the user walks to the landmark (camera follows, steps + distance counted).
        /// At the landmark a popup asks to scan its QR.</summary>
        void OnClickStartLandmarkTracking(CustomIconInfo landmark)
        {
            HistoricLandmarks.StartTrailTo(landmark);
        }

        public async Task RefreshWalletScrath()
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var user = client.Auth.CurrentUser;

            if (user == null) return;

            // 🔥 fetch claims
            var claims = await SocialLoginManager.Instance.GetUserClaims(user.Id);

            // 🔥 fetch ALL treasures
            var treasures = await SocialLoginManager.Instance.GetAllTreasures();

            // 🔥 clear UI
            for (int i = 0; i < _spawnedTreasureWalletList.Count; i++)
            {
                if (_spawnedTreasureWalletList[i] != null)
                    Destroy(_spawnedTreasureWalletList[i].gameObject);
            }

            _spawnedTreasureWalletList.Clear();

            // 🔥 merge + create UI
            foreach (var claim in claims)
            {
                var treasure = treasures.FirstOrDefault(t => t.uuid == claim.treasure_id);
                if (treasure == null) continue;

                var info = new TreasureInfo
                {
                    TreasureID = treasure.uuid,
                    BusinessUUID = treasure.business_id,

                    TreasureName = treasure.treasure_name,
                    TreasureDescription = treasure.treasure_description,
                    TreasureImageIndex = treasure.image_index,

                    TreasureDiscount = treasure.treasure_discount,
                    TreasureFrequency = treasure.treasure_frequency,

                    Address = treasure.address,
                    // some saved coins have lat/lon swapped -> fix here so the tracking route works
                    Latitude = System.Math.Abs(treasure.latitude) > 90 ? treasure.longitude : treasure.latitude,
                    Longitude = System.Math.Abs(treasure.latitude) > 90 ? treasure.latitude : treasure.longitude,

                    // Business can activate/deactivate treasures
                    TreasureStatus = treasure.treasure_status,

                    // 🔥 state comes from claim
                    IsLocked = claim.claim_type == 0,
                    LockedDateAndTime = claim.scanned_at.HasValue ? claim.scanned_at.Value.ToString("o") : ""
                };

                // we need to make sure if it's already redeemed then we don't need to show it in the UI
                if (claim.claim_type == 0) CreateWalletItem(info, claim.claim_type);

                Debug.Log("Edr  sy data ja ra ha");
            }

            // scanned historic landmarks also live in the pouch
            var landmarkScans = await HistoricLandmarks.GetMyScans();
            foreach (var scan in landmarkScans)
            {
                var landmark = HistoricLandmarks.FindLandmark(scan.landmark_id);
                string landmarkName = landmark != null
                    ? HistoricLandmarks.GetLandmarkName(landmark)
                    : (string.IsNullOrWhiteSpace(scan.landmark_name) ? "Historic landmark" : scan.landmark_name);

                Texture2D picture = null;
                if (landmark != null && !string.IsNullOrEmpty(landmark.ImageIndex))
                    Gameplay.CustomIconsTexturesDictionary.TryGetValue(landmark.ImageIndex, out picture);

                var item = Instantiate(_treasureWalletPrefabUI, _treasureWalletParent);
                item.gameObject.SetActive(true);
                var itemRt = item.transform as RectTransform;
                if (itemRt != null)
                {
                    itemRt.anchorMin = new Vector2(0f, 1f);
                    itemRt.anchorMax = new Vector2(0f, 1f);
                    itemRt.pivot = new Vector2(0.5f, 0.5f);
                    itemRt.sizeDelta = new Vector2(864f, 229f);
                    itemRt.localScale = Vector3.one;
                }
                item.SetUI_Landmark(landmarkName, landmark?.Address, picture, scan.scanned_at);
                _spawnedTreasureWalletList.Add(item);
            }

            UpdatePouchEmptyState();
        }

        public void UpdatePouchEmptyState()
        {
            bool hasItems = false;
            for (int i = 0; i < _spawnedTreasureWalletList.Count; i++)
            {
                if (_spawnedTreasureWalletList[i] != null)
                {
                    hasItems = true;
                    break;
                }
            }

            if (_pouchItemImage != null)
                _pouchItemImage.SetActive(hasItems);
            if (_pouchEmptyImage != null)
                _pouchEmptyImage.SetActive(!hasItems);
        }

        void ClosePouchLikeBack()
        {
            if (QRScanner.Instance != null && QRScanner.Instance.PouchScaleUI != null)
                QRScanner.Instance.PouchScaleUI.StopScaling();
        }

        public void OnPouchOpened()
        {
            if (ListViewBtn == null)
                return;

            if (!_pouchHidingListView)
                _listViewWasOnBeforePouch = ListViewBtn.gameObject.activeSelf;

            _pouchHidingListView = true;
            ListViewBtn.gameObject.SetActive(false);
        }

        public void OnPouchClosed()
        {
            if (ListViewBtn == null)
                return;

            if (!_pouchHidingListView)
                return;

            _pouchHidingListView = false;
            if (_listViewWasOnBeforePouch)
                ListViewBtn.gameObject.SetActive(true);
        }


        void CreateWalletItem(TreasureInfo info, int claimType)
        {
            var newWalletItem = Instantiate(_treasureWalletPrefabUI, _treasureWalletParent);
            newWalletItem.gameObject.SetActive(true);

            var rt = newWalletItem.transform as RectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 1f);
                rt.anchorMax = new Vector2(0f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(864f, 229f);
                rt.localScale = Vector3.one;
            }

            newWalletItem.SetUI_TreasureWallet(info);

            _spawnedTreasureWalletList.Add(newWalletItem);

            newWalletItem.OnClick_RedeemBtnEvent.RemoveAllListeners();
            newWalletItem.OnClick_RedeemBtnEvent.AddListener(async (clickedInfo) =>
            {
                if (clickedInfo == null || !clickedInfo.TreasureStatus)
                {
                    _loadingUI.SetUI_Loading("This treasure is inactive...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    _loadingUI.SetUI_Loading("", false);
                    return;
                }

                /*
                _loadingUI.SetUI_Loading("Redeeming...", true);


                _yesNoOptionUI.SetUI_Confirm(async isConfirmed =>
                {
                    if (!isConfirmed)
                    {
                        _loadingUI.SetUI_Loading("", false);
                        return;
                    }


                    // real implementation
                    var result = await SocialLoginManager.Instance.RedeemTreasure(clickedInfo.TreasureID);

                    _loadingUI.SetUI_Loading("", false);

                    switch (result)
                    {
                        case RedeemedResult.Success:
                            // Coin anim first, then refresh wallet (refresh already removes redeemed item)
                            await CitySimulatorManager.Instance.PlayTreasureReward();
                            OnTreasureRedeemed?.Invoke(clickedInfo);
                            await RefreshWalletScrath();
                            _confirmUI.SetUI_Confirm(null, "Redeemed successfully...", true);
                            break;

                        case RedeemedResult.AlreadyRedeemed:
                            _loadingUI.SetUI_Loading("Already redeemed", true);
                            await UniTask.WaitForSeconds(2f);
                            _loadingUI.SetUI_Loading("", false);
                            break;

                        case RedeemedResult.NotScanned:
                            _loadingUI.SetUI_Loading("Scan first!", true);
                            await UniTask.WaitForSeconds(2f);
                            _loadingUI.SetUI_Loading("", false);
                            break;

                        case RedeemedResult.Failed:
                            _loadingUI.SetUI_Loading("Something went wrong", true);
                            await UniTask.WaitForSeconds(2f);
                            _loadingUI.SetUI_Loading("", false);
                            break;
                    }


                }, $"Make sure you're at {clickedInfo.TreasureName} before you redeem...", true);
                */

                RedeemTreasureFromPopup(clickedInfo).Forget();



            });
        }

        /// <summary>
        /// Sets the popUp duck notification set by admin from the backend
        /// </summary>
        async void SetNotificationPopupContent()
        {

            var activeNotificationData = Gameplay.CurrentNotificationData;

            if (activeNotificationData == null) return;

            // now this is the notification that we have to use
            int index = 0;
            while (true)
            {
                // when the scene is launched there's a 10 seconds delay
                if (index == 0)
                {
                    await UniTask.WaitForSeconds(20.0f);
                    _notificatinPopupUI.SetUI_NotificationPopup(activeNotificationData, true);
                    await _notificatinPopupUI.DisableScreen(UnityEngine.Random.Range(3.5f, 5.5f));
                    index++;
                }

                // now use frequency
                await UniTask.WaitForSeconds(activeNotificationData.Frequency);
                _notificatinPopupUI.SetUI_NotificationPopup(activeNotificationData, true);
                await _notificatinPopupUI.DisableScreen(UnityEngine.Random.Range(3.5f, 5.5f));
                index++;


                if (index >= 100)
                {
                    // enough
                    break;
                }
            }
        }

        async void SetCustomIconContent()
        {
            // fetch all the custom icons and then disperse them on the map

            Debug.Log($"Loading custom icons test, 1");

            var customIconModelsList = Gameplay.CustomIconInfoDataList;

            foreach (var model in customIconModelsList)
            {
                var customIconData = model;

                Debug.Log($"Loading custom icons test, 2");

                // skip icons whose data or texture is missing (failed download), otherwise SetImage throws and leaves an invisible marker
                if (customIconData == null || string.IsNullOrEmpty(customIconData.ImageIndex)) continue;
                if (!Gameplay.CustomIconsTexturesDictionary.TryGetValue(customIconData.ImageIndex, out var texture2D) || texture2D == null) continue;

                // spawn the marker on the world map
                var newIconOnMap = Instantiate(_customIconMarkerPrefab);
                newIconOnMap.SetCustomIconMarker(customIconData);

                // get the texture as well
                newIconOnMap.SetImage(texture2D);

                // set the position from the AddressToMapManager
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(customIconData.Address);
                // Option 2 - skip if null
                if (position.HasValue)
                    newIconOnMap.transform.position = position.Value;

                _spawnedCustomIconMarkersList.Add(newIconOnMap);

                // historic landmark: not tracking yet -> scan to start; already tracking -> go to the next one
                // (the marker opens its own popup, so the button is added to that popup)
                newIconOnMap.OnDetailShown = (info, detailUI) =>
                {
                    // only the name before scanning; description comes after the QR scan
                    detailUI.ShowNameOnly(HistoricLandmarks.GetLandmarkName(info));
                    detailUI.SetAction("Start Tracking", () =>
                    {
                        detailUI.OnClickClose();
                        OnClickStartLandmarkTracking(info);
                    });
                };

                // bind the click event
                newIconOnMap.OnCustomIconClick.AddListener((info) =>
                {
                    // here we need to show the big details as well
                    _customIconMarkerDetaulUI.SetUI_CustomIcoMarkerDetail(info, true);

                    _customIconMarkerDetaulUI.ShowNameOnly(HistoricLandmarks.GetLandmarkName(info));
                    _customIconMarkerDetaulUI.SetAction("Start Tracking", () =>
                    {
                        _customIconMarkerDetaulUI.OnClickClose();
                        OnClickStartLandmarkTracking(info);
                    });
                });
            }

            Debug.Log($"Loading custom icons test, 3");

        }

        async void SetBroadcastingContent()
        {
            _broadcastPopupInfoList = Gameplay.BroadcastPopupDataList;
            _broadcastingTexturesDictionary = Gameplay.BroadcastingTexturesDictionary;

            // nothing to broadcast, otherwise the while loop below never awaits/increments and freezes the main thread
            if (_broadcastPopupInfoList == null || _broadcastPopupInfoList.Count == 0)
                return;

            int maxTimes = 124;
            int index = 0;

            while (index < maxTimes)
            {
               // Debug.Log($"Setting the broadcast, index is {index}");

                foreach (var info in _broadcastPopupInfoList)
                {
                    _mapAeroplane.SetUI_MapAeroplane(info, false);
                    await UniTask.WaitForSeconds(1f);
                    _mapAeroplane.SetUI_MapAeroplane(info, true);

                    // get the relative texture and apply it as well
                    var relativeTexture = _broadcastingTexturesDictionary.Where(pair => pair.Key == info.ImageIndex)
                        ?.FirstOrDefault();
                    _mapAeroplane.SetUI_DynamicImg(relativeTexture.Value.Value);

                    await UniTask.WaitForSeconds(3.5f);
                    await UniTask.WaitForSeconds(info.BroadcastPopupFrequency);
                    index++;
                }
            }
        }


        /// <summary>
        /// This is called when the profile view from the map is opened up and we need to show all the content in it. LoadProfileContent
        /// </summary>
        public async Task LoadShopContent()
        {
            // // make sure this is a user and not a business user
            // if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
            // {
            //     _confirmUI.SetUI_Confirm(isConfirmed => { }, "Switch to user to make customization purchases...", true);
            //     return;
            // }

            foreach (var shopItem in _spawnedShopItems) Destroy(shopItem.gameObject);
            _spawnedShopItems.Clear();

            var duckSOCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();

            // One important note is to make three rows for each category, so user finds it easier to manager purchasings and wandering through them

            _loadingUI.SetUI_Loading("Loading content...", true);

            // get the username as well
            string username =
                SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth
                    .CurrentUser.Email);
            _profileUsernameText.text = username;

            var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            // now we need a UI prefab for this...
            if (purchaseInfoList != null && purchaseInfoList.Count > 0)
            {
                foreach (var duckWear in duckSOCollection.DuckWears)
                {
                    // selecting appropriate parent type for the shop item to spawn into
                    Transform parentToSelect = null;
                    if (duckWear.WearType == DuckWearType.headWear) parentToSelect = _shopItemParentHeadWear;
                    else if (duckWear.WearType == DuckWearType.faceWear) parentToSelect = _shopItemParentFaceWear;
                    else parentToSelect = _shopItemParentBottomWear;

                    var newShopItem = Instantiate(_shopItemUIPrefab, parentToSelect);
                    await newShopItem.SetUI_ShopItem(duckWear, purchaseInfoList);

                    _spawnedShopItems.Add(newShopItem);
                }

                _loadingUI.SetUI_Loading("", false);

                //Debug.Log($"In the end total shopItems")

                // after spawning all the shop items, load the ones that are being applied for the user
                foreach (var shopItem in _spawnedShopItems)
                {
                    // check if unlocked
                    if (shopItem.IsLocked) continue;

                    // check if also applied as well
                    var existingItem = purchaseInfoList.FirstOrDefault(item =>
                        item.ProductID == shopItem.DuckWear.ProductID && item.IsCurrentlyApplied == true);
                    if (existingItem == null) continue;

                    _shopProfileUI.SetUI_ShopProfile(shopItem);
                }


                _loadingUI.SetUI_Loading("", false);
            }
            else
            {
                _loadingUI.SetUI_Loading("No data found for the shop...", true);
                await UniTask.WaitForSeconds(1.5f);
                _loadingUI.SetUI_Loading("", false);
            }

            // now once the data is populated, load the data from the backend to check which one is applied and one should be price/locked
            // _loadingUI.SetUI_Loading("Loading content...", true);
            // var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            // if (purchaseInfoList == null || purchaseInfoList.Count == 0)
            // {
            //     _loadingUI.SetUI_Loading("Couldn't load your saved content...", true);
            //     await UniTask.WaitForSeconds(1.5f);
            //     _loadingUI.SetUI_Loading("", false);
            //     return;
            // }

            // else
            // {
            //     // now check the which one are purchased and then reset them again
            // }
        }


        /// <summary>
        /// A copy function which exists as long as the game not bundles for the play console
        /// </summary>
        public async Task LoadShopContentOffline()
        {
            // // make sure this is a user and not a business user
            // if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
            // {
            //     _confirmUI.SetUI_Confirm(isConfirmed => { }, "Switch to user to make customization purchases...", true);
            //     return;
            // }

            Camera.main.GetComponent<MapCamera2>().enabled = false;
            string username =
                SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth
                    .CurrentUser.Email);
            _profileUsernameText.text = username;

            foreach (var shopItem in _spawnedShopItems) Destroy(shopItem.gameObject);
            _spawnedShopItems.Clear();

            var duckSOCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();

            // One important note is to make three rows for each category, so user finds it easier to manager purchasings and wandering through them

            _loadingUI.SetUI_Loading("Loading content...", true);

            // get the username as well
            // string username = SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
            // _profileUsernameText.text = username;

            // var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            // now we need a UI prefab for this...

            foreach (var duckWear in duckSOCollection.DuckWears)
            {
                // selecting appropriate parent type for the shop item to spawn into
                Transform parentToSelect = null;
                if (duckWear.WearType == DuckWearType.headWear) parentToSelect = _shopItemParentHeadWear;
                else if (duckWear.WearType == DuckWearType.faceWear) parentToSelect = _shopItemParentFaceWear;
                else parentToSelect = _shopItemParentBottomWear;

                var newShopItem = Instantiate(_shopItemUIPrefab, parentToSelect);
                await newShopItem.SetUI_ShopItemOffline(duckWear);

                _spawnedShopItems.Add(newShopItem);
            }

            _loadingUI.SetUI_Loading("", false);

            //Debug.Log($"In the end total shopItems")

            // after spawning all the shop items, load the ones that are being applied for the user
            // foreach (var shopItem in _spawnedShopItems)
            // {
            //     // check if unlocked
            //     if (shopItem.IsLocked) continue;

            //     // check if also applied as well
            //     var existingItem = purchaseInfoList.FirstOrDefault(item => item.ProductID == shopItem.DuckWear.ProductID && item.IsCurrentlyApplied == true);
            //     if (existingItem == null) continue;

            //     _shopProfileUI.SetUI_ShopProfile(shopItem);

            // }

            // now apply so we have by default some applied sprites
            var duckWearSOCollection = CitySimulatorManager.Instance.GetDuckWearSOCollection();

            bool faceIn = false;
            bool headIn = false;
            bool bottomInfo = false;

            foreach (var duckWearSO in duckWearSOCollection.GetAllDuckWearSO())
            {
                if (duckWearSO.WearType == DuckWearType.faceWear && faceIn == false)
                {
                    GetShopProfileIU.FaceWearImg.sprite = duckWearSO.ProductSprite;
                }

                else if (duckWearSO.WearType == DuckWearType.headWear && headIn == false)
                {
                    GetShopProfileIU.HeadWearImg.sprite = duckWearSO.ProductSprite;
                }

                else if (duckWearSO.WearType == DuckWearType.bottomWear && bottomInfo == false)
                {
                    GetShopProfileIU.BottomWearImg.sprite = duckWearSO.ProductSprite;
                }
            }


            _loadingUI.SetUI_Loading("", false);


            // now once the data is populated, load the data from the backend to check which one is applied and one should be price/locked
            // _loadingUI.SetUI_Loading("Loading content...", true);
            // var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            // if (purchaseInfoList == null || purchaseInfoList.Count == 0)
            // {
            //     _loadingUI.SetUI_Loading("Couldn't load your saved content...", true);
            //     await UniTask.WaitForSeconds(1.5f);
            //     _loadingUI.SetUI_Loading("", false);
            //     return;
            // }

            // else
            // {
            //     // now check the which one are purchased and then reset them again
            // }
        }


        private async void HandlePurchaseSuccessful(IAPInfo info)
        {
            Debug.Log($"Purchase successful");
            // save this product in the backend
            var purchaseInfoList = await SocialLoginManager.Instance.FetchUserPurchasings();

            if (purchaseInfoList == null || purchaseInfoList.Count == 0)
            {
                // _loadingUI.SetUI_Loading($"There was some error purchasing the order, try again in a few minutes...", true);
                // await UniTask.WaitForSeconds(1.5f);
                // _loadingUI.SetUI_Loading("", false);
                // _confirmUI.SetUI_Confirm(isConirmed => { }, "", false);  // in case the confirm UI was on/enabled
                // return;

                var currentUserModel =
                    await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth
                        .CurrentUser.Email);
                PurchaseInfo newPurchaseInfo = new PurchaseInfo
                {
                    ProductID = info.ProductID,
                    ProductName = info.ProductName,
                    WearType = CitySimulatorManager.Instance.GetDuckWearSOCollection()
                        .GetDuckWearBasedOnProductID(info.ProductID).WearType.ToSafeString()
                };
                List<PurchaseInfo> firstTimeList = new List<PurchaseInfo>();
                firstTimeList.Clear();
                firstTimeList.Add(newPurchaseInfo);

                Debug.Log($"current model status {currentUserModel == null}");
                currentUserModel.purchaseInfo = JsonHelper.FromJsonList<PurchaseInfo>(firstTimeList);

                var isPurchasingUpdated =
                    await SocialLoginManager.Instance.UpdateUserPurchasing(currentUserModel, false);

                if (isPurchasingUpdated)
                {
                    _loadingUI.SetUI_Loading("", false);
                    _confirmUI.SetUI_Confirm(isConfirmed => { }, "", false);

                    await LoadShopContent();

                    return;
                }
                else
                {
                    _loadingUI.SetUI_Loading($"Coudn't update the purchasing, try again in a few minutes...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    _loadingUI.SetUI_Loading("", false);
                    _confirmUI.SetUI_Confirm(isConirmed => { }, "", false); // in case the confirm UI was on/enabled
                    return;
                }


                return;
            }

            else
            {
                // check if it already exists
                Debug.Log($"Going down the purchase path");


                // simply add this purchasing up in the purchase info list
                PurchaseInfo newPurchaseInfo = new PurchaseInfo
                {
                    IsCurrentlyApplied = false,
                    ProductID = info.ProductID,
                    ProductName = info.ProductName,
                    WearType = CitySimulatorManager.Instance.GetDuckWearSOCollection()
                        .GetDuckWearBasedOnProductID(info.ProductID).WearType.ToString()
                };

                purchaseInfoList.Add(newPurchaseInfo);

                // save it back to the backend
                var purchaseInfoListString = JsonHelper.FromJsonList<PurchaseInfo>(purchaseInfoList);

                // get the user model
                var userModel =
                    await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth
                        .CurrentUser.Email);

                userModel.purchaseInfo = purchaseInfoListString;

                // upload it back
                var isUpdated = await SocialLoginManager.Instance.UpdateUserPurchasing(userModel, false);


                _loadingUI.SetUI_Loading("Purchase successful...", true);
                await LoadShopContent();
                //await UniTask.WaitForSeconds(1.5f);
                _loadingUI.SetUI_Loading("", false);


                // OLD CODE

                // var existingInfo = purchaseInfoList.FirstOrDefault(purchase => purchase.ProductID == info.ProductID);
                // if (existingInfo == null)
                // {
                //     // we need to save this to the backend
                //     PurchaseInfo newPurchaseInfo = new PurchaseInfo
                //     {
                //         ProductID = info.ProductID,
                //         ProductName = info.ProductName,
                //     };
                //     purchaseInfoList.Add(newPurchaseInfo);

                //     // now save it back to the backend with updated information
                //     var currentUserModel = await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
                //     currentUserModel.purchaseInfo = JsonHelper.FromJsonList<PurchaseInfo>(purchaseInfoList);
                //     var isPurchasingUpdated = await SocialLoginManager.Instance.UpdateUserPurchasing(currentUserModel, false);

                //     if (isPurchasingUpdated)
                //     {
                //         _loadingUI.SetUI_Loading("", false);
                //         _confirmUI.SetUI_Confirm(isConfirmed => { }, "", false);

                //         await LoadShopContent();

                //         return;
                //     }
                //     else
                //     {
                //         _loadingUI.SetUI_Loading($"Coudn't update the purchasing, try again in a few minutes...", true);
                //         await UniTask.WaitForSeconds(1.5f);
                //         _loadingUI.SetUI_Loading("", false);
                //         _confirmUI.SetUI_Confirm(isConirmed => { }, "", false);  // in case the confirm UI was on/enabled
                //         return;
                //     }
                // }
                // else
                // {
                //     // it already exists
                //     _loadingUI.SetUI_Loading($"You have already purchased this item...", true);
                //     await UniTask.WaitForSeconds(1.5f);
                //     _loadingUI.SetUI_Loading("", false);
                //     _confirmUI.SetUI_Confirm(isConirmed => { }, "", false);  // in case the confirm UI was on/enabled
                //     return;
                // }
            }
        }

        private async void HandlePurchaseFailed(IAPInfo info)
        {
            Debug.LogError($"Purchase failed, {info.Message}");
        }


        public void OnNavItemClicked(ShopImageOnMap clicked)
        {
            // Case 1: Clicked the same shop again → deactivate it
            if (_currentActiveShopOnMap == clicked)
            {
                _currentActiveShopOnMap.ScaleUI.StopScaling();
                _currentActiveShopOnMap = null;
                return;
            }

            // Case 2: Clicked a different shop → deactivate previous and activate new one
            if (_currentActiveShopOnMap != null)
                _currentActiveShopOnMap.ScaleUI.StopScaling();

            _currentActiveShopOnMap = clicked;
            _currentActiveShopOnMap.ScaleUI.StartScaling();
        }

        // using the Input field for search
        public void OnSearchShopName(string searchedString)
        {
            if (searchedString == "") return;
            _currentlySearchedShopName = searchedString;
            CancelInvoke(nameof(DoShopSearch));
            Invoke(nameof(DoShopSearch), 1.0f);
        }

        private void DoShopSearch()
        {
            CitySimulatorManager.Instance.SearchThisShopOnMap(_currentlySearchedShopName);
        }


        [ContextMenu("Fetch business models")]
        private async void OnClickListView()
        {
            Debug.LogError("Fetching business models...");
            foreach (var listViewItem in _spawnedListViewItems) Destroy(listViewItem.gameObject);
            _spawnedListViewItems.Clear();

            // initiate the loading
            _loadingUI.SetUI_Loading("Fetching businesses in Florida...", true);

            // fetch the business models, fetch all for right now since it's the dummy data
            var listOfBusinessModels = await SocialLoginManager.Instance.FetchAllBusinessUsers();
            await UniTask.WaitForSeconds(1.0f);
            //_loadingUI.SetUI_Loading("", false);

            if (listOfBusinessModels != null)
            {
                // make sure the camera drag is disable 
                Camera.main.GetComponent<MapCamera2>().enabled = false;

                ListViewBtn.gameObject.SetActive(false);
                MapViewBtn.gameObject.SetActive(true);
                _loadingUI.SetUI_Loading("", false);

                // open the list view panel and then populate the list view items
                var scaleUI = ListViewPanel.GetComponent<UI_Scale>();

                scaleUI.StartScaling();

                foreach (var model in listOfBusinessModels)
                {
                    var newListViewItem = Instantiate(ListViewItemUIPrefab, ListViewItemParent.transform);
                    newListViewItem.SetUI_ListViewItem(model);

                    _spawnedListViewItems.Add(newListViewItem);
                }

                var listScroll = ListViewItemParent.GetComponentInParent<ScrollRect>();
                await UniTask.Yield();
                Canvas.ForceUpdateCanvases();
                if (listScroll != null)
                    listScroll.verticalNormalizedPosition = 1f;

                await UniTask.Yield();
                Canvas.ForceUpdateCanvases();
                if (listScroll != null)
                    listScroll.verticalNormalizedPosition = 1f;
            }
            else
            {
                _loadingUI.SetUI_Loading("Something went wrong while loading business, try again in a few minutes",
                    true);
                await UniTask.WaitForSeconds(UnityEngine.Random.Range(2f, 4f));
                _loadingUI.SetUI_Loading("", false);
            }
        }

        private async void OnClickMapView()
        {
            // just shut down the list view panel and get back to default map
            Debug.LogError("Closing business models...");

            var scaleUI = ListViewPanel.GetComponent<UI_Scale>();
            scaleUI.StopScaling();
            MapViewBtn.gameObject.SetActive(false);

            Camera.main.GetComponent<MapCamera2>().enabled = true;

            float delay = scaleUI != null ? scaleUI.duration : 0.5f;
            await UniTask.WaitForSeconds(delay);
            if (ListViewBtn != null)
                ListViewBtn.gameObject.SetActive(true);
        }


        void OnDisable()
        {
            UnSubscribe();
        }

        void OnDestroy()
        {
            UnSubscribe();
        }

        public async UniTask RefreshMarkTrail()
        {
            for (int i = 0; i < _spawnedMarkTrailItems.Count; i++)
            {
                if (_spawnedMarkTrailItems[i] != null)
                    Destroy(_spawnedMarkTrailItems[i].gameObject);
            }
            _spawnedMarkTrailItems.Clear();

            if (_markTrailItemPrefab == null || _markTrailItemParent == null)
                return;

            var user = SupabaseManager.Instance?.SupabaseClient?.Auth?.CurrentUser;
            if (user == null || Session.IsGuest)
                return;

            var claims = await SocialLoginManager.Instance.GetUserClaims(user.Id);
            if (claims == null || claims.Count == 0)
                return;

            var trips = new List<TreasureClaimModel>();
            for (int i = 0; i < claims.Count; i++)
            {
                var claim = claims[i];
                if (claim != null && claim.claim_type == 0)
                    trips.Add(claim);
            }

            trips.Sort((a, b) =>
            {
                var aTime = a.scanned_at ?? DateTimeOffset.MinValue;
                var bTime = b.scanned_at ?? DateTimeOffset.MinValue;
                return bTime.CompareTo(aTime);
            });

            for (int i = 0; i < trips.Count; i++)
            {
                var item = Instantiate(_markTrailItemPrefab, _markTrailItemParent);
                item.SetMarkTrailItem(trips[i].distance_covered, trips[i].scanned_at);
                _spawnedMarkTrailItems.Add(item);
            }
        }

        void UnSubscribe()
        {
            if (AbstractMap.Instance != null)
            {
                AbstractMap.Instance.OnTilesStarting -= OnTilesStarting;
                AbstractMap.Instance.OnInitialized -= OnMapInitialized;
                AbstractMap.Instance.OnTileFinished -= OnTileFinished;
            }

            if (_boundMapVisualizer != null)
            {
                _boundMapVisualizer.OnMapVisualizerStateChanged -= OnMapVisualizerStateChanged;
                _boundMapVisualizer = null;
            }

            if (IAPManager.Instance != null)
            {
                IAPManager.Instance.OnPurchaseFailed -= HandlePurchaseFailed;
                IAPManager.Instance.OnPurchaseSuccessful -= HandlePurchaseSuccessful;
            }
        }
    }
}