using DashingDuck.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_ShopCategory : MonoBehaviour
    {
        public Image SelectedImg;

        public Action<UI_ShopCategory> ClickEvent;

        [SerializeField] private Button _btn;
        public TMP_Text ContentText;
        public ShopCategory Category;

        private void Start()
        {
            _btn.onClick.RemoveAllListeners();
            _btn.onClick.AddListener(() => { ClickEvent?.Invoke(this); });
        }


        public void EnableSelection()
        {
            SelectedImg.enabled = true;
        }

        public void DisableSelection()
        {
            SelectedImg.enabled = false;
        }
    }
}