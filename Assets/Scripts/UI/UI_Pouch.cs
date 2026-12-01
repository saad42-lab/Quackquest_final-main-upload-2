using System;
using UnityEngine;


namespace DashingDuck.UI
{
    public class UI_Pouch : MonoBehaviour
    {
        private Animator _anim;

        void Start()
        {
            _anim = GetComponent<Animator>();
        }
        public void Shake()
        {
            _anim.CrossFade("Shake", .1f);
        }
    }
}