using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using System.IO;
using Cysharp.Threading.Tasks;
using NativeGalleryNamespace;

namespace DashingDuck.UI
{
    public class UI_TreasureHuntSetup : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        [SerializeField] Button _setTreasureBtn;
        [SerializeField] Button _imagePickerBtn;
        [SerializeField] Button _uploadFreeImageBtn;
        [SerializeField] Image _treasureImg;
        [SerializeField] Image _uploadFreeImage;

        [SerializeField] UI_BusinessIconsMenu _businessIconsMenuUI;

        private string _treasureName;
        private string _treasureDescription;
        private string _treasureFrequency;
        private string _treasureDiscount;
        private Texture2D _treasureImageTexture;
        private Texture2D _freeImageTexture;
        private string _freeImageUrl;
        private string _freePrizeName;

        private string _treasureImgIndex = "0";


        public UnityEvent<TreasureInfo, Texture2D> OnSetEvent;
        public UnityEvent<TreasureInfo, Texture2D> OnUpdateEvent;


        // Reference to Input Fields
        [SerializeField] TMP_InputField _treasureNameIF;
        [SerializeField] TMP_InputField _treasureDescriptionIF;
        [SerializeField] TMP_InputField _treasureFrequencyIF;
        [SerializeField] TMP_InputField _treasureDiscountIF;
        [SerializeField] TMP_InputField _freePrizeNameIF;

        [Header("Reward Type Data")]
        public Button _discountBtn;
        public Button _freePrizeBtn;

        public GameObject _discountSelect;
        public GameObject _discountUnSelect;
        public GameObject _freePrizeSelect;
        public GameObject _freePrizeUnSelect;
        public GameObject _discountDot;
        public GameObject _FreePrizeDot;

        private string _rewardType = "Discount";

        private bool _isEditing = false;
        private TreasureInfo _editingTreasure;
        [SerializeField] private TMP_Text _setTreasureBtnText;

        void Start()
        {
            if (!_isEditing)
            {
                ApplyDefaultCoin();
                SetFreeImageDefault();
            }

            _discountBtn.onClick.RemoveAllListeners();
            _discountBtn.onClick.AddListener(DiscountSelect);

            _freePrizeBtn.onClick.RemoveAllListeners();
            _freePrizeBtn.onClick.AddListener(FreePrizeSelect);

            UpdateRewardUI();
        }



        public void SetUI_TreasureHuntSetup(bool display = false)
        {
            Debug.Log("SetUI_TreasureHuntSetup called : " + display);
            Debug.Log("_isEditing = " + _isEditing);

            if (!display)
            {
                _scaleUI.StopScaling();
                return;
            }

            _scaleUI.StartScaling();

            _setTreasureBtn.onClick.RemoveAllListeners();
            _setTreasureBtn.onClick.AddListener(OnClick_SetTreasure);

            _imagePickerBtn.onClick.RemoveAllListeners();
            _imagePickerBtn.onClick.AddListener(OnClick_ImagePicker);

            _uploadFreeImageBtn.onClick.RemoveAllListeners();
            _uploadFreeImageBtn.onClick.AddListener(OnClick_UploadImagePicker);

            WireQuickSelectIcons();
        }

        void WireQuickSelectIcons()
        {
            if (_imagePickerBtn == null || TreasureHuntManager.Instance == null) return;

            Transform iconsContent = _imagePickerBtn.transform.parent;
            if (iconsContent == null) return;

            var iconsSO = TreasureHuntManager.Instance.GetBusinessIconsSO();
            if (iconsSO == null) return;

            Sprite[] icons = iconsSO.GetAllIcons();
            if (icons == null || icons.Length == 0) return;

            for (int i = 0; i < iconsContent.childCount; i++)
            {
                Transform coinParent = iconsContent.GetChild(i);
                if (coinParent == _imagePickerBtn.transform) continue;

                Transform iconTf = coinParent.Find("YourIconImg");
                if (iconTf == null) continue;

                Image iconImg = iconTf.GetComponent<Image>();
                if (iconImg == null || iconImg.sprite == null) continue;

                Button btn = iconTf.GetComponent<Button>();
                if (btn == null)
                {
                    btn = iconTf.gameObject.AddComponent<Button>();
                    btn.transition = Selectable.Transition.None;
                    btn.targetGraphic = iconImg;
                }

                btn.onClick.RemoveAllListeners();
                Image capturedImg = iconImg;
                btn.onClick.AddListener(() => OnClick_QuickSelectIcon(capturedImg, icons));
            }
        }

