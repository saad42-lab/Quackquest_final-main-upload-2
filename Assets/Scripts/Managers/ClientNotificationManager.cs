using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DashingDuck
{
    public class ClientNotificationManager : MonoBehaviour
    {
        public static ClientNotificationManager Instance;

        private bool _isLookingForUserUI = true;

        private void Awake()
        {
            if (Instance != null && Instance != this) Destroy(gameObject);
            else
            {
                Instance = this;
                DontDestroyOnLoad(this);
            }

            SceneManager.activeSceneChanged += HandleSceneChanged;
        }

        private void HandleSceneChanged(Scene scene1, Scene scene2)
        {
            if (scene2.name == "User")
            {
                _isLookingForUserUI = true;
                _notificatinPopupUI = UserUIManager.Instance.NotificationPopUI;
            }
            else
            {
                _isLookingForUserUI = false;
                _notificatinPopupUI = CitySimulatorUIManager.Instance.NotificationPopUI;
            }
        }

        // Notification
        private UI_NotificationPopup _notificatinPopupUI;


        private async void Start()
        {
            //await UniTask.WaitUntil(() => UserUIManager.Instance != null);
            //await UniTask.WaitUntil(() => UserUIManager.IsLoggedIn == true);

            //_notificatinPopupUI = UserUIManager.Instance.NotificationPopUI;
            await UniTask.WaitForSeconds(1.5f);
            _isLookingForUserUI = true;

            SetNotificationPopupContent();
        }

        /// <summary>
        /// Sets the popUp duck notification set by admin from the backend
        /// </summary>
        async void SetNotificationPopupContent()
        {
            _notificatinPopupUI = _isLookingForUserUI
                ? UserUIManager.Instance.NotificationPopUI
                : CitySimulatorUIManager.Instance.NotificationPopUI;

            var notificationModels = await SocialLoginManager.Instance.FetchNotificationModelData();

            if (notificationModels == null || notificationModels.Count == 0) return;

            List<NotificationData> notificationDataList = new List<NotificationData>();
            foreach (var model in notificationModels)
            {
                var data = JsonHelper.ToJson<NotificationData>(model.notificationData);
                notificationDataList.Add(data);
            }

            // get the first active notification
            var activeNotificationData = notificationDataList.FirstOrDefault(not => not.IsActive);

            if (activeNotificationData == null) return;

            // now this is the notification that we have to use
            int index = 0;
            while (true)
            {
                // when the scene is launched there's a 10 seconds delay
                if (index == 0)
                {
                    await UniTask.WaitForSeconds(10.0f);
                    _notificatinPopupUI.SetUI_NotificationPopup(activeNotificationData, true);
                    await _notificatinPopupUI.WaitForOk();
                    _notificatinPopupUI.ResetOK();
                    index++;
                }

                // now use frequency
                await UniTask.WaitForSeconds(activeNotificationData.Frequency);
                _notificatinPopupUI.SetUI_NotificationPopup(activeNotificationData, true);
                await _notificatinPopupUI.WaitForOk();
                _notificatinPopupUI.ResetOK();
                // index++;


                if (index >= 100)
                {
                    // enough
                    break;
                }
            }
        }
    }
}