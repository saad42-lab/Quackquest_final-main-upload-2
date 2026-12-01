using DashingDuck.Scriptables;
using Supabase.Core;
using UnityEngine;
using UnityEngine.UI;
using Util = TeaSort.Util;

namespace DashingDuck.Business
{
    /// <summary>
    /// This script will have a canvas as well
    /// </summary>
    public class ShopMarker : MonoBehaviour
    {
        public Canvas MainCanvas;
        public Image ShopImg;
        public Transform CameraTransform;


        public void SetUI_ShopMarker(BusinessUserModel businessModel)
        {
            var shopCategory = businessModel.shopCategory;  // with open string

            var allShopIcons =
                CitySimulatorManager.Instance.CurrentShopIconCollection.GetAllShopIcons();
            
            Debug.Log($"Category test: Business category: {shopCategory}" );

            ShopIconSO shopIconSO = null;

            foreach (var shopIcon in allShopIcons)
            {
                Debug.Log($"Category test: available categories: {Util.SplitCamelCase(shopIcon.Category.ToString())}" );
                if (string.Equals(Util.SplitCamelCase(shopIcon.Category.ToString()), shopCategory, StringComparison.OrdinalIgnoreCase))
                {
                    Debug.Log("Category test: CATEGORY MATCHED");
                    ShopImg.sprite = shopIcon.Icon;
                    break;
                }

            }
            
            // animate the camera as well
            if (businessModel.email == SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email)
            {
                var camera = Camera.main;
                //camera.GetComponent<MapCamera>().MoveCameraToLocation(CameraTransform);
            }
            


            var btn = ShopImg.GetComponent<Button>();
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() =>
            {
                var shopMarkerInfo = CitySimulatorUIManager.Instance.GetShopMarkerInfo();
                
                shopMarkerInfo.SetUI_ShopMarkerInfo(businessModel);
            });


        }
    }
}