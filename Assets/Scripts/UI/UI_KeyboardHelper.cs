using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_KeyboardHelper : MonoBehaviour
    {
        [SerializeField] private Image _background;
        [SerializeField] private TMP_Text _helperText;
        
        private TouchScreenKeyboard _keyboard;
        private bool _isKeyboardVisible = false;
        
        void Update()
        {
            // Case 1: If keyboard is open, detect its visibility
            if (TouchScreenKeyboard.visible)
            {
                if (!_isKeyboardVisible)
                {
                    _isKeyboardVisible = true;
                    Debug.Log("📱 Keyboard opened");
                    EditKeyboard();
                }
            }
            else
            {
                if (_isKeyboardVisible)
                {
                    _isKeyboardVisible = false;
                    Debug.Log("⌨️ Keyboard closed");
                    DisableKeyboard();
                }
            }
        }


        private void EditKeyboard()
        {
            _background.enabled = true;
            _helperText.text = _keyboard.text;
        }

        private void DisableKeyboard()
        {
            _background.enabled = false;
        }
        
    }

}