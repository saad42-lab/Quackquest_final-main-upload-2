using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;

namespace DashingDuck.UI
{
    public class UI_TreasureHuntInfo : MonoBehaviour
    {
        public bool isMapScene;

        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] UI_ScaleOnEnable[] scaleOnEnable;

        [SerializeField] TMP_Text _treasureID;
        [SerializeField] TMP_Text _treasureCreatedDateText;
        [SerializeField] TMP_Text _treasureHeaderText;
        [SerializeField] TMP_Text _treasureNameText;
        [SerializeField] TMP_Text _treasureDescriptionText;
        [SerializeField] TMP_Text _treasureFrequencyText;
        [SerializeField] TMP_Text _treasureDiscountText;
        [SerializeField] TMP_Text _treasureRewardTypeText;
        [SerializeField] TMP_Text _treasurePrizeText;
        [SerializeField] TMP_Text _treasurePrizePreviewText;
        [SerializeField] TMP_Text _treasurePrizeDetailText;
        [SerializeField] TMP_Text _treasureDiscountImageText;


        [SerializeField] TMP_Text _treasureLocationText;
        [SerializeField] TMP_Text _distance;

        [SerializeField] Button _activeBtn;
        [SerializeField] Button _deactiveBtn;
        [SerializeField] Button _loadAndCheckImgBtn;
        [SerializeField] Button _shareBtn;
        [SerializeField] Button _deleteBtn;
        [SerializeField] Button _editBtn;
        [SerializeField] private Button _navigateBtn;
        [SerializeField] Image[] _treasureImgs;
        [SerializeField] Image _rewardFreeImage;


        [SerializeField] TMP_Text _extraInformationText;


        public bool IsSharable = true;

        public Sprite DiscountImage;

        [SerializeField] TreasureInfo _treasureInfo;
        public TreasureInfo GetTreasureInfo() => _treasureInfo;

        public UnityEvent<TreasureInfo> OnClick_TestScanEvent;

        public UnityEvent<TreasureInfo> OnClick_DeleteTreasure;

        public UnityEvent<TreasureInfo> OnClick_EditTreasure;

        public string Latitude;
        public string Longitude;

