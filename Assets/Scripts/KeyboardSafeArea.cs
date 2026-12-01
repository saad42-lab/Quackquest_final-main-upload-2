using UnityEngine;
using TMPro;
using DG.Tweening;

namespace DashingDuck.UI
{
    public class KeyboardSafeArea : MonoBehaviour
    {
        [Header("Refs")]
        public RectTransform canvasRoot;
        public float offsetPadding = 80f;

        private Vector2 originalPosition;
        private TMP_InputField activeField;
        private HeightStatus heightStatus;

        void Start()
        {
            originalPosition = canvasRoot.anchoredPosition;
            Debug.Log("KeyboardSafeArea: START. OriginalPos = " + originalPosition);
        }

        void Update()
        {
            float keyboardHeight = TouchScreenKeyboard.area.height;

            // debug keyboard height always
            if (keyboardHeight > 0)
                Debug.Log("KeyboardSafeArea: KeyboardHeight = " + keyboardHeight);
            
            if (activeField == null) return;

            if (keyboardHeight <= 0)
            {
                // debug keyboard closed
                Debug.Log("KeyboardSafeArea: Keyboard Closed.");
                ResetPosition();
                return;
            }

            if (heightStatus == null)
            {
                Debug.Log("KeyboardSafeArea: No HeightStatus found on active field.");
                return;
            }

            Debug.Log("KeyboardSafeArea: IsBelowKeyboard = " + heightStatus.IsBelowKeyboard);

            if (heightStatus.IsBelowKeyboard)
            {
                AdjustForKeyboard(activeField, keyboardHeight);
            }
        }

        public void OnFieldSelected(TMP_InputField field)
        {
            Debug.Log("KeyboardSafeArea: SELECTED " + field.gameObject.name);

            activeField = field;
            heightStatus = field.GetComponent<HeightStatus>();

            if (heightStatus == null)
                Debug.LogWarning("KeyboardSafeArea: HeightStatus MISSING on " + field.name);
        }

        public void OnFieldDeselected()
        {
            Debug.Log("KeyboardSafeArea: DESELECTED field.");
            activeField = null;
            heightStatus = null;
            ResetPosition();
        }

        void AdjustForKeyboard(TMP_InputField field, float keyboardHeight)
        {
            RectTransform fieldRT = field.GetComponent<RectTransform>();
            float fieldY = Camera.main.WorldToScreenPoint(fieldRT.position).y;

            Debug.Log("KeyboardSafeArea: fieldY=" + fieldY + " safeLimit=" + (keyboardHeight + offsetPadding));

            float safeLimit = keyboardHeight + offsetPadding;

            if (fieldY < safeLimit)
            {
                float diff = safeLimit - fieldY;

                Debug.Log("KeyboardSafeArea: Moving Canvas by diff=" + diff);

                canvasRoot.DOAnchorPos(
                    new Vector2(originalPosition.x, originalPosition.y + diff),
                    0.25f
                );
            }
        }

        void ResetPosition()
        {
            canvasRoot.DOAnchorPos(originalPosition, 0.25f);
            Debug.Log("KeyboardSafeArea: Reset Position");
        }
    }
}
