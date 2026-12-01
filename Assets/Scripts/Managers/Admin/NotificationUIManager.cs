using Cysharp.Threading.Tasks;
using DashingDuck.Admin;
using UnityEngine;
using UnityEngine.Playables;

namespace DashingDuck.UI
{
    public class NotificationUIManager : MonoBehaviour
    {
        [SerializeField] private UI_NotificationMenu _notificationMenuUI;
        [SerializeField] private UI_Scale _notificationSectionUI;
        [SerializeField] private UI_SingleNotification _singleNotificationUIPrefab;
        [SerializeField] private Transform _singleNotificationParent;


        private List<UI_SingleNotification> _spawnedNotificationsList = new List<UI_SingleNotification>();

        [SerializeField] private int _maxNotificationsAllowed = 3;
        [SerializeField] private int _totalNotificationsSetAlready = 1;


        private bool _isAddingNew = false;

        public void OnClickBackBtnFromSection()
        {
            foreach (var noti in _spawnedNotificationsList)
                if (noti != null)
                    Destroy(noti.gameObject);

            _notificationSectionUI.Undo();
        }


        public void OnClickAdd_UpdateMain()
        {
            if (_totalNotificationsSetAlready >= _maxNotificationsAllowed)
            {
                var confirmUI = AdminUIManager.Instance.ConfirmUI;
                confirmUI.SetUI_Confirm(isConfirmed => { },
                    $"You have already set {_maxNotificationsAllowed} notifications, you can modify the current ones instead...",
                    true);
                return;
            }

            _notificationMenuUI.SetUI_NotificationMenu(true);
            //_notificationMenuUI.SetContent(null);

            _isAddingNew = true;

            _notificationMenuUI.OnAddUpdateNotification.AddListener(HandleOnClickAddUpdateNotificationNew);
        }


        public async void OnClickViewNotifications()
        {
            // open the notification section, just open the menu that's it and load if there are any notifications
            var loadingUI = AdminUIManager.Instance.LoadingUI;
            loadingUI.SetUI_Loading("Loading notifications...", true);

            // load notifications
            var notificationModelsList = await SocialLoginManager.Instance.FetchNotificationModelData();

            _totalNotificationsSetAlready = notificationModelsList.Count;

            if (notificationModelsList == null) _totalNotificationsSetAlready = 0;

            if (notificationModelsList == null || notificationModelsList.Count == 0)
            {
                Debug.LogError("Couldn't load notifications");
                loadingUI.SetUI_Loading("No notifcations found...", true);
                await UniTask.WaitForSeconds(2.5f);
                loadingUI.SetUI_Loading("", false);
                _notificationSectionUI.Undo();
                //return;
            }

            _notificationSectionUI.Execute();


            if (notificationModelsList != null && notificationModelsList.Count > 0)
            {
                loadingUI.SetUI_Loading("", false);
                foreach (var model in notificationModelsList)
                {
                    var data = JsonHelper.ToJson<NotificationData>(model.notificationData);
                    var newNotificationUI = Instantiate(_singleNotificationUIPrefab, _singleNotificationParent);
                    newNotificationUI.SetUI_SingleNotification(data);

                    _spawnedNotificationsList.Add(newNotificationUI);

                    newNotificationUI.OnClickNotificationEvent.AddListener(HandleOnClickSingleNotification);
                }
            }
        }

        void HandleOnClickSingleNotification(UI_SingleNotification singleNotification)
        {
            // now here we need to open the notification menu
            _notificationMenuUI.SetUI_NotificationMenu(true);
            _notificationMenuUI.SetContent(singleNotification.CurrentNotificationData);

            _isAddingNew = false;

            _notificationMenuUI.OnAddUpdateNotification.AddListener(HandleOnClickAddUpdateNotification);
        }

