using System.Linq;
using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DashingDuck.Business
{
    public class UI_ListViewItem : MonoBehaviour, IPointerClickHandler
    {
        public TMP_Text ShopNameText;
        public TMP_Text AddressText;
        public TMP_Text DiscountOfferingText;


        BusinessUserModel _businessUserModel;



        public void SetUI_ListViewItem(BusinessUserModel model)
        {
            _businessUserModel = model;

            ShopNameText.text = model.businessName;

            var addressParts = new[] { model.street, model.city, model.state };
            AddressText.text = string.Join(", ", addressParts.Where(part => !string.IsNullOrWhiteSpace(part)));

            DiscountOfferingText.text = "No Discounts";
            if (string.IsNullOrEmpty(model.qrData)) return;

            var qrList = JsonHelper.ToJsonList<QRData>(model.qrData);
            if (qrList != null && qrList.Count > 0 && !string.IsNullOrEmpty(qrList[0].Content))
                DiscountOfferingText.text = qrList[0].Content + "%";

            // later on we can apply btn clicks and more info
        }


        public void OnPointerClick(PointerEventData eventData)
        {
            // use the shop marker to popuplate the fields
            CitySimulatorUIManager.Instance.GetShopMarkerInfo().SetUI_ShopMarkerInfo(_businessUserModel);
        }
    }
}