        // ---------- defaults (no empty white boxes) ----------

        private Sprite _freePrizePlaceholder;
        Sprite FreePrizePlaceholder
        {
            get
            {
                if (_freePrizePlaceholder == null) _freePrizePlaceholder = Resources.Load<Sprite>("FreePrizePlaceholder");
                return _freePrizePlaceholder;
            }
        }

        /// <summary>Free prize image shows a gift placeholder until the business uploads one.</summary>
        void SetFreeImageDefault()
        {
            if (_uploadFreeImage != null) _uploadFreeImage.sprite = FreePrizePlaceholder;
        }

        /// <summary>The coin slot starts with the first coin of the row already selected.</summary>
        void ApplyDefaultCoin()
        {
            _treasureImgIndex = "-1";
            if (_treasureImg != null) _treasureImg.sprite = null;

            if (_imagePickerBtn == null || TreasureHuntManager.Instance == null) return;
            var iconsSO = TreasureHuntManager.Instance.GetBusinessIconsSO();
            Sprite[] icons = iconsSO != null ? iconsSO.GetAllIcons() : null;
            if (icons == null || icons.Length == 0) return;

            // first coin shown in the row (falls back to the first coin of the set)
            Sprite first = null;
            Transform iconsContent = _imagePickerBtn.transform.parent;
            for (int i = 0; iconsContent != null && i < iconsContent.childCount && first == null; i++)
            {
                Transform coinParent = iconsContent.GetChild(i);
                if (coinParent == _imagePickerBtn.transform) continue;
                Transform iconTf = coinParent.Find("YourIconImg");
                var img = iconTf != null ? iconTf.GetComponent<Image>() : null;
                if (img != null && img.sprite != null && System.Array.IndexOf(icons, img.sprite) >= 0) first = img.sprite;
            }
            if (first == null) first = icons[0];

            int index = System.Array.IndexOf(icons, first);
            if (index < 0 || _treasureImg == null) return;
            _treasureImg.sprite = first;
            _treasureImgIndex = index.ToString();
        }

        void OnClick_QuickSelectIcon(Image iconImg, Sprite[] icons)
        {
            if (iconImg == null || iconImg.sprite == null || icons == null) return;

            Sprite sprite = iconImg.sprite;
            int index = -1;
            for (int i = 0; i < icons.Length; i++)
            {
                if (icons[i] == sprite)
                {
                    index = i;
                    break;
                }
            }

            if (index < 0) return;

            _treasureImg.sprite = sprite;
            _treasureImgIndex = index.ToString();
        }

