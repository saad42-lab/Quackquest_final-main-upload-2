using DashingDuck.Enums;
using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Wearable", menuName = "Scriptables/Wearables/Create New Wearable")]
    public class DuckWearSO : ScriptableObject
    {
        public DuckWearType WearType;

        [Tooltip("This must match the Product ID from Unity IAP Catalog / Play Store / App Store.")]
        public string ProductID;

        public Sprite ProductSprite;
        public string ProductName;
        public WearIcon3D Icon3D;
    }

}