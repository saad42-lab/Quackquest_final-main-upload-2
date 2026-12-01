using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using Mapbox.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System;

namespace DashingDuck
{
    public class UI_BusinessQR : MonoBehaviour
    {
        private QRData _qrData;

        public TMP_Text QRNameText;
        public TMP_Text QRIndexText;
        public UI_QRActiveDeactiveBtn QRActiveDeactiveBtn;
        public Button QRInfoBtn;

        public Button GetMainQrBtn => QRInfoBtn;
        public async void SetUI_QR(QRData qrData, int index, Action activeDeactiveBtnCallback)
        {
            _qrData = qrData;

            QRNameText.text = qrData.QRName + " "+ qrData.Content + "%";
            QRIndexText.text = index.ToString();

            QRActiveDeactiveBtn.SetUI_ActiveDeactiveText(qrData.IsActive);

            QRActiveDeactiveBtn.Btn.onClick.RemoveAllListeners();
            QRActiveDeactiveBtn.Btn.onClick.AddListener(async () =>
            {
                // instead its the best approach to edit the data for this qr here
                var loadingUI = UserUIManager.Instance.LoadingUI;


                string msg = qrData.IsActive ? $"Deactivating QR '{qrData.QRName}'" : $"Activating QR '{qrData.QRName}'";

                loadingUI.SetUI_Loading(msg, true);

                var responseModel = await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

                if (responseModel != null)
                {
                    var qrList = JsonHelper.ToJsonList<QRData>(responseModel.qrData);

                    // fetch the qr that matches this one
                    var thisQr = qrList.Where(qr => qr.QRName == qrData.QRName)?.FirstOrDefault();

                    if (thisQr != null)
                    {
                        thisQr.IsActive = !thisQr.IsActive;

                        // now save it up back again, and only update this if the updating to the supabase is successful
                        var backToJsonStringList = JsonHelper.FromJsonList<QRData>(qrList);

                        responseModel.qrData = backToJsonStringList;

                        var isUploaded = await SocialLoginManager.Instance.UploadBusinessUserData(responseModel, false);
                        if (isUploaded)
                        {
                            SetUI_QR(thisQr, int.Parse(QRIndexText.text), () => { });
                            loadingUI.SetUI_Loading("", false);
                        }
                        else
                        {
                            loadingUI.SetUI_Loading("QR Error...", true);
                            await UniTask.WaitForSeconds(2.0f);
                            loadingUI.SetUI_Loading("", false);
                        }
                    }
                    else
                    {
                        loadingUI.SetUI_Loading("QR Error...", true);
                        await UniTask.WaitForSeconds(2.0f);
                        loadingUI.SetUI_Loading("", false);
                    }
                }
                else
                {
                    loadingUI.SetUI_Loading("QR Error...", true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                }
            });


            QRInfoBtn.onClick.RemoveAllListeners();
            QRInfoBtn.onClick.AddListener(() =>
            {
                // show the qr info

                if (BusinessUIManager.Instance != null)
                {
                    var qrInfoUI = UserUIManager.Instance.QRInfoUI;

                    qrInfoUI.SetUI_QRInfo(qrData);
                }



                // var confirmUI = UserUIManager.Instance.ConfirmUI;
                // string activeDeactiveMsg = qrData.IsActive ? "Currently Active" : "Inactive at the moment";

                // string qrInfoMsg =
                //     $"QR Name  <b>{qrData.QRName}</b>\n\n" +
                //     $"QR Discount  <b>{qrData.Content}%</b>\n\n" +
                //     $"<b>{activeDeactiveMsg}</b>";

                // confirmUI.SetUI_Confirm(isConfirmed =>
                // {

                // }, qrInfoMsg, true);
            });

        }

        public void SetBtnState(bool enabled = true)
        {
            QRActiveDeactiveBtn.gameObject.SetActive(enabled);
        }
    }

}