using DashingDuck.Enums;
using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class UI_AdminOption : MonoBehaviour
    {
        [SerializeField] private Button _deleteBtn;
        [SerializeField] private Button _banBtn;
        [SerializeField] private Button _unbanBtn;
        [SerializeField] private Button _viewBtn;   // so the admin can see the whole information of this business user

        [SerializeField] private UI_Scale _scaleUI;



        // TEXTS for adding more context and meaning
        [SerializeField] private TMP_Text _deleteBtnText;
        [SerializeField] private TMP_Text _banBtnText;
        [SerializeField] private TMP_Text _unbanBtnText;
        [SerializeField] private TMP_Text _viewBtnText;

        // we may later add the edit btn as well 

        /// <summary>
        /// Checks for what kind of action does the admin want to take...
        /// </summary>
        /// <param name="mainNameToCallOut">either a business name or the username of the normal user</param>
        /// <param name="callback">action invoked with the decision made by the admin</param>
        public void SetUI_AdminOption(string mainNameToCallOut, Action<AdminAction> callback)
        {
            //_scaleUI.StartScaling();
            var animator = GetComponent<Animator>();

            animator.CrossFade("Display", .1f);

            _deleteBtnText.text = "Delete " + "'" + mainNameToCallOut + "'";
            _banBtnText.text = "Ban " + "'" + mainNameToCallOut + "'";
            _unbanBtnText.text = "Unban " + "'" + mainNameToCallOut + "'";
            _viewBtnText.text = "View '" + mainNameToCallOut + "'";

            _deleteBtn.onClick.RemoveAllListeners();
            _banBtn.onClick.RemoveAllListeners();
            _unbanBtn.onClick.RemoveAllListeners();
            _viewBtn.onClick.RemoveAllListeners();
            _viewBtn.onClick.RemoveAllListeners();

            _deleteBtn.onClick.AddListener(() =>
            {
                // _scaleUI.StopScaling();
                animator.CrossFade("Hide", .1f);
                callback?.Invoke(AdminAction.deleted);
            });

            _banBtn.onClick.AddListener(() =>
            {
                // _scaleUI.StopScaling();
                animator.CrossFade("Hide", .1f);
                callback?.Invoke(AdminAction.banned);
            });

            _unbanBtn.onClick.AddListener(() =>
           {
            //    _scaleUI.StopScaling();
               animator.CrossFade("Hide", .1f);
               callback?.Invoke(AdminAction.unbanned);
           });

            _viewBtn.onClick.AddListener(() =>
            {
                // _scaleUI.StopScaling();
                animator.CrossFade("Hide", .1f);
                callback?.Invoke(AdminAction.viewed);
            });
        }
    }

}