        public void OnClick_SetTreasure()
        {
            Debug.Log("OnClick_SetTreasure");
            Debug.Log("_isEditing = " + _isEditing);

            // Sync latest input values
            _treasureName = _treasureNameIF != null ? _treasureNameIF.text?.Trim() : _treasureName;
            _treasureDescription = _treasureDescriptionIF != null ? _treasureDescriptionIF.text?.Trim() : _treasureDescription;
            _treasureFrequency = _treasureFrequencyIF != null ? _treasureFrequencyIF.text?.Trim() : _treasureFrequency;
            _treasureDiscount = _treasureDiscountIF != null ? _treasureDiscountIF.text?.Trim() : _treasureDiscount;
            _freePrizeName = _freePrizeNameIF != null ? _freePrizeNameIF.text?.Trim() : _freePrizeName;

            if (string.IsNullOrEmpty(_treasureName))
            {
                ShowValidationMessage("Please enter name");
                return;
            }

            if (string.IsNullOrEmpty(_treasureDescription))
            {
                ShowValidationMessage("Please enter description");
                return;
            }

            if (string.IsNullOrEmpty(_treasureFrequency) ||
                !float.TryParse(_treasureFrequency, out float frequency) ||
                frequency <= 0f)
            {
                ShowValidationMessage("Please enter treasure frequency");
                return;
            }

            if (string.IsNullOrEmpty(_treasureImgIndex) || _treasureImgIndex == "-1")
            {
                ShowValidationMessage("Please select treasure coin image");
                return;
            }

            float discount = 0f;
            if (_rewardType == "Discount")
            {
                if (string.IsNullOrEmpty(_treasureDiscount) ||
                    !float.TryParse(_treasureDiscount, out discount) ||
                    discount <= 0f)
                {
                    ShowValidationMessage("Please enter discount");
                    return;
                }
            }
            else if (_rewardType == "FreePrize")
            {
                if (string.IsNullOrEmpty(_freePrizeName))
                {
                    ShowValidationMessage("Please enter prize name");
                    return;
                }

                if (string.IsNullOrEmpty(_freeImageUrl) &&
                    (_uploadFreeImage == null || _uploadFreeImage.sprite == null ||
                     _uploadFreeImage.sprite == FreePrizePlaceholder))
                {
                    ShowValidationMessage("Please select prize image");
                    return;
                }
            }

            var treasureInfo = _isEditing ? _editingTreasure : new TreasureInfo();

            treasureInfo.TreasureID = _isEditing
                ? _editingTreasure.TreasureID
                : $"{_treasureName}" + Guid.NewGuid();

            treasureInfo.TreasureName = _treasureName;
            treasureInfo.TreasureDescription = _treasureDescription;
            treasureInfo.TreasureFrequency = frequency;
            treasureInfo.TreasureDiscount = _rewardType == "Discount" ? discount : 0f;
            treasureInfo.TreasureImageIndex = _treasureImgIndex;
            treasureInfo.ImageUrl = _freeImageUrl;
            treasureInfo.RewardType = _rewardType;
            treasureInfo.FreePrizeName = _freePrizeName;

            Debug.Log("_isEditing AFter Edit button press = " + _isEditing);

            if (_isEditing)
            {
                Debug.Log("=== UPDATE BUTTON PRESSED ===");
                Debug.Log("TreasureID: " + treasureInfo.TreasureID);
                OnUpdateEvent?.Invoke(treasureInfo, _treasureImageTexture);
            }
            else
            {
                Debug.Log("=== ADD BUTTON PRESSED ===");
                OnSetEvent?.Invoke(treasureInfo, _treasureImageTexture);
            }
            _isEditing = false;
            _editingTreasure = null;
            _setTreasureBtnText.text = "Set Treasure";

            ResetInputFields();
        }

        private async void ShowValidationMessage(string message)
        {
            var loadingUI = UserUIManager.Instance != null ? UserUIManager.Instance.LoadingUI : null;
            if (loadingUI == null) return;

            loadingUI.SetUI_Loading(message, true);
            await UniTask.WaitForSeconds(2f);
            loadingUI.SetUI_Loading("", false);
        }


        public void DisableScreen()
        {
            ResetInputFields();
            _scaleUI.StopScaling();
        }


        void ResetInputFields()
        {
            _treasureNameIF.text = string.Empty;
            _treasureDescriptionIF.text = string.Empty;
            _treasureDiscountIF.text = string.Empty;
            _treasureFrequencyIF.text = string.Empty;

            _freePrizeNameIF.text = string.Empty;
            _freePrizeName = string.Empty;

            _freeImageUrl = string.Empty;
            SetFreeImageDefault();


            //Add Below for edit
            _rewardType = "Discount";
            DiscountSelect();

            ApplyDefaultCoin();

            _isEditing = false;
            _editingTreasure = null;

            _setTreasureBtnText.text = "Set Treasure";
        }

