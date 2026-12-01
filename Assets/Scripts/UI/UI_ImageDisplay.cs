using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_ImageDisplay : MonoBehaviour
    {
        [SerializeField] Image _img;

        [SerializeField] UI_Scale _scaleUI;

        public void SetUI_ImageDisplay(BroadcastPopupInfo info, Texture2D texture, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                _img.enabled = false;
                return;
            }

            _scaleUI.Execute();
            _img.enabled = true;
            _img.sprite = Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );

            _img.preserveAspect = true;
        }


    }

}