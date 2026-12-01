using TMPro;
using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_CustomIconMarkerHint : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        [SerializeField] private TMP_Text _hintText;

        public void SetUI_CustomIcoMarkerHint(CustomIconInfo info, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }

            _scaleUI.Execute();
            _hintText.text = info.Hint;
        }
    }
}