        public async void SetUI_TreasureHuntInfo(TreasureInfo treasureInfo, bool display = false)
        {
            _activeBtn.onClick.RemoveAllListeners();
            _deactiveBtn.onClick.RemoveAllListeners();
            if (!isMapScene)
            {
                _activeBtn.onClick.AddListener(async () =>
                {
                    await ChangeTreasureStatus(true);
                });

                _deactiveBtn.onClick.AddListener(async () =>
                {
                    await ChangeTreasureStatus(false);
                });
            }

            if (_navigateBtn)
            {
                _navigateBtn.onClick.RemoveAllListeners();

                _navigateBtn.onClick.AddListener(() =>
                {
                    TreasureNavigationManager.Instance.StartNavigation(_treasureInfo, this);

                    GetComponent<UI_Scale>().StopScaling();
                });
            }
            if (!display)
            {
                _scaleUI.StopScaling();
                StopScaleOnEnableAnimations();
                return;
            }

            _treasureInfo = treasureInfo;


            Sprite treasureSprite = null;
            // map scene has no TreasureHuntManager, so use the same icons SO the map coins were spawned with
            var iconsSO = TreasureHuntManager.Instance != null
                ? TreasureHuntManager.Instance.GetBusinessIconsSO()
                : CitySimulatorManager.Instance != null
                    ? CitySimulatorManager.Instance.GetBusinessIconsSO()
                    : null;
            if (iconsSO != null)
                iconsSO.TryGetIcon(treasureInfo.TreasureImageIndex, out treasureSprite);

            if (treasureSprite != null)
            {
                foreach (var img in _treasureImgs)
                {
                    img.sprite = treasureSprite;
                }
            }

            _treasureID.text = $"ID: {treasureInfo.TreasureID}";
            _treasureHeaderText.text = treasureInfo.TreasureName;
            _treasureCreatedDateText.text =
             treasureInfo.CreatedDateTime.ToLocalTime().ToString("dd MMM yyyy hh:mm tt");
            _treasureNameText.text = treasureInfo.TreasureName;
            _treasureDescriptionText.text = treasureInfo.TreasureDescription;
            _treasureFrequencyText.text = $"Every {treasureInfo.TreasureFrequency} Hour(s)";
            _treasureDiscountText.text = $"{treasureInfo.TreasureDiscount}%";

            if (isMapScene)
            {
                _treasureLocationText.text = treasureInfo.Address;
                /*_treasureRewardTypeText.text = treasureInfo.RewardType;*/


                double userLat = GPSManager.Instance.CurrentLatitude;
                double userLon = GPSManager.Instance.CurrentLongitude;

                double treasureLat = treasureInfo.Latitude;
                double treasureLon = treasureInfo.Longitude;

                double miles = CalculateDistanceMiles(
                    userLat,
                    userLon,
                    treasureLat,
                    treasureLon);

                _distance.text = $"{miles:F2} mi";
            }

            if (treasureInfo.RewardType == "Discount")
            {
                _treasureRewardTypeText.text = "Discount offer";
                _treasurePrizeText.text = $"{treasureInfo.TreasureDiscount}% OFF";
                _treasurePrizePreviewText.text = "Discount offer";
                _treasurePrizeDetailText.text = $"User will get {treasureInfo.TreasureDiscount}% off on their bill.";
                _rewardFreeImage.sprite = DiscountImage;
                _treasureDiscountImageText.text = $"{treasureInfo.TreasureDiscount}% OFF";
            }
            else if (treasureInfo.RewardType == "FreePrize")
            {
                _treasureRewardTypeText.text = "Free Prize";
                _treasurePrizeText.text = $"Free {treasureInfo.FreePrizeName}";
                _treasurePrizePreviewText.text = $"Free {treasureInfo.FreePrizeName}";
                _treasurePrizeDetailText.text = $"User will get a free {treasureInfo.FreePrizeName}";
                _treasureDiscountImageText.text = "";

                if (treasureSprite != null)
                {
                    foreach (var treasureImg in _treasureImgs)
                        treasureImg.sprite = treasureSprite;
                }

                if (!string.IsNullOrEmpty(treasureInfo.ImageUrl))
                {
                    Texture2D texture = await SocialLoginManager.Instance.DownloadTextureByURL(treasureInfo.ImageUrl);

                    if (texture != null)
                    {
                        _rewardFreeImage.sprite = Sprite.Create(
                            texture,
                            new Rect(0, 0, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f));

                        _rewardFreeImage.preserveAspect = true;
                        _rewardFreeImage.gameObject.SetActive(true);
                    }
                    else
                    {
                        Debug.LogError("Image download failed.");
                        _rewardFreeImage.gameObject.SetActive(false);
                    }
                }
                else
                {
                    Debug.LogError("Image URL is empty.");
                    _rewardFreeImage.gameObject.SetActive(false);
                }

            }



            // User map: show the product first (reward, coin life, business, coins at this location)
            if (isMapScene)
                ApplyProductFirstLayout(treasureInfo, treasureSprite);

            _scaleUI.StartScaling();
            StartScaleOnEnableAnimations();

            // we need to set the information of the treasure hunt here like the name and description and image as well

            // _loadAndCheckImgBtn.onClick.RemoveAllListeners();
            // _loadAndCheckImgBtn.onClick.AddListener(async () =>
            // {
            //     // we need to load the image from the backend in case the business owner wants to check the image, it requires a loading time that's why it's an optional thing


            //     // OLD CODE
            //     // var loadingUI = UserUIManager.Instance.LoadingUI;
            //     // loadingUI.SetUI_Loading("Loading the treasure image... Please wait a few seconds.", true);

            //     // var fileName = treasureInfo.TreasureImageIndex; // we are using the treasure ID as the image name in the backend to link the treasure information with the image as well
            //     // var bucketName = SocialLoginManager.TREASURE_HUNT_BUCKET;

            //     // var texture = await SocialLoginManager.Instance.DownloadTexture(fileName, bucketName);

            //     // _treasureImg.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));

            //     // loadingUI.SetUI_Loading("", false);


            //     // NEW CODE
            //     _treasureImg.sprite = TreasureHuntManager.Instance.GetBusinessIconsSO().GetAllIcons()[int.Parse(treasureInfo.TreasureImageIndex)];
            // });

            _shareBtn.onClick.RemoveAllListeners();
            _shareBtn.onClick.AddListener(() =>
            {
                // just enable the share option
                Debug.Log($"Sharing qr");
                if (IsSharable == false) return;
                EmailSender.ShareQRPngViaEmail(JsonHelper.FromJson<TreasureInfo>(treasureInfo),
                    treasureInfo.TreasureName);
            });

            // deletion
            _deleteBtn.onClick.RemoveAllListeners();
            _deleteBtn.onClick.AddListener(async () => { OnClick_DeleteTreasure?.Invoke(_treasureInfo); });

            _editBtn.onClick.RemoveAllListeners();
            _editBtn.onClick.AddListener(() =>
            {
                OnClick_EditTreasure?.Invoke(_treasureInfo);
            });
            RefreshStatusUI();
        }


        #region Product-first layout (user map only)

