using DashingDuck.Business;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public enum NavigationType{profile, shop, graph, map}
    public class UI_BusinessNavigationBtn : MonoBehaviour
    {
        private Button _btn;
        [SerializeField] private UI_Scale _scaleUI;

        public NavigationType CurrentNavigationType;



        public Action<UI_BusinessNavigationBtn> ClickEvent;

        public UI_BusinessSection RespectiveSection;


        /// <summary>
        /// e.g the navigation for the profile can only be changed when the user has entered all the information in the required field so only then he can move forward to next section
        /// </summary>

        [Tooltip("e.g the navigation for the profile can only be changed when the user has entered all the information in the required field so only then he can move forward to next section")]
        public bool IsContentCleared = false;
        public bool CanUploadData = false;


        void Start()
        {
            _btn = GetComponent<Button>();
            _btn.onClick.AddListener(() =>
            {
                //if (IsContentCleared == false) return;
                ClickEvent?.Invoke(this);
            });
        }


        public void EnableNavigation()
        {
            _scaleUI.StartScaling();
        }

        public void DisableNavigation()
        {
            _scaleUI.StopScaling();
        }


        void OnDestroy()
        {
            _btn.onClick.RemoveAllListeners();
        }
    }

}