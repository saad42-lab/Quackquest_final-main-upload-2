using Mapbox.Json;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_ShopMarkerInfo : MonoBehaviour
    {
        public TMP_Text ShopNameText;
        public TMP_Text AddressText;
        public TMP_Text CategoryText;
        public TMP_Text DiscountText;

        [SerializeField] private UI_Scale _scaleUI;

        public Button ConfirmBtn;


        private void Start()
        {

        }

        public void SetUI_ShopMarkerInfo(BusinessUserModel businessModel)
        {
            _scaleUI.StartScaling();
            ShopNameText.text = /*"<size=120%><b>Shop Name:</b></size>\n" +*/ businessModel.businessName;
            AddressText.text = /*"<size=120%><b>Address:</b></size>\n"  +*/ businessModel.street + ", " + businessModel.city + ", " + businessModel.state;
            CategoryText.text = /*"<size=120%><b>Category:</b></size>\n"  +*/ businessModel.shopCategory.ToString();

            var listQRData = JsonHelper.ToJsonList<QRData>(businessModel.qrData);

            if (listQRData != null)
            {
                DiscountText.text =     /*"<size=120%><b>Discount:</b></size>\n"  +*/ listQRData[0].Content + "%";
            }

            else
            {
                DiscountText.text =    /*"<size=120%><b>Discount:</b></size>\n" +*/ "No discounts right now!";
            }


            if (string.IsNullOrEmpty(businessModel.qrData))
            {
                DiscountText.text = /*"<size=120%><b>Shop Name:</b></size>\n" +*/ "No discounts right now!";
            }

            ConfirmBtn.onClick.RemoveAllListeners();
            ConfirmBtn.onClick.AddListener(() => { _scaleUI.StopScaling(); });


        }
    }

}