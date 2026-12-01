using DashingDuck.UI;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Business
{
    public class UI_BusinessAvatarMenu : MonoBehaviour
    {
        private UI_Scale _scaleUI;
        [SerializeField] private Image _mainProfileSelected;

        void Start()
        {
            _scaleUI = GetComponent<UI_Scale>();
        }
        public void OpenMenu()
        {
            _scaleUI.StartScaling();
        }

        public void SetUI_MainProfile(Sprite sprite)
        {
            _mainProfileSelected.sprite = sprite;
        }


        public void CloseMenu()
        {
            _scaleUI.StopScaling();
        }
    }

}