        static System.Collections.Generic.Dictionary<string, BusinessUserModel> _businessCache;
        Sprite _clockIconSprite;
        Sprite _descIconSprite;

        /// Finds the row LABEL text: same object name as the value text, but not the value itself.
        TMP_Text FindLabel(string objectName, TMP_Text valueText)
        {
            TMP_Text fallback = null;
            foreach (var t in GetComponentsInChildren<TMP_Text>(true))
            {
                if (t.name != objectName || t == valueText) continue;
                // prefer the label in the same section as its value
                if (valueText != null && t.transform.parent == valueText.transform.parent) return t;
                if (fallback == null && t.gameObject.activeInHierarchy) fallback = t;
            }
            return fallback;
        }

        Image FindImage(string path)
        {
            var tr = transform.Find(path);
            return tr != null ? tr.GetComponent<Image>() : null;
        }

        /// <summary>
        /// User map, BEFORE scanning: only the coin, the business name and its address (+ Live Tracking).
        /// What's inside the coin (reward, coin life...) is shown only after it has been scanned.
        /// </summary>
        async void ApplyProductFirstLayout(TreasureInfo info, Sprite coinSprite)
        {
            SimplifyPreScanLayout();

            // title = business name (never the reward / treasure name)
            if (_treasureHeaderText != null)
            {
                _treasureHeaderText.enableAutoSizing = true;
                _treasureHeaderText.fontSizeMin = 20;
                _treasureHeaderText.text = "";
            }

            var locLabel = FindLabel("TreasureLocation", _treasureLocationText);
            if (locLabel != null)
            {
                locLabel.text = "Address";
                if (!_addressLabelEnlarged)
                {
                    _addressLabelEnlarged = true;
                    locLabel.enableAutoSizing = false;
                    locLabel.fontSize = Mathf.Max(locLabel.fontSize * 1.35f, 34f); // easier to read
                }
            }
            if (_treasureLocationText != null) _treasureLocationText.text = info.Address;

            var business = await GetBusiness(info.BusinessUUID);
            if (_treasureInfo != info || _treasureLocationText == null) return; // another treasure was opened meanwhile

            string name = business != null && !string.IsNullOrWhiteSpace(business.businessName)
                ? business.businessName.Trim()
                : "Treasure";
            if (_treasureHeaderText != null) _treasureHeaderText.text = name.ToUpperInvariant();

            if (business != null && !string.IsNullOrWhiteSpace(business.street))
                _treasureLocationText.text = $"{business.street}, {business.city}, {business.state} {business.zipCode}";
        }

        bool _preScanLayoutDone;
        bool _addressLabelEnlarged;

        /// Hides the Treasure Information box and the distance row, and lays out
        /// coin → business name → address box → Live Tracking button, centred in the popup.
        void SimplifyPreScanLayout()
        {
            if (_preScanLayoutDone) return;
            _preScanLayoutDone = true;

            var main = transform.Find("Content/MainContent") as RectTransform;
            var coin = transform.Find("Content/MainContent/TreasureImg") as RectTransform;
            var title = transform.Find("Content/MainContent/TitleText") as RectTransform;
            var treasureBox = transform.Find("Content/MainContent/Top Info");
            var box = transform.Find("Content/MainContent/Top Info (1)") as RectTransform;
            var button = transform.Find("Content/MainContent/NavigationBtn") as RectTransform;
            if (main == null || coin == null || title == null || box == null || button == null)
            {
                Debug.LogWarning("[TreasureInfo] Popup layout not found, keeping the old layout.");
                return;
            }

            // 1) no reward / coin life / coins here
            if (treasureBox != null) treasureBox.gameObject.SetActive(false);

            // no coin image inside the popup (same style as the landmark popup)
            coin.gameObject.SetActive(false);

            // no inner box: the address text sits directly on the popup
            var boxImage = box.GetComponent<Image>();
            if (boxImage != null) boxImage.enabled = false;

            // 2) no "Distance From You" row
            foreach (var n in new[] { "Buttom Line (3)", "Icon (1)", "Distance", "DistanceText" })
            {
                var t = box.Find(n);
                if (t != null) t.gameObject.SetActive(false);
            }

            // 3) address box only as tall as its one row (top stays, children that hang
            //    from the middle/bottom are moved so they stay where they were)
            const float boxHeight = 280f;
            float shrink = box.sizeDelta.y - boxHeight;
            if (shrink > 0f)
            {
                foreach (RectTransform child in box)
                {
                    if (!Mathf.Approximately(child.anchorMin.y, child.anchorMax.y)) continue; // stretched
                    float a = child.anchorMin.y; // 1 = top, 0.5 = middle, 0 = bottom
                    child.anchoredPosition -= new Vector2(0f, shrink * (1f - a));
                }
                box.sizeDelta = new Vector2(box.sizeDelta.x, boxHeight);
            }

            // 4) stack everything in the middle of the popup
            const float gapTitleBox = 45f, gapBoxButton = 60f;
            float half = main.rect.height * 0.5f;
            float total = title.rect.height + gapTitleBox +
                          box.rect.height + gapBoxButton + button.rect.height;
            float top = total * 0.5f; // y of the group's top, from the popup's centre

            SetTop(title, top, half);
            top -= title.rect.height + gapTitleBox;
            SetTop(box, top, half);
            top -= box.rect.height + gapBoxButton;
            const float buttonExtraDrop = 40f; // Live Tracking a little lower
            SetTop(button, top - buttonExtraDrop, half);
        }

