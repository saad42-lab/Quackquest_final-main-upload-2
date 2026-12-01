using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_SoundMenu : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;

        public void SetUI_SoundMenU(bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }
            
            _scaleUI.Execute();
            
        }


        public void OnClickSoundMenu()
        {
            Camera.main.GetComponent<MapCamera2>().enabled = false;
        }

        public void OnCloseSoundMenu()
        {
            Camera.main.GetComponent<MapCamera2>().enabled = true;
        }
    }

}