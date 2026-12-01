using DashingDuck.Enums;
using DashingDuck.IAP;
using TMPro;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_SubscriptionOption : MonoBehaviour
    {
        [SerializeField] TMP_Text _mainText;
        [SerializeField] Button _monthlyBtn;
        [SerializeField] Button _yearlyBtn;
        [SerializeField] Button _cancelBtn;
        [SerializeField] Button _passBtn;

        [SerializeField] UI_Scale _scaleUI;


        public void SetUI_SubscriptioOption(string prompt, Action<SubscriptionType, bool> callback, bool display = true)
        {
            _mainText.text = prompt;

            if (display) _scaleUI.StartScaling();
            else { _scaleUI.StopScaling(); return; }

            // _monthlyBtn.onClick.RemoveAllListeners();
            // _yearlyBtn.onClick.RemoveAllListeners();
            // _cancelBtn.onClick.RemoveAllListeners();

            // var iapBtnMonthly = _monthlyBtn.GetComponent<CodelessIAPButton>();
            // iapBtnMonthly.onOrderConfirmed.RemoveAllListeners();
            // iapBtnMonthly.onPurchaseFailed.RemoveAllListeners();
            // iapBtnMonthly.onOrderConfirmed.AddListener((arg) =>
            // {
            //     IAPManager.Instance.HandleOrderCofnirmed(arg,null);
            //     callback?.Invoke(SubscriptionType.monthly, true); 
            // });
            // iapBtnMonthly.onPurchaseFailed.AddListener((arg) => { callback?.Invoke(SubscriptionType.monthly, false); });

            // var iapBtnYearly = _yearlyBtn.GetComponent<CodelessIAPButton>();
            // iapBtnYearly.onOrderConfirmed.RemoveAllListeners();
            // iapBtnYearly.onPurchaseFailed.RemoveAllListeners();
            // iapBtnYearly.onOrderConfirmed.AddListener((arg) => { callback?.Invoke(SubscriptionType.yearly, true); });
            // iapBtnYearly.onPurchaseFailed.AddListener((arg) => { callback?.Invoke(SubscriptionType.yearly, false); });

            var iapMonthlyBtn = _monthlyBtn.GetComponent<CodelessIAPButton>();
            var iapYearlyBtn = _yearlyBtn.GetComponent<CodelessIAPButton>();


            iapMonthlyBtn.onOrderConfirmed.RemoveAllListeners();
            iapMonthlyBtn.onPurchaseFailed.RemoveAllListeners();
            iapYearlyBtn.onOrderConfirmed.RemoveAllListeners();
            iapYearlyBtn.onPurchaseFailed.RemoveAllListeners();
            _passBtn.onClick.RemoveAllListeners();
            _passBtn.onClick.AddListener(() =>
            {
                callback?.Invoke(SubscriptionType.monthly, true);
                return;
            });


            iapMonthlyBtn.onOrderConfirmed.AddListener((arg) =>
            {
                Debug.Log($"Subscription working...");
                callback?.Invoke(SubscriptionType.monthly, true);
            });
            iapMonthlyBtn.onPurchaseFailed.AddListener((arg) =>
            {
                Debug.Log($"Subscription working...");
                callback?.Invoke(SubscriptionType.monthly, false);
            });

            iapYearlyBtn.onOrderConfirmed.AddListener((arg) =>
            {
                Debug.Log($"Subscription working...");
                callback?.Invoke(SubscriptionType.yearly, true);
            });
            iapYearlyBtn.onPurchaseFailed.AddListener((arg) =>
            {
                Debug.Log($"Subscription working...");
                callback?.Invoke(SubscriptionType.yearly, false);
            });

            _cancelBtn.onClick.AddListener(() => callback?.Invoke(SubscriptionType.none, false));
        }
    }

}