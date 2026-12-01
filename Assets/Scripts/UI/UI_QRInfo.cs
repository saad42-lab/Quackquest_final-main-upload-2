using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_QRInfo : MonoBehaviour
    {
        public TMP_Text QRNameText;
        public TMP_Text QRContentText;
        public TMP_Text ActiveDeactiveText;
        public Button DownloadQRbtn;
        public Button CancelBtn;

        public Color ActiveColor;
        public Color DeactiveColor;

        [SerializeField] private UI_Scale _scaleUI;

        public async void SetUI_QRInfo(QRData qrData)
        {
            _scaleUI.StartScaling();
            QRNameText.text = qrData.QRName;
            QRContentText.text = qrData.Content + "%";
            ActiveDeactiveText.text = qrData.IsActive ? "Currently active" : "Not active at the moment";

            if (qrData.IsActive) ActiveDeactiveText.color = ActiveColor;
            else ActiveDeactiveText.color = DeactiveColor;

            DownloadQRbtn.onClick.RemoveAllListeners();
            CancelBtn.onClick.RemoveAllListeners();

            CancelBtn.onClick.AddListener(() =>
            {
                _scaleUI.StopScaling();
            });

            DownloadQRbtn.onClick.AddListener(async () =>
   {

       // instead of downloading QR, let's send the png as en email
       // converyting to JSON
       var _loadingUI = UserUIManager.Instance.LoadingUI;
       _loadingUI.SetUI_Loading("Sending QR png as an email",true);
       string qrJSONData = JsonHelper.FromJson<QRData>(qrData);

       // now call the email sender function
       EmailSender.ShareQRPngViaEmail(qrJSONData, qrData.QRName);

       await UniTask.WaitForSeconds(2.5f);
       _loadingUI.SetUI_Loading("", false);

       return;
       var loadingUI = UserUIManager.Instance.LoadingUI;
       var confirmUI = UserUIManager.Instance.ConfirmUI;

       loadingUI.SetUI_Loading("Generating your QR... Please wait a few seconds.", true);

       // IMPORTANT:
       // If qrData is a QRData object → convert to JSON string
       string qrJson = JsonHelper.FromJson(qrData);

       var generatedTexture2D = QRManager.GenerateQrCode(qrJson);

       if (generatedTexture2D == null)
       {
           loadingUI.SetUI_Loading("Invalid QR content. Could not generate.", true);
           await UniTask.WaitForSeconds(2f);
           loadingUI.SetUI_Loading("", false);
           return;
       }


       await UniTask.Yield();

       loadingUI.SetUI_Loading("Saving QR to your gallery...", true);

       // UniTaskCompletionSource to wait for callback INSIDE anonymous function
       var tcs = new UniTaskCompletionSource<(bool success, string path)>();

       QRDownloadHelper.SaveQRCode(generatedTexture2D, qrData.QRName, (success, path) =>
       {
           tcs.TrySetResult((success, path));
       });

       // Wait until QR is actually saved
       var result = await tcs.Task;

       loadingUI.SetUI_Loading("", false);
       _scaleUI.StopScaling();

       if (result.success)
       {
#if UNITY_ANDROID && !UNITY_EDITOR
        confirmUI.SetUI_Confirm(
            _ => { },
            "Your QR PNG has been saved to your Gallery.\nAlbum: DashingDuck_QRs",
            true
        );
#elif UNITY_IOS && !UNITY_EDITOR
        confirmUI.SetUI_Confirm(
            _ => { },
            "Your QR PNG has been saved to your Photos.\nAlbum: DashingDuck_QRs",
            true
        );
#else
           confirmUI.SetUI_Confirm(
               _ => { },
               $"Your QR PNG has been downloaded!\n\n{result.path}",
               true
           );
#endif
       }
       else
       {
           confirmUI.SetUI_Confirm(
               _ => { },
               "QR save failed.\nPlease allow Gallery/Photos permission and try again.",
               true
           );
       }
   });

        }

        public void SetDownloadBtnState(bool enabled)
        {
            DownloadQRbtn.gameObject.SetActive(enabled);
        }

    }
}
