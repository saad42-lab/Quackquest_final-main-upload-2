using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.AI;

namespace DashingDuck.Admin
{
    public class UI_ViewBusinesses : MonoBehaviour
    {

        public UI_BusinessUser BusinessUserUIPrefab;
        public Transform PrefabParent;
        public UI_Scale ContentToOpen;

        private List<UI_BusinessUser> _spawnedBusinessUsersList = new List<UI_BusinessUser>();


        public void OnSeachBusinessUser(string newValue)
        {

            var searchedUsers = _spawnedBusinessUsersList
                    .Where(user => user.GetBusinessUserModel().businessName.ToLower().Contains(newValue.ToLower()) ||
                   user.GetBusinessUserModel().businessName.ToLower() == newValue.ToLower())
                    .ToList();


            if (searchedUsers != null && searchedUsers.Count > 0)
            {
                foreach (var user in _spawnedBusinessUsersList) user.gameObject.SetActive(false);
                foreach (var user in searchedUsers) user.gameObject.SetActive(true);
            }

            if (newValue == string.Empty) foreach (var user in _spawnedBusinessUsersList) user.gameObject.SetActive(true);
        }

        public async void OnClickViewBusinesses()
        {
            var loadingUI = AdminUIManager.Instance.LoadingUI;

            try
            {
                loadingUI.SetUI_Loading("Loading data...", true);



                foreach (var businessUser in _spawnedBusinessUsersList) Destroy(businessUser.gameObject);
                _spawnedBusinessUsersList.Clear();

                // now we need to load all the businesses and allow the options to edit/ban//view/delete the users

                var allBusinessUsers = await SocialLoginManager.Instance.FetchAllBusinessUsers();

                if (allBusinessUsers == null || allBusinessUsers.Count == 0)
                {
                    loadingUI.SetUI_Loading("Coudln't load data", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                ContentToOpen.StartScaling();
                loadingUI.SetUI_Loading("", false);

                foreach (var businessUser in allBusinessUsers)
                {
                    var newBusinessUserUI = Instantiate(BusinessUserUIPrefab, PrefabParent);
                    newBusinessUserUI.SetUI_BusinessUser(businessUser);

                    _spawnedBusinessUsersList.Add(newBusinessUserUI);
                }
            }
            catch (Exception e)
            {
                loadingUI.SetUI_Loading("Coudln't load data", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
                Debug.Log($"Opening normal users error => {e.Message}");
                Debug.Log($"Opening business users error => {e.Message}");
            }
        }


        public void OnClickClose()
        {
            ContentToOpen.StopScaling();

            foreach (var businessUser in _spawnedBusinessUsersList) Destroy(businessUser.gameObject);
            _spawnedBusinessUsersList.Clear();
        }

    }
}
