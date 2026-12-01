using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace DashingDuck.UI
{
    public class UI_SingleNotification : MonoBehaviour
    {
        [SerializeField] private TMP_Text _notificationTitleText;
        public NotificationData CurrentNotificationData;

        public UnityEvent<UI_SingleNotification> OnClickNotificationEvent;

        public void SetUI_SingleNotification(NotificationData data)
        {
            CurrentNotificationData = data;
            _notificationTitleText.text = data.NotificationTitle;
        }

        private void OnDestroy()
        {
            OnClickNotificationEvent.RemoveAllListeners();
        }


        public void OnClickNotification()
        {
            OnClickNotificationEvent?.Invoke(this);
        }
    }
}