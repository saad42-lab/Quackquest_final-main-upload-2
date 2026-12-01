namespace DashingDuck.Enums
{
    using System.ComponentModel;

    public enum ShopCategory
    {
        [Description("Hospitality and Tourism")]
        HospitalityAndTourism,

        [Description("Food and Beverage")]
        FoodAndBeverage,

        [Description("Retail and Shopping")]
        RetailAndShopping,

        [Description("Arts and Culture")]
        ArtsAndCulture,

        [Description("Health, Wellness and Personal Services")]
        HealthWellnessAndPersonalServices
    }


    public enum GameType
    {
        User, Admin, Business
    }

    /// <summary>
    /// The user has a really long data to upload things, so there are navigation items beneath the screen,
    /// this enum is helpful as when if the user uploads hald the data and then turn off the app so the next time he opens it up, the backend exactly knows from where to 
    /// keep up and continue
    /// </summary>
    public enum BusinessInitializationStatus
    {
        section1, section2, section3, section4, NULL
    }

    public enum GraphType
    {
        day, month, year
    }
    public enum GraphViewType
    {
        scanned,
        redeemed
    }

    public enum CityNavigationType { paperClip, trophy, location, profile, markTrail }

    public enum AdminAction { banned, unbanned, deleted, edited, viewed }

    public enum DuckWearType { headWear, faceWear, bottomWear }

    public enum SubscriptionType { monthly, yearly, none }

    public enum ScanResult
    {
        Success,
        AlreadyScanned,
        Failed
    }

    public enum RedeemedResult
    {
        Success,
        NotScanned,
        AlreadyRedeemed,
        Failed
    }

}