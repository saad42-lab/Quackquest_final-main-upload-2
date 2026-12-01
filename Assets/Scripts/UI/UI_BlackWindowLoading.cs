using TMPro;
using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_BlackWindowLoading : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        public TMP_Text LoadingText;
        [SerializeField] Animator _fadeAnim;


        void OnEnable()
        {
            SetAnimator();
        }


        public void SetAnimator()
        {
            _fadeAnim = GetComponent<Animator>();
        }


        public void SetUI_Loading(string loadingMsg, bool displayLoading = true)
        {
            if (displayLoading)
            {
                //_scaleUI.StartScaling();
                LoadingText.text = loadingMsg;
                _fadeAnim.CrossFade("FadeIn", .1f);
                this.gameObject.SetActive(true);

            }
            else
            {
                //_scaleUI.StopScaling();
                _fadeAnim.CrossFade("FadeOut", .1f);
                this.gameObject.SetActive(false);
            }
        }
    }

}