using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_BroadcastSetup : MonoBehaviour
    {
        public TMP_InputField InputField_BroadcasterName;
        public TMP_InputField InputField_BroadcastMsg;
        public TMP_InputField InputField_BroadcastFrequency;
        public TMP_Text BroadcastTitleText;

        [SerializeField] private Button _broadcastBtn;
        [SerializeField] private UI_Scale _scaleUI;


        [SerializeField] private Image _checkImg;
        [SerializeField] private Image _uploadingFileImg;
        public Image GetUploadingFileImg() => _uploadingFileImg;

         [SerializeField] private Image _uploadingFileImgSecondary;
        public Image GetUploadingFileImgSecondary() => _uploadingFileImgSecondary;


        private void Start()
        {
            _checkImg.enabled = true;
            _broadcastBtn.onClick.RemoveAllListeners();
        }

        public void SetUI_BroadcastSetup(Action<BroadcastPopupInfo> confirmEvent, string confirmMsg,
            bool display = false)
        {
            BroadcastTitleText.text = confirmMsg;
            if (display) _scaleUI.Execute();
            else
            {
                _scaleUI.Undo();
                SetDefault();
                return;
            }


            _broadcastBtn.onClick.RemoveAllListeners();
            _broadcastBtn.onClick.AddListener(() =>
            {
                Debug.Log($"Broadcast button clicked");
                var frequency = InputField_BroadcastFrequency.text;
                var broadcastMsg = InputField_BroadcastMsg.text;
                var broadcasterName = InputField_BroadcasterName.text;

                // check for incorrect frequency text inside the inputfield
                if (int.TryParse(frequency, out var result) == false)
                {
                    SetDefault();
                    return;
                }

                // now it's time to invoke the event 
                confirmEvent?.Invoke(new BroadcastPopupInfo()
                {
                    BroadcastPopupFrequency = int.Parse(frequency),
                    BroadcastPopupMsg = broadcastMsg,
                    BroadcasterNickname = broadcasterName,
                    DisplayBroadcasterNickname = _checkImg.enabled
                });
            });
        }


        public void OnClickShowBroadcasterName()
        {
            _checkImg.enabled = !_checkImg.enabled;
        }

        void SetDefault()
        {
            InputField_BroadcasterName.text = string.Empty;
            InputField_BroadcastFrequency.text = string.Empty;
            InputField_BroadcastMsg.text = string.Empty;
        }
    }
}