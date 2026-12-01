using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_ActivateBtn : MonoBehaviour
    {
        [SerializeField] private Button _btn;

        [SerializeField] private bool _isActive = false;

        public bool GetActiveStatus() => _isActive;


        void Start()
        {
            _isActive = false;
            var anim = _btn.GetComponent<Animator>();
            anim.CrossFade("Deactivate", .1f);

            _btn.onClick.AddListener(() =>
            {

                SetActivation(!_isActive);
            });


            SetActivation(true);
        }


        private void SetActivation(bool activationState)
        {
            string stateName = activationState ? "Activate" : "Deactivate";
            var anim = _btn.GetComponent<Animator>();
            anim.CrossFade(stateName, .1f);

            _isActive = activationState;
        }
    }

}