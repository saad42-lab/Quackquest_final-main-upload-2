using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_YesNoOption : MonoBehaviour
    {
        public UI_Scale ScaleUI;
        public TMP_Text MsgText;
        public Button YesBtn;
        public Button NoBtn;

        public void SetUI_Confirm(Action<bool> confirmEvent, string confirmMsg, bool display = false)
        {
            YesBtn.onClick.RemoveAllListeners();
            NoBtn.onClick.RemoveAllListeners();
            if (display)
            {
                ScaleUI.StartScaling();
                MsgText.text = confirmMsg;
                YesBtn.onClick.AddListener(() => confirmEvent?.Invoke(true));
                NoBtn.onClick.AddListener(() => confirmEvent?.Invoke(false));
            }
            else
            {
                ScaleUI.StopScaling();
            }
        }


    }

}