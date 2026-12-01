using Cysharp.Threading.Tasks;
using DashingDuck.Enums;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class UI_NormalUser : MonoBehaviour
    {
        [SerializeField] TMP_Text _userNameText;
        [SerializeField] private Button _btn;

        private UserModel _userModel;
        public UserModel GetUserModel()=>_userModel;
        public void SetUI_User(UserModel model)
        {
            _userNameText.text = model.username;

            var fieldConfirmUI = AdminUIManager.Instance.FieldConfirmUI;
            var loadingUI = AdminUIManager.Instance.LoadingUI;

            this._userModel = model;

            _btn.onClick.RemoveAllListeners();
            _btn.onClick.AddListener(() =>
            {
                // now we need to provide another small UI which contains 2 buttons BAN/DELETE
                var adminOptionUI = AdminUIManager.Instance.AdminOptionUI;
                adminOptionUI.SetUI_AdminOption(model.username, adminActionTaken =>
               {
                   // now at this place the admin has either banned/deleted the user
                   if (adminActionTaken == AdminAction.deleted)
                   {
                       // delete this business/normal user
                   }
                   else if (adminActionTaken == AdminAction.banned)
                   {
                       // at this place we can prompt the user to ask for a ban reason which will be displayed to the one who got banned
                       fieldConfirmUI.SetUI_Confirm(async (isConfirmed, reasonToBan) =>
                       {
                           loadingUI.SetUI_Loading("Doing action...", true);

                           // ban this business/normal user
                           // now make a new ban info and update this business user
                           BannedInfo bannedInfo = new BannedInfo
                           {
                               IsBanned = true,
                               ActionReason = reasonToBan
                           };

                           model.bannedInfo = JsonHelper.FromJson<BannedInfo>(bannedInfo);

                           // now upload this to supabase
                           bool isUserUpdated = await SocialLoginManager.Instance.UpdateUserTable(model, false);

                           if (isUserUpdated)
                           {
                               loadingUI.SetUI_Loading($"'{model.username}' is banned", true);
                               await UniTask.WaitForSeconds(2.0f);
                               loadingUI.SetUI_Loading("", false);
                           }
                           else
                           {
                               loadingUI.SetUI_Loading($"Couldn't perform the operation, try again in a few minutes...", true);
                               await UniTask.WaitForSeconds(2.0f);
                               loadingUI.SetUI_Loading("", false);
                           }

                       }, $"Why exactly do you want to ban '{model.username}'", true);
                   }
                   else if (adminActionTaken == AdminAction.unbanned)
                   {
                       // at this place we can prompt the user to ask for a ban reason which will be displayed to the one who got banned
                       fieldConfirmUI.SetUI_Confirm(async (isConfirmed, reasonToBan) =>
                       {
                           loadingUI.SetUI_Loading("Doing action...", true);

                           // ban this business/normal user
                           // now make a new ban info and update this business user
                           BannedInfo bannedInfo = new BannedInfo
                           {
                               IsBanned = false,
                               ActionReason = reasonToBan
                           };

                            model.bannedInfo = JsonHelper.FromJson<BannedInfo>(bannedInfo);

                           // now upload this to supabase
                           bool isUserUpdated = await SocialLoginManager.Instance.UpdateUserTable(model, false);

                           if (isUserUpdated)
                           {
                               loadingUI.SetUI_Loading($"The ban has been removed from '{model.username}' ", true);
                               await UniTask.WaitForSeconds(2.0f);
                               loadingUI.SetUI_Loading("", false);
                           }
                           else
                           {
                               loadingUI.SetUI_Loading($"Couldn't perform the operation, try again in a few minutes...", true);
                               await UniTask.WaitForSeconds(2.0f);
                               loadingUI.SetUI_Loading("", false);
                           }

                       }, $"What made you unban '{model.username}'", true);
                   }
               });

            });
        }
    }

}