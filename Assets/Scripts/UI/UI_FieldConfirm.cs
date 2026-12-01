using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_FieldConfirm : MonoBehaviour
    {
        public UI_Scale ScaleUI;
        public TMP_Text MsgText;
        public Button ConfirmBtn;
        public Image DuckyDollarImg;
        public TMP_InputField ResetPasswordInputField;
        public TMP_Text placeHolder;


        public void SetUI_Confirm(Action<bool, string> confirmEvent, string confirmMsg, bool display = false, string placeHolderT = "enterText",int intType = 0 )
        {
            DuckyDollarImg.enabled = true;
            ResetPasswordInputField.text = "";
            ConfirmBtn.onClick.RemoveAllListeners();
            if (display)
            {
                // if (intType == true)
                // {
                //     placeHolder.text = placeHolderT;
                //         //   ResetPasswordInputField.contentType = InputField.ContentType.IntegerNumber;
                //              ResetPasswordInputField.inputType = TMP_InputField.InputType.IntegerNumber;
                // }
                // else
                // {
                //              ResetPasswordInputField.inputType = TMP_InputField.InputType.Standard;
                    
                // }
                  if (intType ==1)
                {
                    // Allow only integers
                    placeHolder.text = placeHolderT;

                    ResetPasswordInputField.characterValidation = TMP_InputField.CharacterValidation.Integer;
                }
                else if (intType ==2 )
                {
                    // Allow standard input (no restrictions)
                    placeHolder.text = "Enter QR name";

                    ResetPasswordInputField.characterValidation = TMP_InputField.CharacterValidation.None;

                }
                else
                {
                    ResetPasswordInputField.characterValidation = TMP_InputField.CharacterValidation.None;
                    
                }
                ScaleUI.StartScaling();
                MsgText.text = confirmMsg;
                ConfirmBtn.onClick.AddListener(() => confirmEvent?.Invoke(true, $"{ResetPasswordInputField.text}"));
            }
            else
            {
                ScaleUI.StopScaling();
                ConfirmBtn.onClick.AddListener(() => confirmEvent?.Invoke(false, ""));
            }
        }


    }

}