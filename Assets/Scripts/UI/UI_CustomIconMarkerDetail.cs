using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_CustomIconMarkerDetail : MonoBehaviour
    {
        [SerializeField] private UI_Scale _scaleUI;
        [SerializeField] private TMP_Text _detailText;

        private bool _isOpened = false;

        // Extra button for historic landmarks (admin: "Share QR", user: "Scan to start tracking" / "Go to the next one").
        // It's a copy of the popup's Close button, made the first time it's needed.
        private Button _actionBtn;

        [Header("Editor-made popup (LandmarkPopupCanvas in the scene)")]
        [Tooltip("On: positions, sizes and fonts come from the Hierarchy/Inspector, the code doesn't move anything.")]
        [SerializeField] private bool _useEditorLayout = false;
        [Tooltip("The landmark button (Start Tracking / Go to the next one) made in the Hierarchy.")]
        [SerializeField] private Button _sceneActionBtn;
        private TMP_Text _actionBtnText;
        private TMP_Text _titleText;

        public void SetUI_CustomIcoMarkerDetail(CustomIconInfo info, bool display = true)
        {
            if (display == false)
            {
                _scaleUI.Undo();
                return;
            }

            _scaleUI.Execute();
            _detailText.gameObject.SetActive(true);
            _detailText.text = info.Detail;

            // heading = landmark name (Hint)
            if (_titleText == null)
                foreach (var t in GetComponentsInChildren<TMP_Text>(true))
                    if (t.name == "TitleText") { _titleText = t; break; }
            if (_titleText != null)
            {
                bool hasName = !string.IsNullOrWhiteSpace(info.Hint);
                _titleText.enabled = hasName;
                if (hasName) _titleText.text = info.Hint.Trim();
            }

            _isOpened = true;

            // only shown when the caller asks for it (SetAction)
            HideAction();
            LayoutTitle(nameOnly: false);
        }

        /// <summary>User map: only the landmark's name (as heading), no description text.</summary>
        public void ShowNameOnly(string name)
        {
            if (_titleText != null)
            {
                _titleText.enabled = true;
                _titleText.text = name;
            }
            _detailText.gameObject.SetActive(false);
            LayoutTitle(nameOnly: true);
        }

        /// <summary>Shows the extra button under the landmark details.</summary>
        public void SetAction(string label, System.Action onClick)
        {
            if (!EnsureActionButton()) return;

            _actionBtnText.text = label;
            _actionBtn.onClick.RemoveAllListeners();
            _actionBtn.onClick.AddListener(() => onClick?.Invoke());
            _actionBtn.gameObject.SetActive(true);
            LayoutButtons();
        }

        public void HideAction()
        {
            if (_actionBtn != null) _actionBtn.gameObject.SetActive(false);
            LayoutButtons();
        }

        // ---------- clean layout inside the speech bubble ----------

        const float BubbleCenterX = 172f;               // middle of the buttons (Content space)
        const float ButtonsY = -255f;
        static readonly Vector2 ButtonSize = new Vector2(320f, 95f);
        const float ButtonGap = 124f;

        private Button _closeBtn;
        private bool _titleDefaultsSaved;
        private Vector2 _titlePos, _titleSize;
        private float _titleFontMax;

        /// <summary>Name only: title centred in the space above the buttons. With details: original place.</summary>
        private void LayoutTitle(bool nameOnly)
        {
            if (_useEditorLayout || _titleText == null) return;
            var rt = _titleText.rectTransform;
            if (!_titleDefaultsSaved)
            {
                _titlePos = rt.anchoredPosition;
                _titleSize = rt.sizeDelta;
                _titleFontMax = _titleText.fontSizeMax;
                _titleDefaultsSaved = true;
            }

            _titleText.alignment = TextAlignmentOptions.Center;
            if (nameOnly)
            {
                rt.anchoredPosition = new Vector2(178f, -54f); // top edge (pivot is at the top)
                rt.sizeDelta = new Vector2(780f, 130f);
                _titleText.enableAutoSizing = true;
                _titleText.fontSizeMax = 62f;
                _titleText.fontSizeMin = 30f;
            }
            else
            {
                rt.anchoredPosition = _titlePos;
                rt.sizeDelta = _titleSize;
                _titleText.fontSizeMax = _titleFontMax;
            }
        }

        /// <summary>Same-size buttons, centred under the text (one or two of them).</summary>
        private void LayoutButtons()
        {
            if (_useEditorLayout) return;
            if (_closeBtn == null)
                foreach (var b in GetComponentsInChildren<Button>(true))
                    if (b.name == "CloseBtn") { _closeBtn = b; break; }
            if (_closeBtn == null) return;

            bool twoButtons = _actionBtn != null && _actionBtn.gameObject.activeSelf;
            float offset = twoButtons ? (ButtonSize.x + ButtonGap) * 0.5f : 0f;

            PlaceButton(_closeBtn, new Vector2(BubbleCenterX - offset, ButtonsY));
            if (twoButtons) PlaceButton(_actionBtn, new Vector2(BubbleCenterX + offset, ButtonsY));
        }

        private static void PlaceButton(Button btn, Vector2 pos)
        {
            var rt = (RectTransform)btn.transform;
            rt.sizeDelta = ButtonSize;
            rt.anchoredPosition = pos;

            var label = btn.GetComponentInChildren<TMP_Text>(true);
            if (label == null) return;
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMax = 38f;
            label.fontSizeMin = 20f;
            label.margin = new Vector4(28f, 6f, 28f, 6f);
            label.textWrappingMode = TextWrappingModes.NoWrap;
        }

        private bool EnsureActionButton()
        {
            if (_actionBtn != null) return true;

            // button already made in the Hierarchy: just use it
            if (_sceneActionBtn != null)
            {
                _actionBtn = _sceneActionBtn;
                _actionBtnText = _actionBtn.GetComponentInChildren<TMP_Text>(true);
                return _actionBtnText != null;
            }

            Button closeBtn = null;
            foreach (var b in GetComponentsInChildren<Button>(true))
                if (b.name == "CloseBtn") { closeBtn = b; break; }
            if (closeBtn == null) return false;

            _actionBtn = Instantiate(closeBtn, closeBtn.transform.parent, false);
            _actionBtn.name = "LandmarkActionBtn";

            // the copy must not close the popup like the original does
            for (int i = 0; i < _actionBtn.onClick.GetPersistentEventCount(); i++)
                _actionBtn.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
            _actionBtn.onClick.RemoveAllListeners();

            // same size, next to the Close button (right side)
            var closeRt = (RectTransform)closeBtn.transform;
            var rt = (RectTransform)_actionBtn.transform;
            rt.sizeDelta = closeRt.sizeDelta;
            rt.anchoredPosition = closeRt.anchoredPosition + new Vector2(closeRt.sizeDelta.x + 30f, 0f);

            _actionBtnText = _actionBtn.GetComponentInChildren<TMP_Text>(true);

            return _actionBtnText != null;
        }

        public void OnClickClose()
        {
            _scaleUI.Undo();
        }


        public void OnDeselect()
        {
            if (_isOpened == false) return;

            _scaleUI.Undo();
            _isOpened = false;
        }
    }
}
