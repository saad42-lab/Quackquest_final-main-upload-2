using UnityEngine;

namespace DashingDuck
{
    public class TreasureReward : MonoBehaviour
    {
        [SerializeField] Animator[] _anims;


        void Start()
        {
            PlayAnimation("Default");
        }




        public void PlayAnimation(string animationStateName)
        {
            if (_anims == null) return;

            foreach (var anim in _anims)
            {
                if (anim != null)
                    anim.CrossFade(animationStateName, .1f);
            }
        }
    }
}
