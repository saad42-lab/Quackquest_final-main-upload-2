using Cysharp.Threading.Tasks;
using DashingDuck.Admin;
using DashingDuck.UI;
using UnityEngine;

namespace DashingDuck.Admin
{
    public class UI_ViewUsers : MonoBehaviour
    {
        public UI_NormalUser NormalUserUIPrefab;
        public Transform PrefabParent;
        public UI_Scale ContentToOpen;

        private List<UI_NormalUser> _spawnedUsersList = new List<UI_NormalUser>();


        public void OnSeachBusinessUser(string newValue)
        {

            var searchedUsers = _spawnedUsersList.Where(user => user.GetUserModel().username.Contains(newValue) ||
             user.GetUserModel().username.ToLower() == newValue.ToLower()
             )?.ToList();

            if (searchedUsers != null && searchedUsers.Count > 0)
            {
                foreach (var user in _spawnedUsersList) user.gameObject.SetActive(false);
                foreach (var user in searchedUsers) user.gameObject.SetActive(true);
            }

            if (newValue == string.Empty) foreach (var user in _spawnedUsersList) user.gameObject.SetActive(true);
        }


        public async void OnClickViewUsers()
        {
            var loadingUI = AdminUIManager.Instance.LoadingUI;
            try
            {

                loadingUI.SetUI_Loading("Loading data...", true);

                

                foreach (var user in _spawnedUsersList) Destroy(user.gameObject);
                _spawnedUsersList.Clear();

                // now we need to load all the businesses and allow the options to edit/ban/delete the users

                var allUsers = await SocialLoginManager.Instance.FetchAllUsers();

                if (allUsers == null || allUsers.Count == 0)
                {
                    loadingUI.SetUI_Loading("Coudln't load data", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                ContentToOpen.StartScaling();
                loadingUI.SetUI_Loading("", false);

                foreach (var businessUser in allUsers)
                {
                    var newUserUI = Instantiate(NormalUserUIPrefab, PrefabParent);
                    newUserUI.SetUI_User(businessUser);
                    _spawnedUsersList.Add(newUserUI);
                }
            }
            catch (Exception e)
            {
                loadingUI.SetUI_Loading("Coudln't load data", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                Debug.Log($"Opening normal users error => {e.Message}");
            }
        }

        public void OnClickClose()
        {
            ContentToOpen.StopScaling();

            foreach (var businessUser in _spawnedUsersList) Destroy(businessUser.gameObject);
            _spawnedUsersList.Clear();
        }
    }

}