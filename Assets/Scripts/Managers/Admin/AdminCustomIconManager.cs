using System.Data;
using System.Text.Json;
using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using Mapbox.Utils;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class AdminCustomIconManager : MonoBehaviour
    {
        public static AdminCustomIconManager Instance;

        [SerializeField] private UI_AdminCustomIconView _adminCustomIconViewPrefab;

        [SerializeField] private CustomIconMarker _customIconMarkerPrefab;
        private List<CustomIconMarker> _spawnedCustomIconMarkersList = new List<CustomIconMarker>();
        [SerializeField] private UI_CustomIconMarkerDetail _customIconMarkerDetailUI;

        [SerializeField] private Button _goingBackFromWorldToMenuBtn;


        private bool _canTapOnCamera = false;

        private async void Awake()
        {
            Instance = this;

            await UniTask.WaitUntil(() => MapTapToPin.Instance != null);

            MapTapToPin.Instance.OnLocationPinned += HandleLocationPinned;
        }

        private void Start()
        {
            _goingBackFromWorldToMenuBtn.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            MapTapToPin.Instance.OnLocationPinned -= HandleLocationPinned;
        }

        #region Listeners

        /// <summary>
        /// Let's say the admin watns to see his icons but changes his mind to go back to the main menu, he/she can use this button
        /// </summary>
        public void OnClickBackFromCustomIconOnMap()
        {
            var canvasGroup = AdminUIManager.Instance.gameObject.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 1.0f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;

            _goingBackFromWorldToMenuBtn.gameObject.SetActive(false);
        }

        public async void OnClickViewWorldMapIcons()
        {
            foreach (var icon in _spawnedCustomIconMarkersList) Destroy(icon.gameObject);
            _spawnedCustomIconMarkersList.Clear();

            // load the content and the images well
            // fetch all the custom icons and then disperse them on the map
            var loadingUI = AdminUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Loading custom icons...", true);
            Debug.Log($"Loading custom icons test, 1");

            var customIconModelsList = await SocialLoginManager.Instance.FetchCustomIconModelData();
            if (customIconModelsList == null)
            {
                loadingUI.SetUI_Loading("", false);
                return;
            }

            var canvasGroup = AdminUIManager.Instance.gameObject.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0.0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;

            _goingBackFromWorldToMenuBtn.gameObject.SetActive(true);


            foreach (var model in customIconModelsList)
            {
                var customIconData = JsonHelper.ToJson<CustomIconInfo>(model.CustomIconData);

                Debug.Log($"Loading custom icons test, 2");

                // spawn the marker on the world map
                var newIconOnMap = Instantiate(_customIconMarkerPrefab);
                newIconOnMap.SetCustomIconMarker(customIconData);
                newIconOnMap.SetIsAdmin(true);

                // get the texture as well
                var bucketName = SocialLoginManager.CUSTOMICON_BUCKET_NAME;
                var texture2D =
                    await SocialLoginManager.Instance.DownloadTexture(customIconData.ImageIndex, bucketName);
                newIconOnMap.SetImage(texture2D);

                // set the position from the AddressToMapManager
                // address on the map; if the lookup fails, the landmark's saved location is used
                var position = await AddressToMapManager.Instance.FindAddressOnMapAsync(customIconData.Address,
                    customIconData.Latitude, customIconData.Longitude);
                // Option 2 - skip if null
                if (position.HasValue)
                    newIconOnMap.transform.position = position.Value;

                _spawnedCustomIconMarkersList.Add(newIconOnMap);

                // historic landmark: the marker's own popup gets a "Share QR" button for the admin
                newIconOnMap.OnDetailShown = (info, detailUI) =>
                    detailUI.SetAction("Share QR", () =>
                        EmailSender.ShareQRPngViaEmail(HistoricLandmarks.BuildQRPayload(info),
                            HistoricLandmarks.GetLandmarkName(info)));

                // bind the click event
                newIconOnMap.OnCustomIconClick.RemoveAllListeners(); // just for being on safe side
                newIconOnMap.OnCustomIconClick.AddListener((info) =>
                {
                    // here we need to show the big details as well
                    _customIconMarkerDetailUI.SetUI_CustomIcoMarkerDetail(info, true);

                    // historic landmark: admin can share/print this landmark's QR code
                    _customIconMarkerDetailUI.SetAction("Share QR", () =>
                        EmailSender.ShareQRPngViaEmail(HistoricLandmarks.BuildQRPayload(info),
                            HistoricLandmarks.GetLandmarkName(info)));
                });

                // for deleting the icon from the map
                newIconOnMap.OnLongPressCustomIcon.RemoveAllListeners();
                newIconOnMap.OnLongPressCustomIcon.AddListener(async info =>
                {
                    loadingUI.SetUI_Loading($"Deleting {info.Hint} icon from the backend", true);

                    // gather all the icons first
                    var currentIconsList = await SocialLoginManager.Instance.FetchCustomIconModelData();

                    // now delete the icon we have pressed on
                    var iconToDelete = currentIconsList.FirstOrDefault(icon => JsonHelper.ToJson<CustomIconInfo>(icon.CustomIconData).Address == info.Address);

                    if (iconToDelete == null)
                    {
                        loadingUI.SetUI_Loading($"Error removing icons...", true);
                        await UniTask.WaitForSeconds(1.5f);
                        loadingUI.SetUI_Loading($"", false);
                        return;
                    }

                    // now remove it from the list and reupload the icons
                    currentIconsList.Remove(iconToDelete);

                    // delete the rows from the backend
                    var areRowsDeleted = await SocialLoginManager.Instance.DeleteCustomIconRows();

                    if (areRowsDeleted == false)
                    {
                        loadingUI.SetUI_Loading($"Error removing icons...", true);
                        await UniTask.WaitForSeconds(1.5f);
                        loadingUI.SetUI_Loading($"", false);
                        return;
                    }

                    // re-uploading all the icons
                    bool allIconsReUploaded = true;
                    foreach (var icon in currentIconsList)
                    {
                        var iconUploaded = await SocialLoginManager.Instance.UpdateCustomIconData(icon);
                        if (iconUploaded == false)
                        {
                            allIconsReUploaded = false;
                            break;
                        }
                    }


                    // instant check
                    if (allIconsReUploaded == false)
                    {
                        loadingUI.SetUI_Loading($"Error removing icons...", true);
                        await UniTask.WaitForSeconds(1.5f);
                        loadingUI.SetUI_Loading($"", false);
                        return;
                    }

                    // now finally delete the texture
                    var textureDeleted = await SocialLoginManager.Instance.DeleteFile(info.ImageIndex, SocialLoginManager.CUSTOMICON_BUCKET_NAME);

                    if (textureDeleted == false)
                    {
                        loadingUI.SetUI_Loading($"Error removing icons...", true);
                        await UniTask.WaitForSeconds(1.5f);
                        loadingUI.SetUI_Loading($"", false);
                        return;
                    }


                    // finally everything done successfully
                    loadingUI.SetUI_Loading($"Custom icon removed successfully", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading($"", false);

                    // now remove the details UI that were open as well
                    _customIconMarkerDetailUI.SetUI_CustomIcoMarkerDetail(null, false);

                    // now finally delete this custom icon as well
                    _spawnedCustomIconMarkersList.Remove(newIconOnMap);
                    Destroy(newIconOnMap.gameObject);


                });
            }

            Debug.Log($"Loading custom icons test, 3");

            loadingUI.SetUI_Loading("", false);
        }

        public async void OnClickAddCustomIconsToWorldMap()
        {
            // we need to use the canvas group and show the world map to the admin
            var loadingUI = AdminUIManager.Instance.LoadingUI;
            //loadingUI.SetUI_Loading("Loading world map for you...");

            var canvasGroup = AdminUIManager.Instance.gameObject.GetComponent<CanvasGroup>();
            canvasGroup.alpha = 0.0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false; // the hidden menu must not block dragging/zooming the map

            await UniTask.WaitForSeconds(1.0f);

            _canTapOnCamera = true;
        }

        private void HandleLocationPinned(Vector2d latLon, string address,Vector3 worldPoint)
        {
            if (_canTapOnCamera == false) return;

            var canvasGroup = AdminUIManager.Instance.gameObject.GetComponent<CanvasGroup>();

            AdminUIManager.Instance.gameObject.GetComponent<CanvasGroup>().alpha = 1.0f;
            canvasGroup.blocksRaycasts = true; // menu is back (custom icon form)
            Debug.Log($"LatLon: {latLon}, address: {address}");

            var loadingUI = AdminUIManager.Instance.LoadingUI;
            var confirmUI = AdminUIManager.Instance.ConfirmUI;

            // once the location is pinned we need to show the admin the complete address and give him the option to upload an image so he can use this as an icon and a couple of other things as well
            // like historical statement, hint as well
            var newCustomIconInfo = new CustomIconInfo()
            {
                Address = address,
                Longitude = latLon.x,
                Latitude = latLon.y
            };

            // we can cover up the rest information when getting back from the custom icon view
            _adminCustomIconViewPrefab.SetUI_AdminCustomIconView(newCustomIconInfo, true);
            _canTapOnCamera = false;
            canvasGroup.interactable = true;

            _adminCustomIconViewPrefab.OnCustomIconInfoSet.RemoveAllListeners();
            _adminCustomIconViewPrefab.OnCustomIconInfoSet.AddListener(async (customIconViewInfo) =>
            {
                Debug.Log($"Setting up finally...");
                loadingUI.SetUI_Loading("Setting up your content...", true);

                newCustomIconInfo.Detail = customIconViewInfo.Detail;
                newCustomIconInfo.Hint = customIconViewInfo.Hint;
                newCustomIconInfo.IsStatic = customIconViewInfo.IsStatic;

                // setting up custom file name
                // use long for indexing file name
                string customFileName = $"{newCustomIconInfo.Longitude}_customIconFile";
                newCustomIconInfo.ImageIndex = customFileName;

                // upload the texture and then the real information in the backend
                var bucketName = SocialLoginManager.CUSTOMICON_BUCKET_NAME;
                bool isTextureUploaded =
                    await SocialLoginManager.Instance.UploadTexture(customIconViewInfo.IconTexture, customFileName,
                        bucketName);
                if (isTextureUploaded == false)
                {
                    Debug.Log($"Uploading error, 1");
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                // now upload the real content for the clients
                CustomIconModel newCustomIconModel = new CustomIconModel()
                {
                    CustomIconData = JsonHelper.FromJson<CustomIconInfo>(newCustomIconInfo)
                };
                var isContentUploded = await SocialLoginManager.Instance.UpdateCustomIconData(newCustomIconModel, true);

                if (isContentUploded == false)
                {
                    Debug.Log($"Uploading error, 2");
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                _adminCustomIconViewPrefab.DisableScreen();

                loadingUI.SetUI_Loading("", false);

                confirmUI.SetUI_Confirm(isConfirmed =>
                    {
                        canvasGroup.alpha = 1.0f;
                        canvasGroup.interactable = true;
                        _canTapOnCamera = false;
                    },
                    "Your content is uploaded for the users, they will see this icon, hints and details when they click on this...",
                    true);
            });
        }

        #endregion
    }
}