using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_MenuAvatar : MonoBehaviour
    {
      
        [SerializeField] private UI_Scale _scaleUI;
        public Action<UI_MenuAvatar> ClickEvent;
  


        private Sprite _mainSprite;
        private int _avatarID;
        public int GetAvatarID() => _avatarID;
        public Sprite GetAvatarSprite() => _mainSprite;

        [SerializeField] private Image _mainImg;

        public UnityEvent<Sprite, int> OnSelectAvatar;

        void Start()
        {
            //_scaleUI = GetComponent<UI_Scale>();
            EnableAvatar();
            //_btn = GetComponent<Button>();
            //_btn.onClick.AddListener(() => ClickEvent?.Invoke(this));
        }
        public void SetUI_MenuAvatar(Sprite sprite, int avatarID = 0)
        {
            this._avatarID = avatarID;
            _mainSprite = sprite;
            _mainImg.sprite = _mainSprite;
        }


        public void OnClickAvatar()
        {
            // main sprite and the avatar ID
            OnSelectAvatar?.Invoke(_mainSprite, _avatarID);
        }


        public void EnableAvatar()
        {
            _scaleUI.StartScaling();
        }

        public void DisableAvatar()
        {
            _scaleUI.StopScaling();
        }


        void OnDestroy()
        {
      

            OnSelectAvatar.RemoveAllListeners();
        }
    }

}