        public void OnClick_ImagePicker()
        {


            // New code, picking just the index from the icons popup menu
            var iconsSO = TreasureHuntManager.Instance.GetBusinessIconsSO();
            _businessIconsMenuUI.SetUI_BusinessIconsMenu(iconsSO.GetAllIcons(), (spriteSelected, index) =>
            {
                _treasureImg.sprite = spriteSelected;
                _treasureImgIndex = index.ToString();
            }, true);



            return;
            // Old code, we were picking image from the device
            CustomFilePicker.Instance.PickImage((texture2D, path) =>
            {
                _treasureImageTexture = ResizeTexture(texture2D, 512, 512);
                _treasureImg.sprite = Sprite.Create(_treasureImageTexture, new Rect(0, 0, _treasureImageTexture.width, _treasureImageTexture.height), new Vector2(0.5f, 0.5f));

            }, (errMsg) =>
            {

            });
        }
        public void OnClick_UploadImagePicker()
        {
            NativeGallery.GetImageFromGallery(async (path) =>
            {
                if (string.IsNullOrEmpty(path))
                {
                    Debug.Log("Image selection cancelled.");
                    return;
                }

                FileInfo fileInfo = new FileInfo(path);

                const long maxSize = 3 * 1024 * 1024;

                if (fileInfo.Length > maxSize)
                {
                    Debug.LogError("Image size must be less than 3 MB.");
                    return;
                }

                string extension = fileInfo.Extension.ToLower();

                if (extension != ".png" &&
                    extension != ".jpg" &&
                    extension != ".jpeg")
                {
                    Debug.LogError("Only PNG, JPG and JPEG images are allowed.");
                    return;
                }

                Texture2D texture = NativeGallery.LoadImageAtPath(path, 1024);

                if (texture == null)
                {
                    Debug.LogError("Failed to load image.");
                    return;
                }

                _freeImageTexture = ResizeTexture(texture, 512, 512);

                _uploadFreeImage.sprite = Sprite.Create(
                    _freeImageTexture,
                    new Rect(0, 0, _freeImageTexture.width, _freeImageTexture.height),
                    new Vector2(0.5f, 0.5f));

                string fileName = Guid.NewGuid().ToString() + extension;

                _freeImageUrl = await SocialLoginManager.Instance.UploadTextureAndGetURL(
                    _freeImageTexture,
                    fileName,
                    SocialLoginManager.TREASURE_HUNT_BUCKET);

                Debug.Log("Image URL: " + _freeImageUrl);

                Debug.Log($"Name: {fileInfo.Name}");
                Debug.Log($"Size: {fileInfo.Length}");
                Debug.Log($"Format: {extension}");

            }, "Select Treasure Image");
        }

        private Texture2D ResizeTexture(Texture2D source, int targetWidth, int targetHeight)
        {
            RenderTexture rt = RenderTexture.GetTemporary(targetWidth, targetHeight);
            Graphics.Blit(source, rt);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D result = new Texture2D(targetWidth, targetHeight);
            result.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
            result.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            return result;
        }