        /// <summary>
        /// When adding a new notification model
        /// </summary>
        /// <param name="data"></param>
        async void HandleOnClickAddUpdateNotificationNew(NotificationData data)
        {
            Debug.Log($"Final notification update new");
            if (_isAddingNew == false) return;


            var loadingUI = AdminUIManager.Instance.LoadingUI;
            var confirmUI = AdminUIManager.Instance.ConfirmUI;

            loadingUI.SetUI_Loading("Uploading notification...", true);

            // here we need to fetch all rows then delete them and then upload new
            var notificationModels = await SocialLoginManager.Instance.FetchNotificationModelData();

            // uploading a new one
            var uploadingModel = new NotificationModel()
            {
                notificationData = JsonHelper.FromJson<NotificationData>(data)
            };

            bool hasUpdated = await SocialLoginManager.Instance.UpdateNotificationModelData(uploadingModel, true);

            if (!hasUpdated)
            {
                loadingUI.SetUI_Loading("Couldn't upload notification, try again in a few mins...", true);
                await UniTask.WaitForSeconds(2.0f);
                loadingUI.SetUI_Loading("", false);
                Debug.LogError($"Notification uploading error...");
                return;
            }

            loadingUI.SetUI_Loading("", false);
            confirmUI.SetUI_Confirm(isConfirmed =>
                {
                    _notificationMenuUI.SetUI_NotificationMenu(false);
                    _notificationMenuUI.OnAddUpdateNotification.RemoveListener(
                        HandleOnClickAddUpdateNotificationNew);
                },
                "Notification uploaded...", true);
        }

        async void HandleOnClickAddUpdateNotification(NotificationData data)
        {
            Debug.Log($"Final notification update");
            if (_isAddingNew) return;

            var loadingUI = AdminUIManager.Instance.LoadingUI;
            var confirmUI = AdminUIManager.Instance.ConfirmUI;

            loadingUI.SetUI_Loading("Uploading notification...", true);

            var notificationModels = await SocialLoginManager.Instance.FetchNotificationModelData();

            // find and update the matching model BEFORE deleting anything
            bool hasFoundAnExistingModel = false;
            foreach (var model in notificationModels)
            {
                var modelData = JsonHelper.ToJson<NotificationData>(model.notificationData);
                if (modelData.NotificationID == data.NotificationID)
                {
                    hasFoundAnExistingModel = true;
                    Debug.Log(
                        $"Got the update, model: {model.notificationData}, incoming: {JsonHelper.FromJson<NotificationData>(data)}");
                    model.notificationData = JsonHelper.FromJson<NotificationData>(data);
                    break;
                }
            }

            // bail out early if no match found — don't delete anything
            if (!hasFoundAnExistingModel)
            {
                loadingUI.SetUI_Loading("Notification not found, couldn't update...", true);
                await UniTask.WaitForSeconds(2.0f);
                loadingUI.SetUI_Loading("", false);
                Debug.LogError($"No matching notification found for update.");
                return;
            }

            // only delete AFTER we confirmed a match exists
            bool areRowsDeleted = await SocialLoginManager.Instance.DeleteNotificationModels();
            if (!areRowsDeleted)
            {
                loadingUI.SetUI_Loading("", false);
                return;
            }

            bool hasUpdated = true;
            foreach (var newModel in notificationModels)
            {
                bool isUpdatingSingle = await SocialLoginManager.Instance.UpdateNotificationModelData(newModel, true);
                if (isUpdatingSingle == false)
                {
                    hasUpdated = false;
                    break;
                }
            }

            if (!hasUpdated)
            {
                loadingUI.SetUI_Loading("Couldn't upload notification, try again in a few mins...", true);
                await UniTask.WaitForSeconds(2.0f);
                loadingUI.SetUI_Loading("", false);
                Debug.LogError($"Notification uploading error...");
                return;
            }

            loadingUI.SetUI_Loading("", false);
            confirmUI.SetUI_Confirm(isConfirmed =>
                {
                    _notificationMenuUI.SetUI_NotificationMenu(false);
                    _notificationMenuUI.OnAddUpdateNotification.RemoveListener(HandleOnClickAddUpdateNotification);
                },
                "Notification uploaded...", true);
        }
    }
}