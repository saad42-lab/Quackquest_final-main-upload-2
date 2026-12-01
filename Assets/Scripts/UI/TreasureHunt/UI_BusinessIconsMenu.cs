using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_BusinessIconsMenu : MonoBehaviour
    {
        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] UI_MenuAvatar _menuAvatarUIPrefab;
        [SerializeField] Transform _avatarParent;  // to spawn into



        List<UI_MenuAvatar> _spawnedAvatarsList = new List<UI_MenuAvatar>();

        public Button SetBtn;
        public void SetUI_BusinessIconsMenu(Sprite[] icons, Action<Sprite, int> avatarSelectedCallback, bool display = false)
        {
            if (display == false)
            {
                _scaleUI.StopScaling();
                return;
            }


            int index = 0;
            _scaleUI.StartScaling();

            foreach (var avatar in _spawnedAvatarsList) Destroy(avatar.gameObject);
            _spawnedAvatarsList.Clear();

            // spawn the sprites with image prefabs
            foreach (var icon in icons)
            {
                var newAvatar = Instantiate(_menuAvatarUIPrefab, _avatarParent);
                newAvatar.SetUI_MenuAvatar(icon, index);

                index++;

                _spawnedAvatarsList.Add(newAvatar);

                newAvatar.EnableAvatar();

                newAvatar.OnSelectAvatar.AddListener((sprite, index) =>
                {
                    
                    SetBtn.onClick.AddListener(() =>
                    {
                        // use the callback
                        avatarSelectedCallback?.Invoke(sprite, index);

                        _scaleUI.StopScaling();

                    });
                    
                });
            }
        }


        public void OnClick_Close()
        {
            _scaleUI.StopScaling();
        }
    }

}