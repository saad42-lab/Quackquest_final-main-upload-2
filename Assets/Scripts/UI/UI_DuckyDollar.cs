using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck
{
    public class UI_DuckyDollar : MonoBehaviour
    {
        private Vector2 _startingLocation;
        [SerializeField] private Transform _targetLocation;
        [SerializeField] GameObject _mainDuckyDollarObj;//

        void Start()
        {
            _startingLocation = _mainDuckyDollarObj.transform.position;
            _mainDuckyDollarObj.GetComponent<UI_Scale>().StopScaling();

            _mainDuckyDollarObj.GetComponent<Button>().onClick.AddListener(() =>
            {
                HideDuckyDollar();
            });
        }

        public async void DisplayDuckyDollar()
        {
            if (!CanAnimate() || DuckyDollarManager.Instance == null)
                return;

            float desiredDuration = DuckyDollarManager.Instance.AnimationDesiredDuration;
            float timer = 0.0f;
            var animationCurve = DuckyDollarManager.Instance.DuckyDollarAnimationCurve;
            var scale = _mainDuckyDollarObj.GetComponent<UI_Scale>();
            if (scale != null)
                scale.StartScaling();

            while (timer <= desiredDuration)
            {
                if (!CanAnimate())
                    return;

                float per = timer / desiredDuration;
                per = animationCurve.Evaluate(per);

                var lerpedLocation = Vector2.Lerp(_startingLocation, _targetLocation.position, Mathf.SmoothStep(0, 1, per));

                _mainDuckyDollarObj.transform.position = lerpedLocation;

                timer += Time.deltaTime;

                await UniTask.Yield();
            }
        }

        public async void HideDuckyDollar()
        {
            if (!CanAnimate() || DuckyDollarManager.Instance == null)
                return;

            // now wait for some time randomly to get this ducky dollar back to its starting location
            float desiredDuration = DuckyDollarManager.Instance.AnimationDesiredDuration;
            float timer = 0.0f;
            var animationCurve = DuckyDollarManager.Instance.DuckyDollarAnimationCurve;
            var scale = _mainDuckyDollarObj.GetComponent<UI_Scale>();
            if (scale != null)
                scale.StopScaling();

            while (timer <= desiredDuration)
            {
                if (!CanAnimate())
                    return;

                float per = timer / desiredDuration;
                per = animationCurve.Evaluate(per);

                var lerpedLocation = Vector2.Lerp(_targetLocation.position, _startingLocation, Mathf.SmoothStep(0, 1, per));

                _mainDuckyDollarObj.transform.position = lerpedLocation;

                timer += Time.deltaTime;

                await UniTask.Yield();
            }
        }

        bool CanAnimate()
        {
            return this != null && _mainDuckyDollarObj != null && _targetLocation != null;
        }
    }

}