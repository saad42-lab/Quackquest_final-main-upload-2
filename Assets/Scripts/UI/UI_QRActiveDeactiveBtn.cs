using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_QRActiveDeactiveBtn : MonoBehaviour
    {
        public Button Btn;

        public TMP_Text ActiveDeactiveText;

        public void SetUI_ActiveDeactiveText(bool isActive)
        {
            ActiveDeactiveText.text = isActive ? "Active" : "Not Active";
        }
    }

}