using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_TreasureHuntMenu : MonoBehaviour
    {
        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] TMP_Text _mainTitleText;

        [SerializeField] Button _addTreasureHuntBtn;

        


        public UnityEvent OnClickAddTreasureHuntEvent;


        public void SetUI_TreasureHuntMenu(string mainTitleText, bool display = false)
        {
            if (!display)
            {
                _scaleUI.StopScaling();
                return;
            }

            _scaleUI.StartScaling();
            _mainTitleText.text = mainTitleText;

            _addTreasureHuntBtn.onClick.RemoveAllListeners();
            _addTreasureHuntBtn.onClick.AddListener(OnClickAddTreasureHunt);


        }


        private void OnClickAddTreasureHunt()
        {
            // now when we reach here we need to use the same technique as we were using in the admin side
            // use the canvasgroup to hide it and then enable the map and use a touch to check a location

            // getting the main canvas group and hiding it

            OnClickAddTreasureHuntEvent?.Invoke();
            

        }
    }

}