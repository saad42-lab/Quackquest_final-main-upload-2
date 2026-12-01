using DashingDuck.Enums;
using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Shop Icon SO",menuName = "Scriptables/Shop Icons/Create New")]
    public class ShopIconSO : ScriptableObject
    {
        public Sprite Icon;
        public ShopCategory  Category;
    }
}