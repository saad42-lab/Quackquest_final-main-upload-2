using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck
{
    public class UI_UserHelp : MonoBehaviour
    {
        [SerializeField] private TMP_Text _helpText;
       
        [SerializeField] private UI_Scale _scaleUI;
        [SerializeField] private Button _confirmBtn;

        public GameObject HandGestureShop;
        public GameObject HandGestureMap;
        public GameObject HandGestureGraph;
        
        
        
        public void SetUI_UserHelp(string msg, NavigationType navType)
        {
            

            if (PlayerPrefs.HasKey("isNavigationDone")) return;
            
            _scaleUI.StartScaling();
            _helpText.text = msg;

            if (navType == NavigationType.profile)
            {
                HandGestureShop.SetActive(true);
                HandGestureMap.SetActive(false);
                HandGestureGraph.SetActive(false);
            }
            else if (navType == UI.NavigationType.shop)
            {
                HandGestureShop.SetActive(false);
                HandGestureMap.SetActive(true);
                HandGestureGraph.SetActive(false);
            }
            else if (navType == UI.NavigationType.map)
            {
                HandGestureShop.SetActive(false);
                HandGestureMap.SetActive(false);
                HandGestureGraph.SetActive(false); // no hand on the graph icon
                
                PlayerPrefs.SetInt("isNavigationDone",1);
                PlayerPrefs.Save();
            }
            
            
            _confirmBtn.onClick.RemoveAllListeners();
            _confirmBtn.onClick.AddListener(() =>
            {
                _scaleUI.StopScaling();
            });
        }
    }
}