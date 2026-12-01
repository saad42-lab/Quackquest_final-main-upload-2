using System.Linq;
using UnityEngine;
using TMPro;
using DG.Tweening;
using UnityEngine.EventSystems;

namespace DashingDuck.UI
{
    public class KeyboardFocusMover : MonoBehaviour
    {
        [Header("Refs")] public RectTransform canvasRoot; // The panel you want to move
        public CanvasGroup dimBackground; // The fade image
        public float moveOffset = 150f; // Extra offset upwards

        [Tooltip("Optional: the moved panel stops just below this element (e.g. the profile picture), so it never covers it.")]
        public RectTransform keepVisibleAbove;
        [Tooltip("Space kept between the element above and the moved panel.")]
        public float keepVisibleGap = 15f;

        Vector2 originalPos;
        TMP_InputField activeField;
        HeightStatus heightStatus;

        // Mobile: tracks whether the soft keyboard has opened for the active field,
        // so the panel can move back down as soon as the keyboard is closed.
        bool keyboardWasOpen;
        float keyboardCheckStartTime;

        void Start()
        {
            if (canvasRoot != null)
                originalPos = canvasRoot.anchoredPosition;

            if (dimBackground != null)
            {
                dimBackground.alpha = 0f;
                dimBackground.blocksRaycasts = false;
            }

            var inputFieldsArray =
                GameObject.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            var allInputFields = inputFieldsArray.ToList();

            if (allInputFields == null || allInputFields.Count < 1) return;

            foreach (var field in allInputFields)
            {
                var heightStatus = field.TryGetComponent<HeightStatus>(out var status);

                if (status != null && status.IsBelowKeyboard == true)
                {
                    field.onSelect.RemoveAllListeners();
                    field.onDeselect.RemoveAllListeners();

                    field.onSelect.AddListener((args) => OnFieldSelected(field));
                    field.onDeselect.AddListener((args) => OnFieldDeselected());
                }
            }
        }

        public void OnFieldSelected(TMP_InputField field)
        {
            activeField = field;
            heightStatus = field.GetComponent<HeightStatus>();

            keyboardWasOpen = false;
            keyboardCheckStartTime = Time.unscaledTime;

            if (heightStatus != null && heightStatus.IsBelowKeyboard)
                MoveToMiddle();
        }

        void Update()
        {
            // Only on real devices with a soft keyboard (no change in the Unity Editor).
            if (activeField == null || !TouchScreenKeyboard.isSupported)
                return;

            // Short grace period after selecting, so a keyboard that is still closing from a
            // previously selected field is not mistaken for this field's keyboard.
            if (Time.unscaledTime - keyboardCheckStartTime < 0.3f)
                return;

            if (IsKeyboardOpen(activeField))
            {
                keyboardWasOpen = true;
                return;
            }

            // Keyboard was open and is now closed (Done / Back / hide button):
            // move the panel back to its original position.
            if (keyboardWasOpen)
                CloseActiveField();
        }

        static bool IsKeyboardOpen(TMP_InputField field)
        {
            if (TouchScreenKeyboard.visible)
                return true;

            var kb = field.touchScreenKeyboard;
            if (kb != null && kb.status == TouchScreenKeyboard.Status.Visible)
                return true;

            return TouchScreenKeyboard.area.height > 0f;
        }

        void CloseActiveField()
        {
            var field = activeField;
            keyboardWasOpen = false;

            if (field != null && field.isFocused)
                field.DeactivateInputField();

            if (EventSystem.current != null && field != null &&
                EventSystem.current.currentSelectedGameObject == field.gameObject)
            {
                // Triggers onDeselect -> OnFieldDeselected -> ResetPosition()
                EventSystem.current.SetSelectedGameObject(null);
            }

            // Safety: make sure the panel is back even if onDeselect did not fire.
            if (activeField != null)
                OnFieldDeselected();
        }

        public void OnFieldDeselected()
        {
            ResetPosition();
            activeField = null;
            heightStatus = null;
        }

        void MoveToMiddle()
        {
            if (dimBackground != null)
            {
                dimBackground.blocksRaycasts = true;
                dimBackground.DOFade(.75f, 0.25f);
            }

            if (canvasRoot == null || canvasRoot.parent == null)
                return;
            RectTransform parentRect = canvasRoot.parent.GetComponent<RectTransform>();
            if (parentRect == null)
                return;

            float middleY = parentRect.rect.height * 0.35f; 
            // you can adjust 0.35f to place field slightly higher than exact middle

            float targetY = middleY + moveOffset;

            // don't go so high that the panel covers the top content
            if (keepVisibleAbove != null)
            {
                var corners = new Vector3[4];
                keepVisibleAbove.GetWorldCorners(corners);
                float bottomOfTopContent = float.MaxValue;
                foreach (var c in corners)
                    bottomOfTopContent = Mathf.Min(bottomOfTopContent, parentRect.InverseTransformPoint(c).y);

                // anchoredPosition of the panel whose top edge sits just below that content
                float anchorRefY = Mathf.Lerp(parentRect.rect.yMin, parentRect.rect.yMax,
                    (canvasRoot.anchorMin.y + canvasRoot.anchorMax.y) * 0.5f);
                float maxY = bottomOfTopContent - keepVisibleGap
                             - canvasRoot.rect.height * (1f - canvasRoot.pivot.y) * canvasRoot.localScale.y
                             - anchorRefY;

                targetY = Mathf.Max(originalPos.y, Mathf.Min(targetY, maxY));
            }

            canvasRoot.DOAnchorPos(
                new Vector2(originalPos.x, targetY),
                0.35f
            ).SetEase(Ease.OutQuad);
        }


        void ResetPosition()
        {
            if (dimBackground != null)
            {
                dimBackground.DOFade(0f, 0.25f)
                    .OnComplete(() => dimBackground.blocksRaycasts = false);
            }

            if (canvasRoot == null)
                return;

            canvasRoot.DOAnchorPos(
                originalPos,
                0.35f
            ).SetEase(Ease.OutQuad);
        }
    }
}