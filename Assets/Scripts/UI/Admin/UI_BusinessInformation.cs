using System.Collections;
using Cysharp.Threading.Tasks.Triggers;
using DashingDuck.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Admin
{
    public class UI_BusinessInformation : MonoBehaviour
    {
        [SerializeField] TMP_Text _firstNameText;
        [SerializeField] TMP_Text _middleNameText;
        [SerializeField] TMP_Text _lastNameText;
        [SerializeField] Image _profileImg;
        [SerializeField] TMP_Text _fullAddressText;  // includes the zip code as well
        [SerializeField] TMP_Text _businessNameText;
        [SerializeField] TMP_Text _isBusinessActiveText;   // probably a boolean from the model coming in
        [SerializeField] UI_BusinessQR _businessQrUIPrefab;  // for spawning in all the QR (if there's any) into a scroll
        [SerializeField] Transform _businessQrUIPrefabParent;
        [SerializeField] UI_Scale _scaleUI;
        [SerializeField] ScrollRect _mainScrollRect;


        private List<UI_BusinessQR> _spawnedQrs = new List<UI_BusinessQR>();
        public void SetUI_BusinessInformation(BusinessUserModel model, bool display = true)
        {
            _scaleUI.StartScaling();
            StartCoroutine(ResetScroll());

            _firstNameText.text = model.firstName;
            _middleNameText.text = model.middleName;
            _lastNameText.text = model.lastName;
            _fullAddressText.text = $"{model.street}, {model.city}, {model.state} {model.zipCode}";
            _businessNameText.text = model.businessName;
            _isBusinessActiveText.text = model.isBusinessActivated ? "Currently active" : "Not active at the moment";
            _profileImg.sprite = AdminUIManager.Instance.GetBusinessAvatarCollection().GetBusinessAvatarByID(int.Parse(model.profileAvatarIndex)).AvatarSprite;


            // get the QR info
            Debug.Log($"QR Status NullOrEmpty: {String.IsNullOrEmpty(model.qrData)}");
            if (String.IsNullOrEmpty(model.qrData)) return;

            foreach (var qr in _spawnedQrs) Destroy(qr.gameObject);
            _spawnedQrs.Clear();


            var qrData = JsonHelper.ToJsonList<QRData>(model.qrData);

            Debug.Log($"QR Status Count: {qrData.Count}");

            int index = 1;
            foreach (var qr in qrData)
            {
                var newQrUI = Instantiate(_businessQrUIPrefab, _businessQrUIPrefabParent);
                newQrUI.SetUI_QR(qr, index, () => { });
                newQrUI.SetBtnState(false);  // so we cannot do anything with the QR
                _spawnedQrs.Add(newQrUI);

                // add the button listerens
                newQrUI.GetMainQrBtn.onClick.RemoveAllListeners();
                newQrUI.GetMainQrBtn.onClick.AddListener(() =>
                {
                    AdminUIManager.Instance.QrInfoUI.SetUI_QRInfo(qr);
                    AdminUIManager.Instance.QrInfoUI.SetDownloadBtnState(false);
                });

                index++;
            }


        }

        IEnumerator ResetScroll()
        {
            yield return null;
            _mainScrollRect.verticalNormalizedPosition = 1f;
        }

        public void OnClickClose()
        {
            _scaleUI.StopScaling();
        }
    }

}