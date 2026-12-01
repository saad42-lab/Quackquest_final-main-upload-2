using System.Runtime.InteropServices;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_Confirm : MonoBehaviour
    {
        public UI_Scale ScaleUI;
        public TMP_Text MsgText;
        [Tooltip("Popup heading (\"CONFIRM\")")]
        public TMP_Text TitleText;
        public Button ConfirmBtn;
        public Image DuckyDollarImg;
        public AnimationCurve Curve;
        public float DuckyDollarAnimationTime = 2.0f;

        [Tooltip("Optional: a picture used as the heading instead of TitleText (e.g. the gold \"CONFIRM\" image). " +
                 "It is hidden while a custom heading (business name) is shown.")]
        public GameObject TitleImage;
        [Tooltip("Text colour of a custom heading when it replaces TitleImage")]
        public Color TitleOverImageColor = new Color(0.98f, 0.82f, 0.45f, 1f);

        private string _defaultTitle;
        private bool _titleDefaultsSaved;
        private bool _titleTextWasActive;
        private Color _titleTextColor;
        private Vector2 _titleAnchorMin, _titleAnchorMax, _titleAnchoredPos, _titleSize;
        private bool _titleAutoSize;
        private float _titleFontSize, _titleFontMin, _titleFontMax;

        /// <summary>Same popup, but with a custom heading (e.g. the business name) instead of "CONFIRM".</summary>
        public void SetUI_Confirm(Action<bool> confirmEvent, string confirmMsg, bool display, string title)
        {
            SetUI_Confirm(confirmEvent, confirmMsg, display);
            if (display) SetTitle(title);
        }

        /// <summary>Same as above, plus a custom button label (e.g. "Close"). Other popups keep "Confirm".</summary>
        public void SetUI_Confirm(Action<bool> confirmEvent, string confirmMsg, bool display, string title, string buttonLabel)
        {
            SetUI_Confirm(confirmEvent, confirmMsg, display, title);
            if (display) SetButtonLabel(buttonLabel);
        }

        private TMP_Text _buttonText;
        private string _defaultButtonLabel;

        /// <summary>null/empty = the normal "Confirm" label.</summary>
        private void SetButtonLabel(string label)
        {
            if (_buttonText == null && ConfirmBtn != null)
            {
                _buttonText = ConfirmBtn.GetComponentInChildren<TMP_Text>(true);
                if (_buttonText != null) _defaultButtonLabel = _buttonText.text;
            }
            if (_buttonText == null) return;

            _buttonText.text = string.IsNullOrWhiteSpace(label) ? _defaultButtonLabel : label;
        }

        private void SaveTitleDefaults()
        {
            if (_titleDefaultsSaved || TitleText == null) return;
            _titleDefaultsSaved = true;

            _defaultTitle = TitleText.text;
            _titleTextWasActive = TitleText.gameObject.activeSelf;
            _titleTextColor = TitleText.color;
            var rt = TitleText.rectTransform;
            _titleAnchorMin = rt.anchorMin; _titleAnchorMax = rt.anchorMax;
            _titleAnchoredPos = rt.anchoredPosition; _titleSize = rt.sizeDelta;
            _titleAutoSize = TitleText.enableAutoSizing;
            _titleFontSize = TitleText.fontSize; _titleFontMin = TitleText.fontSizeMin; _titleFontMax = TitleText.fontSizeMax;
        }

        private void SetTitle(string title)
        {
            if (TitleText == null) return;
            SaveTitleDefaults();

            if (string.IsNullOrWhiteSpace(title))
            {
                // back to the normal "CONFIRM" heading (text or picture, as the scene has it)
                TitleText.text = _defaultTitle;
                TitleText.color = _titleTextColor;
                var rt0 = TitleText.rectTransform;
                rt0.anchorMin = _titleAnchorMin; rt0.anchorMax = _titleAnchorMax;
                rt0.anchoredPosition = _titleAnchoredPos; rt0.sizeDelta = _titleSize;
                TitleText.enableAutoSizing = _titleAutoSize;
                TitleText.fontSize = _titleFontSize; TitleText.fontSizeMin = _titleFontMin; TitleText.fontSizeMax = _titleFontMax;
                TitleText.gameObject.SetActive(_titleTextWasActive);
                if (TitleImage != null) TitleImage.SetActive(true);
                return;
            }

            if (TitleImage != null)
            {
                // the heading is a picture here: show the name as text in the picture's place
                var img = TitleImage.transform as RectTransform;
                var rt = TitleText.rectTransform;
                if (img != null && rt.parent == img.parent)
                {
                    var parent = img.parent as RectTransform;
                    float width = parent != null ? parent.rect.width * 0.88f : Mathf.Max(img.sizeDelta.x, 700f);
                    rt.anchorMin = img.anchorMin; rt.anchorMax = img.anchorMax;
                    rt.anchoredPosition = img.anchoredPosition;
                    rt.sizeDelta = new Vector2(width, img.sizeDelta.y);
                }
                TitleText.color = TitleOverImageColor;
                TitleImage.SetActive(false);
                TitleText.gameObject.SetActive(true);
            }

            // long names shrink to fit; never bigger than the normal heading
            TitleText.fontSizeMax = Mathf.Min(_titleFontSize, TitleImage != null ? 72f : _titleFontSize);
            TitleText.fontSizeMin = Mathf.Max(20f, TitleText.fontSizeMax * 0.35f);
            TitleText.enableAutoSizing = true;
            TitleText.text = title.Trim().ToUpperInvariant();
        }

        // ───────────── Yes / No (second button is a copy of the Confirm button) ─────────────
        Button _noBtn;
        Vector2 _confirmBtnPos;
        bool _confirmBtnPosSaved;

        /// <summary>Popup with two buttons: Yes → onAnswer(true), No → onAnswer(false). Both close the popup.</summary>
        public void SetUI_YesNo(Action<bool> onAnswer, string msg, string title, string yesLabel = "Yes", string noLabel = "No")
        {
            SetUI_Confirm(null, msg, true, title, yesLabel);
            ConfirmBtn.onClick.RemoveAllListeners();
            ConfirmBtn.onClick.AddListener(() => onAnswer?.Invoke(true));

            var yesRt = (RectTransform)ConfirmBtn.transform;
            if (!_confirmBtnPosSaved) { _confirmBtnPos = yesRt.anchoredPosition; _confirmBtnPosSaved = true; }

            if (_noBtn == null)
            {
                // the copy keeps the button's own "close popup" action
                _noBtn = Instantiate(ConfirmBtn.gameObject, ConfirmBtn.transform.parent).GetComponent<Button>();
                _noBtn.name = "NoBtn";
            }
            _noBtn.gameObject.SetActive(true);
            _noBtn.onClick.RemoveAllListeners();
            _noBtn.onClick.AddListener(() => onAnswer?.Invoke(false));
            var noText = _noBtn.GetComponentInChildren<TMP_Text>(true);
            if (noText != null) noText.text = noLabel;

            // side by side
            float half = yesRt.rect.width * 0.5f + 20f;
            yesRt.anchoredPosition = _confirmBtnPos + new Vector2(-half, 0f);
            ((RectTransform)_noBtn.transform).anchoredPosition = _confirmBtnPos + new Vector2(half, 0f);
        }

        void HideNoButton()
        {
            if (_noBtn != null) _noBtn.gameObject.SetActive(false);
            if (_confirmBtnPosSaved) ((RectTransform)ConfirmBtn.transform).anchoredPosition = _confirmBtnPos;
        }

        public void SetUI_Confirm(Action<bool> confirmEvent, string confirmMsg, bool display = false)
        {
            HideNoButton(); // normal popups have only the Confirm button
            if (display)
            {
                SetTitle(null);        // every other popup keeps "CONFIRM"
                SetButtonLabel(null);  // ...and the "Confirm" button text
            }
            DuckyDollarImg.enabled = true;
            ConfirmBtn.onClick.RemoveAllListeners();
            if (display)
            {
                ScaleUI.StartScaling();
                MsgText.text = confirmMsg;
                ConfirmBtn.onClick.AddListener(() => confirmEvent?.Invoke(true));
            }
            else
            {
                ScaleUI.StopScaling();
                ConfirmBtn.onClick.AddListener(() => confirmEvent?.Invoke(false));
            }
        }

        public async UniTask AnimateDuckyDollar(RectTransform targetRectTransform)
        {
            var duckyDollarParent = DuckyDollarImg.rectTransform.parent;
            var copyDucky = Instantiate(DuckyDollarImg.gameObject, duckyDollarParent);
            DuckyDollarImg.enabled = false;

            // now animate the copy ducky
            copyDucky.GetComponent<Animator>().CrossFade("MoveToTarget", .1f);

            await UniTask.WaitForSeconds(.75f);
            
            // now animate the pouch
            if(targetRectTransform.gameObject.TryGetComponent<UI_Pouch>(out var pouchUI))
            {
                pouchUI.Shake();
            }
        }


    }

}