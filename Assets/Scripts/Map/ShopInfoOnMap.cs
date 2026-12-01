using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DashingDuck
{
    /// <summary>
    /// This script will be attached to all the shop buildings on the map so we can get to know about its name and other stuff
    /// </summary>
    public class ShopInfoOnMap : MonoBehaviour
    {
        [SerializeField] private ShopInfo _shopInfo;
        public ShopInfo GetShopInfo() => _shopInfo;
        public Image MainImg;

    }

}