        public void DiscountSelect()
        {
            _rewardType = "Discount";

            _discountSelect.SetActive(true);
            _discountUnSelect.SetActive(false);
            _freePrizeUnSelect.SetActive(true);
            _freePrizeSelect.SetActive(false);
            _discountDot.SetActive(true);
            _FreePrizeDot.SetActive(false);

            _freePrizeNameIF.text = string.Empty;
            _freePrizeName = string.Empty;

            _freeImageUrl = string.Empty;
            SetFreeImageDefault();

            UpdateRewardUI();
        }
        public void FreePrizeSelect()
        {
            _rewardType = "FreePrize";

            _discountSelect.SetActive(false);
            _discountUnSelect.SetActive(true);
            _freePrizeUnSelect.SetActive(false);
            _freePrizeSelect.SetActive(true);
            _discountDot.SetActive(false);
            _FreePrizeDot.SetActive(true);

            _treasureDiscountIF.text = string.Empty;
            _treasureDiscount = "0";

            UpdateRewardUI();
        }
        private void UpdateRewardUI()
        {
            bool isDiscount = _rewardType == "Discount";

            Debug.Log("Reward type discount or not" + isDiscount);
            _treasureDiscountIF.interactable = isDiscount;

            _freePrizeNameIF.interactable = !isDiscount;
            _uploadFreeImageBtn.interactable = !isDiscount;

            _uploadFreeImage.color = !isDiscount ? Color.white : new Color(1f, 1f, 1f, 0.4f);
        }
        /// <summary>
        /// Opens the setup screen empty for a NEW treasure
        /// (clears anything left from a treasure that was added or edited before).
        /// </summary>
        public void OpenForNewTreasure()
        {
            _editLoadVersion++;          // ignore a still-loading image from an earlier Edit
            ResetInputFields();          // also turns edit mode off
            _treasureImageTexture = null;
            _freeImageTexture = null;
            SetUI_TreasureHuntSetup(true);
        }

        private int _editLoadVersion = 0;

        public async void OpenForEdit(TreasureInfo info)
        {
            int loadVersion = ++_editLoadVersion;
            _isEditing = true;

            Debug.Log("OpenForEdit Called");
            Debug.Log("_isEditing = " + _isEditing);

            _editingTreasure = info;

            SetUI_TreasureHuntSetup(true);

            _setTreasureBtnText.text = "Update Treasure";

            _treasureNameIF.text = info.TreasureName;
            _treasureDescriptionIF.text = info.TreasureDescription;
            _treasureFrequencyIF.text = info.TreasureFrequency.ToString();

            _treasureImgIndex = info.TreasureImageIndex;

            if (TreasureHuntManager.Instance != null &&
                TreasureHuntManager.Instance.GetBusinessIconsSO() != null &&
                TreasureHuntManager.Instance.GetBusinessIconsSO().TryGetIcon(info.TreasureImageIndex, out var setupSprite) &&
                _treasureImg != null)
                _treasureImg.sprite = setupSprite;

            if (info.RewardType == "Discount")
            {
                DiscountSelect();

                _treasureDiscountIF.text =
                    info.TreasureDiscount.ToString();
            }
            else
            {
                FreePrizeSelect();

                _freePrizeNameIF.text =
                    info.FreePrizeName;

                _freeImageUrl = info.ImageUrl;

                if (!string.IsNullOrEmpty(info.ImageUrl))
                {
                    Texture2D tex =
                        await SocialLoginManager.Instance
                        .DownloadTextureByURL(info.ImageUrl);

                    if (tex != null && loadVersion == _editLoadVersion)
                    {
                        _uploadFreeImage.sprite =
                            Sprite.Create(
                                tex,
                                new Rect(0, 0, tex.width, tex.height),
                                new Vector2(.5f, .5f));
                    }
                }
            }
        }



        #region InputField Listeners


        public void OnValueChanged_TreasureName(string treasureName)
        {
            _treasureName = treasureName;
        }

        public void OnValueChanged_TreasureDescription(string treasureDescription)
        {
            _treasureDescription = treasureDescription;
        }

        public void OnValueChanged_TreasureFrequency(string treasureFrequency)
        {
            _treasureFrequency = treasureFrequency;
        }

        public void OnValueChanged_TreasureDiscount(string discount)
        {
            if (string.IsNullOrEmpty(discount))
            {
                _treasureDiscount = "";
                return;
            }

            if (int.TryParse(discount, out int value))
            {
                value = Mathf.Clamp(value, 1, 99);

                _treasureDiscount = value.ToString();

                if (_treasureDiscountIF.text != _treasureDiscount)
                    _treasureDiscountIF.text = _treasureDiscount;
            }
        }
        public void OnValueChanged_TreasureFreePrizeName(string name)
        {
            _freePrizeName = name;
        }


        #endregion
    }

}