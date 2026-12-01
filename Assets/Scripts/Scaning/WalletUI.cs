using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WalletUI : MonoBehaviour
{
    [Header("UI Elements")]
    public TextMeshProUGUI shopNameText;
    public TextMeshProUGUI pointsText;
    public TextMeshProUGUI cooldownText; // New UI element for cooldown message
    public Button redeemButton;

    private void Start()
    {
        redeemButton.onClick.AddListener(() =>
        {
            PouchManager.Instance.Redeem();
        });
    }

    public void UpdateWallet(string shopName, int points)
    {
        shopNameText.text = shopName;
        pointsText.text = points + "PT";
        cooldownText.text = ""; // clear cooldown message when updated
    }

    public void ShowCooldown(string shopName, double hoursLeft)
    {
        shopNameText.text = shopName;
        cooldownText.text = $"⏳ Come back in {hoursLeft:F1}h";
    }
}
