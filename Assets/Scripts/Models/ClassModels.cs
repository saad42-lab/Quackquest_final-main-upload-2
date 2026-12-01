using UnityEngine;
using System;
using DashingDuck.Enums;


namespace DashingDuck
{
    /// <summary>
    /// This is the scan info that will be saved to user's wallet, so he can redeemed the scanned QR discounts later on if he wants
    /// </summary>
    [Serializable]
    public class UserScanInfo
    {
        public QRData ObtainedQRData;

    public string ScannedAtUtc;
        public bool IsRedeemed = false;
        public string ScannerEmail;
        public string ScannerUsername;
    }

    namespace DashingDuck.ClassModels
    {
        public class RedeemResult
        {
            public bool IsRedeemed;
            public string ReturnMsg;
        }
    }


    /// <summary>
    /// This class is really useful for making new shops/business and save their relative addresses as well
    /// </summary>
    [Serializable]
    public class BusinessShopInfo
    {
        public string ShopName;
        public string ShopStreet;
        public string ShopCity;
        public string ShopState;

        // we can define other things like shop custom email if we want
    }

    [Serializable]
    public class BannedInfo
    {
        public bool IsBanned = false;
        public string ActionReason = "";
    }

    [Serializable]
    public class AdminInfo
    {
        public string Email = string.Empty;
        public bool IsSuperAdmin = false;
    }

    [Serializable]
    public class PurchaseInfo
    {
        public string ProductID;
        public string ProductName;

        public bool IsCurrentlyApplied = false;
        public string WearType;
    }

    /// <summary>
    /// Useful for returning info from the IAP section, such as price and other details.
    /// </summary>
    [System.Serializable]
    public class IAPInfo
    {
        public string ProductName;
        public string ProductID;

        public string ProductPrice; // The price of the product (localized)

        // Add more properties as needed (e.g., ProductName, Description, etc.)
        // Example: public string ProductName;
        public string Message; // extremely optional

        public string
            SubscriptionTypeIfAny = string.Empty; // only used for subscriptions and not any other kind of purchasings
    }


    [Serializable]
    public class SubscriptionInfo
    {
        public string StartDate;
        public string EndDate;

        public string CurrentSubscriptionType; // using enum for this
    }


    /// <summary>
    /// This is basically a system for admins of the product, so the admin can basically broadcast any message more specifically for any event or
    /// special function, can be anything
    /// </summary>
    [Serializable]
    public class BroadcastPopupInfo
    {
        /// <summary>
        /// how many times should it be refreshed after the client/user has already seen it
        /// </summary>
        public int BroadcastPopupFrequency;

        /// <summary>
        /// The actual content/delivery msg of the broadcast
        /// </summary>
        public string BroadcastPopupMsg;

        public string BroadcasterNickname = "";
        public bool DisplayBroadcasterNickname = false;

        public string ImageIndex;
        public string ImageIndexSecondary; // for the secondary image if the admin wants to upload 2 images for the broadcast instead of just one
    }

    // for admin custom icons

    /// <summary>
    /// When admins tries to upload a custom icon for the world map for his clients
    /// </summary>
    [Serializable]
    public class CustomIconInfo
    {
        public string Detail;
        public string Hint;
        public string ImageIndex; // use to store the reference of the image uploaded
        public string Address;
        public double Longitude; // x component of the vector2D
        public double Latitude; // y component of the vector2D

        public bool IsStatic = false;

    }

    [Serializable]
    public class NotificationData
    {
        public string NotificationMsg;
        public string NotificationTitle;
        public bool IsActive = true;
        public int NotificationID = 0;
        public float Frequency = 15.0f;
    }

    // Treasure
    [Serializable]
    public class TreasureInfo
    {
        public string TreasureID;
        public string BusinessUUID;
        public string TreasureName;
        public string TreasureDescription;

        public string RewardType;

        public string TreasureImageIndex;
        public string FreePrizeName;

        public string ImageUrl;
        public float TreasureFrequency = 0.0f;
        public float TreasureDiscount = 0.0f;

        public bool IsLocked = false;
        public string LockedDateAndTime;
        public string ScannedTime;

        public string Address;
        public double Longitude; // x component of the vector2D
        public double Latitude; // y component of the vector2D

        public string BusinessAddress;

        public DateTimeOffset CreatedDateTime;

        public bool TreasureStatus;

    }

    public enum ClaimType
    {
        Scanned, Redeemed
    }


}