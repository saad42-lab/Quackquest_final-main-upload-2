using UnityEngine;

namespace DashingDuck
{
    public class DuckyDollarManager : MonoBehaviour
    {
        public static DuckyDollarManager Instance;
        public AnimationCurve DuckyDollarAnimationCurve;

        public UI_DuckyDollar[] DuckyDollarsUI = new UI_DuckyDollar[0];
        public float AnimationDesiredDuration = 1.0f;
        private UI_DuckyDollar _currentActiveDuckyDollar;

        void Awake()
        {
            Instance = this;
        }

        void Start()
        {
            DisableAnimations();
        }


        public void EnableAnimations()
        {
            InvokeRepeating(nameof(AnimateRandomDuckyDollars), UnityEngine.Random.Range(1f, 3f), UnityEngine.Random.Range(5f, 7f));
        }

        public void DisableAnimations()
        {
            CancelInvoke(nameof(AnimateRandomDuckyDollars));
        }


        private void AnimateRandomDuckyDollars()
        {
            if (_currentActiveDuckyDollar != null) _currentActiveDuckyDollar.HideDuckyDollar();
            var randomDuckyDollar = DuckyDollarsUI[UnityEngine.Random.Range(0, DuckyDollarsUI.Length)];
            _currentActiveDuckyDollar = randomDuckyDollar;
            randomDuckyDollar.DisplayDuckyDollar();
        }
    }
}
