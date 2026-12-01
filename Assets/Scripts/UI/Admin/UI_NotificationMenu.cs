using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_NotificationMenu : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;

        [SerializeField] private TMP_InputField _inputField_notificationMsg;
        [SerializeField] private TMP_InputField _inputField_notificationTitle;
        [SerializeField] private TMP_InputField _inputField_frequency;


        public UnityEvent<NotificationData> OnAddUpdateNotification;
        [SerializeField] private Image _checkImg;

        private int _notificationID;

        private void Start()
        {
            _notificationID = -1;
        }


        private void OnDestroy()
        {
            OnAddUpdateNotification.RemoveAllListeners();
        }

        public void SetUI_NotificationMenu(bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }

            _scaleUI.Execute();
        }

        public void SetContent(NotificationData data)
        {
            _inputField_notificationMsg.text = data.NotificationMsg;
            _inputField_notificationTitle.text = data.NotificationTitle;
            _checkImg.enabled = data.IsActive;
            _notificationID = data.NotificationID;
        }

        public void OnClick_Add_Update()
        {
            OnAddUpdateNotification?.Invoke(new NotificationData()
            {
                IsActive = _checkImg.enabled,
                NotificationMsg = _inputField_notificationMsg.text,
                NotificationTitle = _inputField_notificationTitle.text,
                NotificationID = _notificationID == -1 ? UnityEngine.Random.Range(0, 1000) : _notificationID,
                Frequency = float.Parse(_inputField_frequency.text)
            });
        }

        public void OnClickIsActiveCheckBox()
        {
            _checkImg.enabled = !_checkImg.enabled;
        }
    }
}