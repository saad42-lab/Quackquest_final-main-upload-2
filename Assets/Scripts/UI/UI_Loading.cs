using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_Loading : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        public TMP_Text LoadingText;
        public GameObject loadingBar;
        public Image loadingBarImage;


        public void SetUI_Loading(string loadingMsg, bool displayLoading = true ,bool loadingBarDisplay = false,float count=0)
        {
            if (this == null)
                return;

            if (displayLoading)
            {
                if (_scaleUI != null)
                    _scaleUI.StartScaling();
                if (LoadingText != null)
                    LoadingText.text = loadingMsg;
            }
            else
            {
                if (_scaleUI != null)
                    _scaleUI.StopScaling();
            }

            if (loadingBarDisplay)
            {
                if (loadingBar != null)
                    loadingBar.SetActive(true);
                if (loadingBarImage != null)
                    loadingBarImage.fillAmount = count;
            }
            else
            {
                if (loadingBar != null)
                    loadingBar.SetActive(false);
            }
        }
    }

}