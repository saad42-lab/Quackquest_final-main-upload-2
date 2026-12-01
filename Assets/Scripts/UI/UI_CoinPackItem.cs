using Cysharp.Threading.Tasks;
using DashingDuck.IAP;
using DashingDuck.Scriptables;
using TMPro;
using UnityEngine;
using UnityEngine.Purchasing;

namespace DashingDuck.UI
{
    /// <summary>
    /// One coin pack card in the Get More Coins panel. Works like UI_ShopItem:
    /// the CodelessIAPButton makes the real store purchase and every IAP event is passed to IAPManager.
    /// </summary>
    public class UI_CoinPackItem : MonoBehaviour
    {
        [SerializeField] TMP_Text _coinsText;
        [SerializeField] TMP_Text _priceText;
        [SerializeField] private CodelessIAPButton _iapBtn;
        [SerializeField] private CoinPackSO _coinPackSo;

        public CoinPackSO CoinPack => _coinPackSo;

        async void OnEnable()
        {
            await UniTask.WaitUntil(() => IAPManager.Instance != null);
            if (!isActiveAndEnabled) return;
            SetUI_CoinPackItem();
        }

        void OnDisable()
        {
            if (IAPManager.Instance == null) return;

            _iapBtn.onProductFetched.RemoveAllListeners();
            _iapBtn.onProductFetchFailed.RemoveAllListeners();
            _iapBtn.onPurchaseFetched.RemoveAllListeners();
            _iapBtn.onOrderPending.RemoveAllListeners();
            _iapBtn.onOrderConfirmed.RemoveAllListeners();
            _iapBtn.onPurchaseFailed.RemoveAllListeners();
        }

        private void InitBindings()
        {
            _iapBtn.onProductFetched.RemoveAllListeners();
            _iapBtn.onProductFetchFailed.RemoveAllListeners();
            _iapBtn.onPurchaseFetched.RemoveAllListeners();
            _iapBtn.onOrderPending.RemoveAllListeners();
            _iapBtn.onOrderConfirmed.RemoveAllListeners();
            _iapBtn.onPurchaseFailed.RemoveAllListeners();

            // bind the function
            _iapBtn.onProductFetched.AddListener((arg) => { Debug.Log($"Coin product fetched"); IAPManager.Instance.HandleCoinProductFetched(arg, _coinPackSo); });
            _iapBtn.onProductFetchFailed.AddListener((arg1, arg2) => { IAPManager.Instance.HandleCoinProductFetchFailed(arg1, arg2, _coinPackSo); });
            _iapBtn.onPurchaseFetched.AddListener((arg) => { Debug.Log($"Coin purchase fetched"); IAPManager.Instance.HandleCoinPurchaseFetched(arg, _coinPackSo); });
            _iapBtn.onOrderPending.AddListener((arg) => { IAPManager.Instance.HandleCoinOrderPending(arg, _coinPackSo); });
            _iapBtn.onOrderConfirmed.AddListener((arg) => { Debug.Log($"Coin order confirmed"); IAPManager.Instance.HandleCoinOrderConfirmed(arg, _coinPackSo); });
            _iapBtn.onPurchaseFailed.AddListener((arg) => { IAPManager.Instance.HandleCoinPurchaseFailed(arg, _coinPackSo); });
        }

        public void SetUI_CoinPackItem()
        {
            if (_coinPackSo == null || _iapBtn == null) return;

            InitBindings();
            _iapBtn.productId = _coinPackSo.ProductID;

            _coinsText.text = _coinPackSo.ProductName;

            // now use the proper store pricing (keeps the panel price if the store has none yet)
            var iapInfo = IAPManager.Instance.GetIAPInfoByProductID(_coinPackSo.ProductID);
            if (!string.IsNullOrEmpty(iapInfo.ProductPrice))
                _priceText.text = iapInfo.ProductPrice;
        }
    }
}
