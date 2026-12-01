using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_SingleBroadcastInfo : MonoBehaviour
    {
        public BroadcastPopupInfo CurrentBroadcastInfo { get; private set; }
        [SerializeField] private TMP_Text _broadcastText;

        public UnityEvent<UI_SingleBroadcastInfo> OnClickSingleBroadcastInfo;

        public void SetUI_SingleBroadcastInfo(BroadcastPopupInfo info)
        {
            this.CurrentBroadcastInfo = info;

            _broadcastText.text = info.BroadcastPopupMsg;
        }

        public void OnClickBroadcastBtn()
        {
            OnClickSingleBroadcastInfo?.Invoke(this);
        }

        private void OnDestroy()
        {
            OnClickSingleBroadcastInfo.RemoveAllListeners();
        }
    }
}