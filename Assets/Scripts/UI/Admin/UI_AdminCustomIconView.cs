using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_AdminCustomIconView : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;

        [SerializeField] private TMP_Text _addressText;
        [SerializeField] private Button _uploadIconBtn;
        [SerializeField] private Button _setBtn;

        [SerializeField] private TMP_InputField InputField_Hint;
        [SerializeField] private TMP_InputField InputField_Detail;

        public UnityEvent<CustomIconViewInfo> OnCustomIconInfoSet;

        private Texture2D _iconTexture;

        [SerializeField] private Image _iconImg;

        [SerializeField] private Image _staticImg;

        private void Start()
        {
            _staticImg.enabled = false;
        }

        public void OnClickIsStatic()
        {
            _staticImg.enabled = !_staticImg.enabled;
        }

        public void OnClickSet()
        {
            if (_iconTexture == null) return;
            if (string.IsNullOrEmpty(InputField_Detail.text)) return;
            if (string.IsNullOrEmpty(InputField_Hint.text)) return;
            OnCustomIconInfoSet?.Invoke(new CustomIconViewInfo()
            {
                Detail = InputField_Detail.text,
                Hint = InputField_Hint.text,
                IconTexture = _iconTexture,
                IsStatic = _staticImg.enabled
            });
        }


        public void SetUI_AdminCustomIconView(CustomIconInfo info, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }

            _scaleUI.Execute();
            _addressText.text = info.Address;

            _uploadIconBtn.onClick.RemoveAllListeners();
            _uploadIconBtn.onClick.AddListener(() =>
            {
                CustomFilePicker.Instance.PickImage((mainTexture, path) =>
                    {
                        if (mainTexture == null) return;

                        _iconTexture = ResizeTexture(mainTexture, 512, 512);
                        _iconImg.sprite = Sprite.Create(
                            _iconTexture,
                            new Rect(0, 0, _iconTexture.width, _iconTexture.height),
                            new Vector2(0.5f, 0.5f)
                        );
                    },
                    path => { });
            });
        }

        private Texture2D ResizeTexture(Texture2D source, int targetWidth, int targetHeight)
        {
            RenderTexture rt = RenderTexture.GetTemporary(targetWidth, targetHeight);
            Graphics.Blit(source, rt);

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;

            Texture2D result = new Texture2D(targetWidth, targetHeight);
            result.ReadPixels(new Rect(0, 0, targetWidth, targetHeight), 0, 0);
            result.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);

            return result;
        }

        public void DisableScreen()
        {
            _scaleUI.Undo();
            Reset();
        }

        void Reset()
        {
            InputField_Detail.text = string.Empty;
            InputField_Hint.text = string.Empty;
            _iconTexture = null;
            _iconImg.sprite = null;
            _addressText.text = string.Empty;
        }

        private void OnDestroy()
        {
            OnCustomIconInfoSet.RemoveAllListeners();
        }
    }

    public class CustomIconViewInfo
    {
        public string Hint;
        public string Detail;
        public Texture2D IconTexture;
        public bool IsStatic = false;
    }
}