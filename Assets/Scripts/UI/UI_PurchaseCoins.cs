using Cysharp.Threading.Tasks;
using DashingDuck.IAP;
using DashingDuck.Scriptables;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    /// <summary>
    /// "Get More Coins" panel (InApp Coin Purchase design).
    /// Opened from the coin limit popup when a business has used its free coins.
    /// Each purchased coin allows the business to create one more treasure.
    /// </summary>
    public class UI_PurchaseCoins : MonoBehaviour
    {
        public Button BackBtn;

        private void Awake()
        {
            if (BackBtn != null)
            {
                BackBtn.onClick.RemoveListener(Close);
                BackBtn.onClick.AddListener(Close);
            }
        }

        async void OnEnable()
        {
            await UniTask.WaitUntil(() => IAPManager.Instance != null);
            if (!isActiveAndEnabled) return;

            IAPManager.Instance.OnCoinPurchaseSuccessful -= HandleCoinPurchaseSuccessful;
            IAPManager.Instance.OnCoinPurchaseFailed -= HandleCoinPurchaseFailed;
            IAPManager.Instance.OnCoinPurchaseSuccessful += HandleCoinPurchaseSuccessful;
            IAPManager.Instance.OnCoinPurchaseFailed += HandleCoinPurchaseFailed;
        }

        void OnDisable()
        {
            if (IAPManager.Instance == null) return;
            IAPManager.Instance.OnCoinPurchaseSuccessful -= HandleCoinPurchaseSuccessful;
            IAPManager.Instance.OnCoinPurchaseFailed -= HandleCoinPurchaseFailed;
        }

        public void Open()
        {
            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private async void HandleCoinPurchaseSuccessful(IAPInfo info, CoinPackSO coinPack)
        {
            Debug.Log($"Coin purchase successful, {coinPack.ProductID}");
            int coins = coinPack.Coins;

            var loadingUI = UserUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Adding your coins...", true);

            // save the coins in the backend (added to the coins the business already has)
            bool added = false;
            var email = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser?.Email;
            if (!string.IsNullOrEmpty(email))
                added = await SocialLoginManager.Instance.AddPurchasedTreasureCoins(email, coins);

            loadingUI.SetUI_Loading("", false);

            if (added)
            {
                Close();
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(null,
                    $"You bought {coins} coins. You can now create {coins} more treasures.", true, null, "Okay");
            }
            else
            {
                UserUIManager.Instance.ConfirmUI.SetUI_Confirm(null,
                    "Your purchase was successful, but we couldn't add the coins to your account. Please contact support.", true);
            }
        }

        private void HandleCoinPurchaseFailed(IAPInfo info, CoinPackSO coinPack)
        {
            Debug.LogError($"Coin purchase failed, {info.Message}");
            UserUIManager.Instance.ConfirmUI.SetUI_Confirm(null, info.Message, true);
        }
    }
}
