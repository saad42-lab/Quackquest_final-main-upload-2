using UnityEngine;
using System;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;
using TMPro;

namespace DashingDuck.UI
{
    public class UI_ScannedQR : MonoBehaviour
    {
        private QRData _qrData;
        public QRData GetQRData() => _qrData;

        public TMP_Text QRShopNameText;
        public TMP_Text QRContentText;

        public Button RedeemBtn;
        public Image AlreadyRedeemedCover;
        public async void SetUI_ScannedQR(UserScanInfo previousScanInfo)
        {
            var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();

            if (previousScanInfo.IsRedeemed) AlreadyRedeemedCover.gameObject.SetActive(true);
            else AlreadyRedeemedCover.gameObject.SetActive(false);
            
            QRData qrData = previousScanInfo.ObtainedQRData;

            QRShopNameText.text = qrData.QRName;
            QRContentText.text = qrData.Content + "%";



            this._qrData = qrData;

            RedeemBtn.onClick.RemoveAllListeners();
            RedeemBtn.onClick.AddListener(async () =>
            {
                // now we need to redeem it and do the following
                /*
                1- remove it from the user's model 
                2- edit the info inside the business user model
                */

                if (previousScanInfo.IsRedeemed)
                {
                    //RedeemBtn.interactable = false;
                    loadingUI.SetUI_Loading("You have already redeemed this QR...", true);
                    await UniTask.WaitForSeconds(2.5f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }


                loadingUI.SetUI_Loading($"Redeeming {qrData.QRName}...", true);

                UserScanInfo scanInfo = new UserScanInfo
                {
                    ObtainedQRData = qrData,
                    ScannedAtUtc = DateTime.UtcNow.ToString("o"), // "o" = ISO 8601 format
                    IsRedeemed = true,
                    ScannerEmail = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email,
                    ScannerUsername = SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email)
                };

                var redeemResult = await SocialLoginManager.Instance.Redeem(qrData, scanInfo);

                if (redeemResult.IsRedeemed)
                {
                    SetUI_ScannedQR(scanInfo);

                    loadingUI.SetUI_Loading("REDEEMeD!!", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                }
                else
                {
                    loadingUI.SetUI_Loading(redeemResult.ReturnMsg, true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                }

            });

        }
    }

}
