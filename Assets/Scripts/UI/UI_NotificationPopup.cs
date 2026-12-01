using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace DashingDuck.UI
{
    public enum CurrentPopupState
    {
        displayed,
        hidden
    }

    public class UI_NotificationPopup : MonoBehaviour
    {
        [SerializeField] private TMP_Text _notificationTitleText;
        [SerializeField] private TMP_Text _notificationMsgText;

        [SerializeField] private UI_Scale _scaleUI;
        public CurrentPopupState PopupState;

        private bool _isOkClicked = false;

        // private void OnEnable()
        // {
        //     _swipeDetector.OnSwipeUp.AddListener(HandleSwipeUp);
        // }
        //
        // private void OnDisable()
        // {
        //     _swipeDetector.OnSwipeUp.RemoveListener(HandleSwipeUp);
        // }

        public void OnClickOk()
        {
            _scaleUI.Undo();
            PopupState = CurrentPopupState.hidden;
            _isOkClicked = true;
        }

        public async Task<bool> WaitForOk()
        {
            await UniTask.WaitUntil(() => _isOkClicked == true);
            return true;
        }

        public void ResetOK()
        {
            _isOkClicked = true;
        }

        public void SetUI_NotificationPopup(NotificationData data, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                PopupState = CurrentPopupState.hidden;
                return;
            }

            _scaleUI.Execute();
            PopupState = CurrentPopupState.displayed;
            _notificationTitleText.text = data.NotificationTitle;
            _notificationMsgText.text = data.NotificationMsg;
        }

        public async UniTask DisableScreen(float waitTime = 5.0f)
        {
            await UniTask.WaitForSeconds(waitTime);
            if (PopupState == CurrentPopupState.hidden) return;
            _scaleUI.Undo();
        }
    }
}