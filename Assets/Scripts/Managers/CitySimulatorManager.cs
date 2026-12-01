using System;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Triggers;
using DashingDuck.Business;
using DashingDuck.Enums;
using DashingDuck.Scriptables;
using Mapbox.Utils;
using UnityEngine;

namespace DashingDuck
{
    public class CitySimulatorManager : MonoBehaviour
    {
        public static CitySimulatorManager Instance;
        [SerializeField] private MapCamera _mapCamera;
        public MapCamera GetMapCamera() => _mapCamera;
        [SerializeField] ShopInfoOnMap[] _shopsAvailableOnMap;
        public ShopIconSOCollection CurrentShopIconCollection;

        public ShopMarker ShopMarkerPrefab;
        [SerializeField] private List<ShopMarker> _spawnedShopMarkerList = new List<ShopMarker>();

        [Tooltip("ON = spawn BusinessUsers shop markers on the map. OFF = hide them.")]
        [SerializeField] private bool spawnShopMarkers = false;

        [SerializeField] private DuckWearSOCollection _duckWearSoCollection;

        public DuckWearSOCollection GetDuckWearSOCollection() => _duckWearSoCollection;
        public Camera MainCamera;
        public Camera SecondayCamera;
        public DuckAvatar MainDuckAvatar;

        public ParticleSystem RewardEffect;

        public TreasureReward TreasureRew;
        public GameObject TresureRewParticle;

        [SerializeField] BusinessIconsSO _businessIconsSO;
        public BusinessIconsSO GetBusinessIconsSO() => _businessIconsSO;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            // don't leave a stale reference to the destroyed manager for the next map scene load
            if (Instance == this)
                Instance = null;
        }

        public async void SearchThisShopOnMap(string shopName)
        {
            var availableShopForThisName = _shopsAvailableOnMap.Where(shop =>
                    shop.GetShopInfo().ShopName == shopName || shop.GetShopInfo().ShopName.Contains(shopName))
                ?.FirstOrDefault();
            if (availableShopForThisName != null)
            {
                // we found the shop now move the camera to this location
                _mapCamera.MoveCameraToLocation(availableShopForThisName.GetShopInfo().CameraPoint);
            }

            await UniTask.WaitUntil(() => AddressToMapManager.Instance != null);
        }

        private async void Start()
        {
            // if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
            // {
            //     // we need to start the map from the business location
            //     InitiateShopsOnMap();
            // }
            _duckWearSoCollection.AssignIDs();
            if (spawnShopMarkers)
                InitiateShopsOnMap();

            await UniTask.WaitUntil(() => CitySimulatorUIManager.Instance != null);
            CitySimulatorUIManager.Instance.OnTreasureScanned.AddListener(HandleTreasureScanned);
            CitySimulatorUIManager.Instance.OnTreasureRedeemed.AddListener(HandleTreasureRedeemed);
        }



        [ContextMenu("Spawn Test Marker (St Augustine, Florida)")]
        public void SpawnTestMarker()
        {
            // St. Augustine, Florida (close to your current map center)
            Vector2d latLon = new Vector2d(29.892682, -81.314044);

            Vector3 worldPos = AddressToMapManager.Instance.GetMap().GeoToWorldPosition(latLon, true);
            Debug.Log($"🗺️ St. Augustine worldPos: {worldPos}");

            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marker.name = "Florida Marker";
            marker.transform.SetParent(AddressToMapManager.Instance.GetMap().transform);
            marker.transform.localScale = Vector3.one * 100f;  // a bit larger
            marker.transform.position = worldPos + Vector3.up * 200f;
        }


        // Treasure callbacks

        private async void HandleTreasureRedeemed(TreasureInfo info)
        {
            if (RewardEffect == null) return;
            RewardEffect.Play();
            await UniTask.WaitForSeconds(5.5f);
            if (RewardEffect != null)
                RewardEffect.Stop();
        }

        private async void HandleTreasureScanned(TreasureInfo info)
        {
            if (RewardEffect == null) return;
            RewardEffect.Play();
            await UniTask.WaitForSeconds(5.5f);
            if (RewardEffect != null)
                RewardEffect.Stop();
        }


        public async Task PlayTreasureReward()
        {
            if (TreasureRew == null) return;

            await UniTask.WaitForSeconds(1.5f);
            TreasureRew.PlayAnimation("Appear");

            if (TresureRewParticle)
                TresureRewParticle.SetActive(true);

            await UniTask.WaitForSeconds(2.0f);
            TreasureRew.PlayAnimation("Disappear");

            await UniTask.WaitForSeconds(1.5f);

            if (TresureRewParticle)
                TresureRewParticle.SetActive(false);
        }



        private async void InitiateShopsOnMap()
        {
            if (!spawnShopMarkers)
                return;

            await UniTask.WaitForSeconds(1.0f);
            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
            loadingUI.SetUI_Loading("Fetching data...", true);

            var allBusinessUsers = await SocialLoginManager.Instance.FetchAllBusinessUsers();

            foreach (var shopMarker in _spawnedShopMarkerList)
                Destroy(shopMarker.gameObject);
            _spawnedShopMarkerList.Clear();

            if (allBusinessUsers != null && allBusinessUsers.Count > 0)
            {
                // (Optional) decide on ONE focus (e.g., current user’s business)
                BusinessUserModel focus = allBusinessUsers.Find(b =>
                    b.email == SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

                // Kick off spawns (no map recenter per item)
                var tasks = new List<UniTask>();
                foreach (var bu in allBusinessUsers)
                    tasks.Add(SpawnShopAsync(bu));

                // Recenter ONCE after (or before) spawns if you want:
                if (focus != null)
                {
                    string fAddr = $"{focus.street}, {focus.city}, {focus.state}, USA";
                    var focusPos = await AddressToMapManager.Instance.FindAddressOnMapAsync(fAddr);
                    if (focusPos.HasValue)
                    {
                        // We only need the lat/lon to recenter, so convert back from world if needed:
                        //var latLon = CityMapUtils.WorldToLatLon(AddressToMapManager.Instance, focusPos.Value);
                        //AddressToMapManager.Instance.RecenterMap(latLon, 15f);
                    }
                }

                await UniTask.WhenAll(tasks);
                loadingUI.SetUI_Loading("", false);
            }
            else
            {
                loadingUI.SetUI_Loading("Couldn't fetch business data...", true);
                await UniTask.WaitForSeconds(2.0f);
                loadingUI.SetUI_Loading("", false);
            }
        }

        private async UniTask SpawnShopAsync(BusinessUserModel businessUser)
        {
            // ✅ Fix the address—this example must be "New York, New York", not California.
            string fullAddress = $"{businessUser.street}, {businessUser.city}, {businessUser.state}, USA";
            var shopPosition = await AddressToMapManager.Instance.FindAddressOnMapAsync(fullAddress);

            if (shopPosition.HasValue)
            {
                var newShopMarker = Instantiate(ShopMarkerPrefab, shopPosition.Value, Quaternion.identity);
                newShopMarker.SetUI_ShopMarker(businessUser);
                _spawnedShopMarkerList.Add(newShopMarker);
            }
        }


        private void OnShopLocationFound(Vector3 shopPosition)
        {
            // var newShopMarker = Instantiate(ShopMarkerPrefab, shopPosition, Quaternion.identity);
            // newShopMarker.SetUI_ShopMarker();
            // _spawnedShopMarkerList.Add(newShopMarker);
        }
    }
}