        /// Puts a rect's top edge at y (measured from the parent's centre), whatever its anchors/pivot are.
        static void SetTop(RectTransform rt, float y, float parentHalfHeight)
        {
            float anchorY = (rt.anchorMin.y - 0.5f) * 2f * parentHalfHeight; // anchor's y from centre
            float pivotToTop = (1f - rt.pivot.y) * rt.rect.height;
            rt.anchoredPosition = new Vector2(rt.anchoredPosition.x, y - pivotToTop - anchorY);
        }

        static async UniTask<BusinessUserModel> GetBusiness(string uuid)
        {
            if (string.IsNullOrEmpty(uuid)) return null;
            try
            {
                if (_businessCache == null)
                {
                    _businessCache = new System.Collections.Generic.Dictionary<string, BusinessUserModel>(
                        System.StringComparer.OrdinalIgnoreCase);
                    var all = await SocialLoginManager.Instance.FetchAllBusinessUsers();
                    if (all != null)
                        foreach (var b in all)
                            if (b != null && !string.IsNullOrEmpty(b.uuid))
                                _businessCache[b.uuid.Trim()] = b;
                }
                return _businessCache.TryGetValue(uuid.Trim(), out var found) ? found : null;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[TreasureInfo] Could not load business: {e.Message}");
                _businessCache = null;
                return null;
            }
        }

        #endregion

        public void DisableScreen()
        {
            _scaleUI.StopScaling();
            StopScaleOnEnableAnimations();
        }


        public void SetExtraInformation(string info)
        {
            _extraInformationText.text = info;
        }

        public void OnClick_TestScan()
        {
            OnClick_TestScanEvent?.Invoke(_treasureInfo);
        }
        private void RefreshStatusUI()
        {
            if (_treasureInfo == null || _activeBtn == null || _deactiveBtn == null)
                return;

            if (_treasureInfo.TreasureStatus)
            {
                _activeBtn.interactable = false;
                _deactiveBtn.interactable = true;
            }
            else
            {
                _activeBtn.interactable = true;
                _deactiveBtn.interactable = false;
            }
        }
        private async UniTask ChangeTreasureStatus(bool status)
        {
            if (isMapScene)
                return;

            _treasureInfo.TreasureStatus = status;

            bool success = await SocialLoginManager.Instance.UpdateTreasure(_treasureInfo);

            if (!success)
            {
                Debug.LogError("Treasure status update failed.");
                return;
            }

            RefreshStatusUI();
        }
        private double CalculateDistanceMiles(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 3958.8; // Earth radius in miles

            double dLat = Mathf.Deg2Rad * (float)(lat2 - lat1);
            double dLon = Mathf.Deg2Rad * (float)(lon2 - lon1);

            double a =
                Mathf.Sin((float)dLat / 2) * Mathf.Sin((float)dLat / 2) +
                Mathf.Cos((float)(lat1 * Mathf.Deg2Rad)) *
                Mathf.Cos((float)(lat2 * Mathf.Deg2Rad)) *
                Mathf.Sin((float)dLon / 2) *
                Mathf.Sin((float)dLon / 2);

            double c = 2 * Mathf.Atan2(Mathf.Sqrt((float)a), Mathf.Sqrt((float)(1 - a)));

            return R * c;
        }
        private void StartScaleOnEnableAnimations()
        {
            if (scaleOnEnable == null || scaleOnEnable.Length == 0)
                return;

            foreach (UI_ScaleOnEnable scale in scaleOnEnable)
            {
                if (scale != null)
                    scale.PlayAnimation();
            }
        }

        private void StopScaleOnEnableAnimations()
        {
            if (scaleOnEnable == null || scaleOnEnable.Length == 0)
                return;

            foreach (UI_ScaleOnEnable scale in scaleOnEnable)
            {
                if (scale != null)
                    scale.StopAnimation();
            }
        }
    }
}