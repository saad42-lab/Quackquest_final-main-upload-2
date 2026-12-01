using Cysharp.Threading.Tasks;
using DashingDuck.UI;
using TMPro;
using UnityEngine;

namespace DashingDuck
{
    public class UI_BubbleAnimation : MonoBehaviour
    {
        [SerializeField] float _animationDuration = .1f;
        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] TMP_Text _mainText;
        [SerializeField] float _startDelay = 1.0f;
        [SerializeField] string _customMsg = "Check out Dashing Duckies Business by switching or signing out...";
        [SerializeField] bool _useCustomMsg = true;
        [SerializeField] Animator _anim;

        void Start()
        {
            _anim.gameObject.SetActive(false);
            if (_useCustomMsg)
            {
                _scaleUI.StopScaling();
                SetUI_BubbleAnimation(_customMsg);
            }
        }
        public async void SetUI_BubbleAnimation(string msg)
        {
            await UniTask.WaitForSeconds(_startDelay);
            _scaleUI.StartScaling();

            _anim.gameObject.SetActive(true);

            _mainText.text = "";

            foreach (var character in msg)
            {
                _mainText.text += character;
                await UniTask.WaitForSeconds(_animationDuration);
            }

            _mainText.text = msg;

        }
    }
}
