using Cysharp.Threading.Tasks;
using System.Linq;
using UnityEngine;
using TMPro;

namespace DashingDuck.UI
{
    public class UI_KeyboardPreviewEditable : MonoBehaviour
    {
        private TMP_InputField _mainInputFieldSelected;
        [SerializeField] private TMP_InputField _previewInputField;
        [SerializeField] private GameObject _previewGameObject;

        [SerializeField] private GameObject _streetScrollGameObject;

        private void OnEnable()
        {
            // var streetScroll = GameObject.Find("StreetScroll");
            // Debug.Log($"Street scroll status {streetScroll == null}");
            // if (streetScroll != null) _streetScrollGameObject = streetScroll;

            // find all the input fields and subscribe to their onSelect events
            if (_previewGameObject != null)
                _previewGameObject.SetActive(false);

            var inputFieldsArray =
                GameObject.FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);

            var gameInputFields = inputFieldsArray.ToList();
            var allInputFields = gameInputFields
                .Where(field => field != null && field.TryGetComponent<HeightStatus>(out var heightStatus) && heightStatus.CanBeModifiedOutside)
                .ToList();

            if (allInputFields.Count == 0)
                return;

            // make sure the preview input field is not in this list/array
            if (_previewInputField != null && allInputFields.Contains(_previewInputField))
                allInputFields.Remove(_previewInputField);

            foreach (var field in allInputFields)
            {
                // try to remove the listeners first for cleanup bindings
                field.onSelect.RemoveListener((args) => OnSelectInputField(field));
                field.onDeselect.RemoveListener((args) => OnDeselectInputField(field));
                field.onValueChanged.RemoveListener(OnValueChangedInputField);

                field.onSelect.AddListener((args) => { OnSelectInputField(field); });
                field.onDeselect.AddListener((args) => { OnDeselectInputField(field); });
                field.onValueChanged.AddListener(OnValueChangedInputField);
            }


            if (_previewInputField != null)
            {
                _previewInputField.onValueChanged.RemoveListener(OnValueChanged_PreviewInputField);
                _previewInputField.onDeselect.RemoveListener((args) => OnSelect_PreviewInputField(_previewInputField));
                _previewInputField.onDeselect.RemoveListener((args) => OnDeselect_PreviewInputField(_previewInputField));

                _previewInputField.onValueChanged.AddListener(OnValueChanged_PreviewInputField);
                _previewInputField.onSelect.AddListener((args) => OnSelect_PreviewInputField(_previewInputField));
                _previewInputField.onDeselect.AddListener((args) => OnDeselect_PreviewInputField(_previewInputField));
            }
        }

        private void OnSelectInputField(TMP_InputField inputField)
        {
            _mainInputFieldSelected = inputField;

            // at this place the keyboard in android device is probably active/enabled/visible

            if (_previewGameObject != null)
                _previewGameObject.SetActive(true);
        }

        private bool _isDirectlyShiftedToPreviewFromMainInputField = false;
        private bool _isPreviewSelected = false;

        private async void OnDeselectInputField(TMP_InputField inputField)
        {
            //_previewGameObject.SetActive(false);

            // check the next input field to which we switched to just now
            await UniTask.WaitForSeconds(.1f);

            if (_isPreviewSelected == false && _previewGameObject != null)
                _previewGameObject.SetActive(false);
        }

        private void OnValueChangedInputField(string newValue)
        {
            // mimicing the value from the main input field to the preview one as well
            if (_previewInputField != null)
                _previewInputField.text = newValue;
        }


        // for typing inside the preview input field

        private async void OnSelect_PreviewInputField(TMP_InputField inputField)
        {
            // since this preview input field is selected, do whatever you want with the code here...
            _isPreviewSelected = true;

            if (_streetScrollGameObject != null)
            {
                await UniTask.WaitForSeconds(.1f);
                Debug.Log($"Setting street null");
                _streetScrollGameObject.SetActive(false);
            }
        }

        private void OnDeselect_PreviewInputField(TMP_InputField inputField)
        {
            _isPreviewSelected = false;
            if (_previewGameObject != null)
                _previewGameObject.SetActive(false);
        }

        private void OnValueChanged_PreviewInputField(string newValue)
        {
            // now when this preview input field's value is changed we need to mimic/copy/apply the same value to the original input field that was primarily selected
            if (_mainInputFieldSelected == null) return;

            _mainInputFieldSelected.text = newValue;
        }
    }
}