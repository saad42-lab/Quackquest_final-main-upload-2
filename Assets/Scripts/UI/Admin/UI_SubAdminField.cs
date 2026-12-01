using UnityEngine;
using System;
using TMPro;
using DashingDuck.UI;
using System.Reactive;
using Cysharp.Threading.Tasks;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class UI_SubAdminField : MonoBehaviour
    {
        [SerializeField] private TMP_Text _mainText;
        [SerializeField] private UI_Scale _scaleUI;


        [SerializeField] private TMP_InputField _emailIF;
        [SerializeField] private TMP_InputField _passwordIF;
        [SerializeField] private TMP_InputField _confirmPasswordIF;

        [SerializeField] private Button _confirmBtn;



        /// <summary>
        /// Main method for calling this UI field
        /// </summary>
        /// <param name="text">the main text to be displayed for the prompt</param>
        /// <param name="callback">contains returned email and password respectively</param>
        public async void SetUI_SubAdminField(string text, Action<string, string> callback)
        {
            _scaleUI.StartScaling();
            _mainText.text = text;

            var loadingUI = AdminUIManager.Instance.LoadingUI;

            _confirmBtn.onClick.RemoveAllListeners();
            _confirmBtn.onClick.AddListener(async () =>
            {
                if (_emailIF.text == string.Empty || (_passwordIF.text != _confirmPasswordIF.text) || (_passwordIF.text == string.Empty || _confirmPasswordIF.text == string.Empty))
                {
                    loadingUI.SetUI_Loading("Please provide proper details...", true);
                    await UniTask.WaitForSeconds(1.5f);
                    loadingUI.SetUI_Loading("", false);
                    return;
                }

                callback?.Invoke(_emailIF.text, _passwordIF.text);

            });


        }
    }
}