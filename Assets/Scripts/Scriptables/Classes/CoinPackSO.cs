using UnityEngine;

namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Coin Pack", menuName = "Scriptables/Coins/Create New Coin Pack")]
    public class CoinPackSO : ScriptableObject
    {
        [Tooltip("This must match the Product ID from Unity IAP Catalog / Play Store / App Store.")]
        public string ProductID;

        public string ProductName;

        [Tooltip("Coins given for this pack. Each coin allows the business to create one more treasure.")]
        public int Coins;
    }

}
