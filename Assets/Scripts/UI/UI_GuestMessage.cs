using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DashingDuck.UI
{
    public class UI_GuestMessage : MonoBehaviour
    {

        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] TMP_Text _msgText;
        public void SetUI_GuesMessage(string message, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }

            _scaleUI.Execute();

            _msgText.text = message;
        }


        /// <summary>
        /// This method is binded with the button so in case the user makes up his mind to signin with google or any other method.
        /// </summary>
        public void OnClickTakeMeToSigninPage()
        {
            Session.IsGuest = false;
            StartCoroutine(LoadSceneAsync());
        }

        private IEnumerator LoadSceneAsync()
        {
            AsyncOperation operation = SceneManager.LoadSceneAsync("User");


            while (operation.isDone == false) yield return null;

            // loads the user scene
        }
    }
}
