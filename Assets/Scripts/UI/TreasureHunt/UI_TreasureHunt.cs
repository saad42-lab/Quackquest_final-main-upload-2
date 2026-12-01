using DashingDuck.Scriptables;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_TreasureHunt : MonoBehaviour
    {
        [SerializeField] TMP_Text _treasureNameText;
        [SerializeField] TreasureInfo _treasureInfo;

        [SerializeField] Button _mainBtn;

        [SerializeField] private Image _displayImg;
        [SerializeField] private Image _uploadedImage;
        [SerializeField] private TMP_Text _displayDiscountText;

        [SerializeField] private GameObject _activeImage;
        [SerializeField] private GameObject _inActiveImage;
        public TreasureInfo GetTreasureInfo() => _treasureInfo;


        public UnityEvent<UI_TreasureHunt> OnClickEvent;


        public void SetUI_TreasureHunt(TreasureInfo treasureInfo, BusinessIconsSO businessIconsSO = null)
        {
            _treasureInfo = treasureInfo;
            _treasureNameText.text = treasureInfo.TreasureName;

            _mainBtn.onClick.RemoveAllListeners();
            _mainBtn.onClick.AddListener(OnClick_TreasureHunt);

            // set the display image here as well
            if (businessIconsSO != null &&
                businessIconsSO.TryGetIcon(treasureInfo.TreasureImageIndex, out var displaySprite) &&
                _displayImg != null)
                _displayImg.sprite = displaySprite;
            //saad _displayDiscountText.text = $"Discount Offer . {treasureInfo.TreasureDiscount}% OFF";
            if (treasureInfo.RewardType == "Discount")
            {
                _displayDiscountText.text = $"Discount Offer . {treasureInfo.TreasureDiscount}% OFF";
            }
            else if (treasureInfo.RewardType == "FreePrize")
            {
                _displayDiscountText.text = $"You Get Free . {treasureInfo.FreePrizeName}";
            }

            if (treasureInfo.TreasureStatus)
            {
                _activeImage.SetActive(true);
                _inActiveImage.SetActive(false);
            }
            else
            {
                _inActiveImage.SetActive(true);
                _activeImage.SetActive(false);
            }
        }


        public void OnClick_TreasureHunt()
        {
            // we need to open this information panel to show the complete information of the treasure hunt
            OnClickEvent?.Invoke(this);
        }
        public void RefreshStatus()
        {
            if (_treasureInfo.TreasureStatus)
            {
                _activeImage.SetActive(true);
                _inActiveImage.SetActive(false);
            }
            else
            {
                _activeImage.SetActive(false);
                _inActiveImage.SetActive(true);
            }
        }
    }
}