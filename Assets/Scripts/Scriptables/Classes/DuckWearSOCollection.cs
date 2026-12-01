using UnityEngine;
using System;
using System.Linq;


namespace DashingDuck.Scriptables
{
    [CreateAssetMenu(fileName = "New Wearable Collection", menuName = "Scriptables/Wearables/Create New Collection")]
    public class DuckWearSOCollection : ScriptableObject
    {
        [SerializeField] private DuckWearSO[] _duckWears;
        public IReadOnlyList<DuckWearSO> DuckWears => _duckWears;
        public DuckWearSO GetDuckWearBasedOnProductID(string productID) => _duckWears.FirstOrDefault(wear => wear.ProductID == productID);
        public DuckWearSO GetDuckWearBasedOnSprite(Sprite sprite) => _duckWears.FirstOrDefault(wear => wear.ProductSprite == sprite);
        public DuckWearSO[] GetAllDuckWearSO() => _duckWears;

        [Header("TESTING, Don't touch this")]
        [SerializeField] private int _searchID = 0;
        [SerializeField] private DuckWearSO _searchedDuckWear;


        [ContextMenu("Assign IDs")]
        public void AssignIDs()
        {
            int index = 1;
            foreach (var duckWear in _duckWears)
            {
                duckWear.ProductID = index.ToString();
                index++;
            }
        }

        [ContextMenu("Search DuckWear by ID")]
        void Seach()
        {
            foreach (var duckWear in _duckWears) if (duckWear.ProductID == _searchID.ToString()) { _searchedDuckWear = duckWear; break; }
        }
    }



}