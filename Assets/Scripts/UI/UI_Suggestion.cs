using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_Suggestion : MonoBehaviour
    {
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _btn;
        public TMP_InputField InputFieldToAffect;
        public GameObject ParentScroll;

        [ContextMenu("Get child text component")]
        private void GetChild()
        {
            _text = transform.GetChild(0).GetComponent<TMP_Text>();
            _btn = GetComponent<Button>();
        }


        private void Start()
        {
            _btn.onClick.RemoveAllListeners();
            _btn.onClick.AddListener(() =>
            {
                InputFieldToAffect.text = _text.text;
                ParentScroll.SetActive(false);
            });
        }
    }
}