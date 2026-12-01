using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck.Business
{
    /// <summary>
    /// Handles visual updates for a single graph bar (day, month, or year).
    /// </summary>
    public class UI_Bar : MonoBehaviour
    {
        [Header("UI References")]
        public Image BarImg;  // Assign in Inspector (Image type = Filled, Vertical, Origin Bottom)

        [Header("Visual Settings")]
        [Range(0f, 1f)]
        public float FillAmount;  // For debugging & manual tuning in editor

        void Start()
        {
            if (BarImg != null) BarImg.fillAmount = 0.1f;
        }

        /// <summary>
        /// Updates the bar height based on the given ratio (0–1).
        /// </summary>
        /// <param name="fillRatio">A normalized value between 0 and 1 representing how full the bar should be.</param>
        public void SetUI_Bar(float fillRatio)
        {
            if (BarImg == null)
            {
                Debug.LogWarning($"UI_Bar on {gameObject.name} has no BarImg assigned!");
                return;
            }

            FillAmount = Mathf.Clamp01(fillRatio);
            BarImg.fillAmount = FillAmount;
        }
    }
}
