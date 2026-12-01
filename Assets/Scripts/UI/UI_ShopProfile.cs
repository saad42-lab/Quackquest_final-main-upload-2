using DashingDuck.Scriptables;
using UnityEngine;
using UnityEngine.UI;
using DashingDuck.Enums;

namespace DashingDuck.UI
{
    public class UI_ShopProfile : MonoBehaviour
    {
        [SerializeField] Image _mainProfileImg;
        public Image MainProfileImg => _mainProfileImg;
        [SerializeField] Image _headWearImg;
        public Image HeadWearImg => _headWearImg;
        [SerializeField] Image _faceWearImg;
        public Image FaceWearImg => _faceWearImg;
        [SerializeField] Image _bottomWearImg;
        public Image BottomWearImg => _bottomWearImg;


        public void SetUI_ShopProfile(UI_ShopItem shopItemSelected)
        {
            var duckWear = shopItemSelected.DuckWear;

            if (duckWear.WearType == DuckWearType.headWear)
            {
                _headWearImg.sprite = duckWear.ProductSprite;
            }
            else if (duckWear.WearType == DuckWearType.faceWear)
            {
                _faceWearImg.sprite = duckWear.ProductSprite;
            }

            else if (duckWear.WearType == DuckWearType.bottomWear)
            {
                _bottomWearImg.sprite = duckWear.ProductSprite;
            }
        }

    }

}