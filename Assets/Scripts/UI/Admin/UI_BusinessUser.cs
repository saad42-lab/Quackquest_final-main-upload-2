using TMPro;
using UnityEngine;
using UnityEngine.UI;
using DashingDuck.Enums;
using ZXing.QrCode.Internal;
using Cysharp.Threading.Tasks;

namespace DashingDuck.Admin
{
    public class UI_BusinessUser : MonoBehaviour
    {
        [SerializeField] private TMP_Text _businessNameText;
        [SerializeField] private Button _btn;
        [SerializeField] private UI_BusinessInformation _businessInformationUI;


        private BusinessUserModel _businessUserModel;
        public BusinessUserModel GetBusinessUserModel() => _businessUserModel;
        public void SetUI_BusinessUser(BusinessUserModel model)
        {
            _businessNameText.text = model.businessName;
            var fieldConfirmUI = AdminUIManager.Instance.FieldConfirmUI;
            var loadingUI = AdminUIManager.Instance.LoadingUI;


            this._businessUserModel = model;


            _btn.onClick.RemoveAllListeners();
            _btn.onClick.AddListener(() =>
            {
                // now we need to provide another small UI which contains 2 buttons BAN/DELETE
                var adminOptionUI = AdminUIManager.Instance.AdminOptionUI;
                adminOptionUI.SetUI_AdminOption(model.businessName, adminActionTaken =>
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
                            bool isUserUpdated = await SocialLoginManager.Instance.UploadBusinessUserData(model, false);

                            if (isUserUpdated)
                            {
                                loadingUI.SetUI_Loading($"'{model.businessName}' is banned", true);
                                await UniTask.WaitForSeconds(2.0f);
                                loadingUI.SetUI_Loading("", false);
                            }
                            else
                            {
                                loadingUI.SetUI_Loading($"Couldn't perform the operation, try again in a few minutes...", true);
                                await UniTask.WaitForSeconds(2.0f);
                                loadingUI.SetUI_Loading("", false);
                            }

                        }, $"Why exactly do you want to ban '{model.businessName}'", true);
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
                            bool isUserUpdated = await SocialLoginManager.Instance.UploadBusinessUserData(model, false);

                            if (isUserUpdated)
                            {
                                loadingUI.SetUI_Loading($"The ban has been removed from '{model.businessName}' ", true);
                                await UniTask.WaitForSeconds(2.0f);
                                loadingUI.SetUI_Loading("", false);
                            }
                            else
                            {
                                loadingUI.SetUI_Loading($"Couldn't perform the operation, try again in a few minutes...", true);
                                await UniTask.WaitForSeconds(2.0f);
                                loadingUI.SetUI_Loading("", false);
                            }

                        }, $"What made you unban '{model.businessName}'", true);
                    }
                    else if (adminActionTaken == AdminAction.viewed)
                    {
                        // here spawn the full business model information
                        AdminUIManager.Instance.BusinessInformationUI.SetUI_BusinessInformation(model, true);
                    }


                });


            });
        }


    }

}