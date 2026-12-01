using DashingDuck.Scriptables;
using UnityEngine;
using UnityEngine.Purchasing; // Codeless IAP support

namespace DashingDuck.IAP
{
    public class IAPManager : MonoBehaviour, IStorePurchaseCallback
    {
        public static IAPManager Instance;


        // events
        public Action<IAPInfo> OnPurchaseFailed;
        public Action<IAPInfo> OnPurchaseSuccessful;

        // coin pack events (kept separate so coin purchases never go through the wearable purchase flow)
        public Action<IAPInfo, CoinPackSO> OnCoinPurchaseFailed;
        public Action<IAPInfo, CoinPackSO> OnCoinPurchaseSuccessful;

        // You can keep your singleton pattern as it is
        void Awake()
        {
            if (Instance != null && Instance != this) Destroy(gameObject);
            else
            {
                Instance = this;
                DontDestroyOnLoad(this);
            }
        }

        [Tooltip("Retrieve catalog of the product you subscribed to...")]
        public string TestProductID;



        [ContextMenu("Check test catalog")]

        void Check()
        {
            // Retrieve the ProductCatalog
            ProductCatalog catalog = CodelessIAPStoreListener.Instance.GetProductCatalog();

            // Iterate through the products in the catalog
            foreach (var product in catalog.allProducts)
            {
                // Debug.Log("Product ID: " + product.id);
                // Debug.Log("Product Type: " + product.type);
                // // You can check for subscriptions here
                // if (product.type == ProductType.Subscription)
                // {
                //     Debug.Log("This is a subscription product!");
                // }




                if (product.type == ProductType.Subscription)
                {
                    if (product.id == TestProductID)
                    {
                        Debug.Log($"ID matched and the description is {product.defaultDescription.Description}");

                        //if (product.)
                    }
                }
            }
        }

        #region Store Listenings

        public void OnPurchaseSucceeded(PendingOrder order)
        {
           Debug.Log($"IStore testing, purchase succeeded");
        }

        void IStorePurchaseCallback.OnPurchaseFailed(FailedOrder failedOrder)
        {
            Debug.Log($"IStore testing, purchase failed");
        }

        public void OnPurchaseDeferred(DeferredOrder deferredOrder)
        {
            Debug.Log($"IStore testing, purchase deferred");
        }



        #endregion



        // Method to fetch price and details based on Product ID
        public IAPInfo GetIAPInfoByProductID(string productID)
        {
            IAPInfo iapInfo = new IAPInfo();

            // Fetch product from Unity IAP
            Product product = CodelessIAPStoreListener.Instance.GetProduct(productID);
            CodelessIAPStoreListener.Instance.GetProductCatalog();

            if (product != null)
            {
                // Populate IAPInfo object
                iapInfo.ProductPrice = product.metadata.localizedPriceString;

                // Optionally, you can add more details here (e.g., ProductTitle, etc.)
                // Example: iapInfo.ProductTitle = product.metadata.localizedTitle;

                // You can add more attributes to IAPInfo as needed
            }
            else
            {
                Debug.LogError($"Product with ID {productID} not found.");
            }

            return iapInfo;
        }


        #region Bindings


        public void HandlePurchaseFailed(FailedOrder arg0, DuckWearSO duckWearSO)
        {
            OnPurchaseFailed?.Invoke(new IAPInfo { ProductName = duckWearSO.ProductName, ProductID = duckWearSO.ProductID, ProductPrice = GetIAPInfoByProductID(duckWearSO.ProductID).ProductPrice, Message = $"We couldn't make the purchase, {arg0.FailureReason}" });
        }


        public void HandleOrderCofnirmed(ConfirmedOrder arg0, DuckWearSO duckWearSO)
        {
            OnPurchaseSuccessful?.Invoke(new IAPInfo { ProductName = duckWearSO.ProductName, ProductID = duckWearSO.ProductID, ProductPrice = GetIAPInfoByProductID(duckWearSO.ProductID).ProductPrice, Message = $"Congratulations you bought the {duckWearSO.ProductName}" });
        }

        public void HandleOrderPending(PendingOrder arg0, DuckWearSO duckWearSO)
        {

        }

        public void HandlePurchaseFetched(Order arg0, DuckWearSO duckWearSO)
        {

        }

        public void HandleProductFetchFailed(ProductDefinition arg0, string arg1, DuckWearSO duckWearSO)
        {

        }

        public void HandleOnProductFetched(Product arg0, DuckWearSO duckWearSO)
        {

        }



        #region Coin Pack Bindings


        public void HandleCoinPurchaseFailed(FailedOrder arg0, CoinPackSO coinPackSO)
        {
            OnCoinPurchaseFailed?.Invoke(new IAPInfo { ProductName = coinPackSO.ProductName, ProductID = coinPackSO.ProductID, ProductPrice = GetIAPInfoByProductID(coinPackSO.ProductID).ProductPrice, Message = $"We couldn't make the purchase, {arg0.FailureReason}" }, coinPackSO);
        }


        public void HandleCoinOrderConfirmed(ConfirmedOrder arg0, CoinPackSO coinPackSO)
        {
            OnCoinPurchaseSuccessful?.Invoke(new IAPInfo { ProductName = coinPackSO.ProductName, ProductID = coinPackSO.ProductID, ProductPrice = GetIAPInfoByProductID(coinPackSO.ProductID).ProductPrice, Message = $"Congratulations you bought {coinPackSO.ProductName}" }, coinPackSO);
        }

        public void HandleCoinOrderPending(PendingOrder arg0, CoinPackSO coinPackSO)
        {

        }

        public void HandleCoinPurchaseFetched(Order arg0, CoinPackSO coinPackSO)
        {

        }

        public void HandleCoinProductFetchFailed(ProductDefinition arg0, string arg1, CoinPackSO coinPackSO)
        {

        }

        public void HandleCoinProductFetched(Product arg0, CoinPackSO coinPackSO)
        {

        }


        #endregion



        #endregion





    }
}
