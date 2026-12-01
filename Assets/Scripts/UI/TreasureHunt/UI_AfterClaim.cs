using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_AfterClaim : MonoBehaviour
    {
        [SerializeField] UI_Scale _scaleUI;

        [SerializeField] TMP_Text _discountText;
        [SerializeField] TMP_Text _treasureNameText;
        [SerializeField] TMP_Text _addressText;

        [SerializeField] Button _goToPouchBtn;
        [SerializeField] Button _scanBtn;

        /// <param name="OnClickGoToPouch">Add to Pouch button</param>
        /// <param name="OnClickSecondary">Redeem Now / Scan button (optional)</param>
        public void SetUI_AfterClaim(
            TreasureInfo info,
            Action OnClickGoToPouch,
            Action OnClickSecondary = null,
            bool display = false)
        {
            if (display == false)
            {
                _scaleUI.StopScaling();
                return;
            }

            _discountText.text = info.TreasureDiscount.ToString();
            _treasureNameText.text = info.TreasureName;
            _addressText.text = info.Address;

            _scaleUI.StartScaling();

            _goToPouchBtn.onClick.RemoveAllListeners();
            _goToPouchBtn.interactable = true;
            _goToPouchBtn.onClick.AddListener(() => { OnClickGoToPouch?.Invoke(); });

            if (_scanBtn != null)
            {
                _scanBtn.onClick.RemoveAllListeners();
                if (OnClickSecondary != null)
                {
                    _scanBtn.gameObject.SetActive(true);
                    _scanBtn.interactable = true;
                    _scanBtn.onClick.AddListener(() => { OnClickSecondary.Invoke(); });
                }
                else
                {
                    _scanBtn.gameObject.SetActive(false);
                }
            }
        }

        public void DisableScreen()
        {
            _scaleUI.StopScaling();
        }
    }
}
