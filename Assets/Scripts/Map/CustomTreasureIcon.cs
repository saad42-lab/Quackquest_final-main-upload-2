using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    /// <summary>
    /// Similar to Custom admin icons and custom shop icons on the map, this represents the treasures made by the business owners in Florida
    /// </summary>
    public class CustomTreasureIcon : MonoBehaviour
    {
        private TreasureInfo _treasureInfo;
        [SerializeField] Image _treasureImg;  // the main icon, we can fetch the animator to animate it differently than the rest of the icons on the map too
        [SerializeField] Image _treasureShadowImg;


        public UnityEvent<TreasureInfo, Texture2D> OnClickEvent;


        public TreasureInfo GetTreasureInfo() => _treasureInfo;


        public void SetCustomTreasureIcon(TreasureInfo info, Sprite sprite)
        {
            _treasureInfo = info;
            _treasureImg.sprite = sprite;
            _treasureShadowImg.sprite = sprite;
        }



        // clickables
        public void OnClick_TreasureIcon()
        {
            // when clicked on this icon, we can't show the QR because this is the fun part, he can only see the treasure info and the image or any other information
            OnClickEvent?.Invoke(_treasureInfo, _treasureImg.sprite.texture);
        }
    }

}