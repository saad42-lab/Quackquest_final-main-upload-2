using DashingDuck.Enums;
using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Shop Icon Collection SO",
        menuName = "Scriptables/Shop Icons/Create New Collection")]
    public class ShopIconSOCollection : ScriptableObject
    {
        [SerializeField] private ShopIconSO[] _shopIcons;

        public ShopIconSO[] GetAllShopIcons() => _shopIcons;

        public ShopIconSO GetShopIconBasedOnCategory(ShopCategory category) =>
            _shopIcons.FirstOrDefault(icon => icon.Category == category);
    }
}