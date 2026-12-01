using System;
using UnityEngine;
using UnityEngine.UI;
using ZXing;

public class PouchManager : MonoBehaviour
{
    public static PouchManager Instance;

    [Header("UI Ref")]
    public WalletUI walletUI;

    private string shopName = "Pizza Time";   // Single shop for now
    private int shopPoints = 0;
    private DateTime lastCollected;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public bool TryAddDiscount(int amount)
    {
        // Cooldown check (24h)
        double hoursPassed = (DateTime.Now - lastCollected).TotalHours;
        if (hoursPassed < 24)
        {
            double hoursLeft = 24 - hoursPassed;
            Debug.Log($"❌ {shopName} still on cooldown! Try again in {hoursLeft:F1}h");
            walletUI.ShowCooldown(shopName, hoursLeft);
            return false;
        }

        shopPoints += amount;
        lastCollected = DateTime.Now;

        Debug.Log($"✅ Added {amount}PT to {shopName} (Total = {shopPoints})");

        walletUI.UpdateWallet(shopName, shopPoints);
        return true;
    }

    public void Redeem()
    {
        if (shopPoints > 0)
        {
            Debug.Log($"🎉 Redeemed {shopPoints}PT at {shopName}");
            shopPoints = 0;
            walletUI.UpdateWallet(shopName, shopPoints);
        }
    }
}
