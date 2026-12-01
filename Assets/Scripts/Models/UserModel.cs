using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;
using System;

namespace DashingDuck
{
    // [Table("BusinessUsers")]
    // public class BusinessUserModel : BaseModel
    // {
    //     [PrimaryKey("id")]
    //     public string id { get; set; }
    //
    //     public string username { get; set; }
    //     public string email { get; set; }
    //     public string firstName { get; set; }
    //     public string middleName { get; set; }
    //     public string lastName { get; set; }
    //     //public string address { get; set; }
    //     public string street { get; set; }
    //     public string city { get; set; }
    //     public string state { get; set; }
    //     public string profileAvatarIndex { get; set; }
    //     public string businessInitializationStatus { get; set; }
    //     public string businessName { get; set; }
    //     public bool isBusinessActivated { get; set; }
    //     public string qrData { get; set; }
    //     public string uuid { get; set; }
    //     public string scanInfo{ get; set; }  // so when someone scan we can save all the info of who actually scanned and who redeemed as well
    //
    // }




    [Table("AdminUsers")]
    public class AdminUserModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string data { get; set; }
    }

    [Table("Notifications")]
    public class NotificationModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string notificationData { get; set; }
    }

    [Table("CustomIcon")]
    public class CustomIconModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string CustomIconData { get; set; }
    }

    [Table("Broadcasting")]
    public class BroadcastingPopupModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string broadcastPopupData { get; set; }
    }



    [Table("BusinessUsers")]
    public class BusinessUserModel : BaseModel
    {
        [PrimaryKey("id")]
        public int id { get; set; }

        public string username { get; set; }
        public string email { get; set; }
        public string firstName { get; set; }
        public string middleName { get; set; }
        public string lastName { get; set; }
        //public string address { get; set; }
        public string street { get; set; }
        public string city { get; set; }
        public string state { get; set; }
        public string profileAvatarIndex { get; set; }
        public string businessInitializationStatus { get; set; }
        public string businessName { get; set; }
        public bool isBusinessActivated { get; set; }
        public string qrData { get; set; }
        public string uuid { get; set; }
        public string scanInfo { get; set; }  // so when someone scan we can save all the info of who actually scanned and who redeemed as well
        public string shopCategory { get; set; }
        public string zipCode { get; set; }
        public string bannedInfo { get; set; }
        public string subscriptionInfo { get; set; }

        public string treasureInfo { get; set; }  // this is the main info which is to be used realistically

    }

    /// <summary>
    /// Only the purchased treasure coins of a business (same BusinessUsers row).
    /// Kept separate so the other business updates don't depend on this column.
    /// Each purchased coin allows one extra treasure on top of the free limit.
    /// </summary>
    [Table("BusinessUsers")]
    public class BusinessTreasureCoinsModel : BaseModel
    {
        [PrimaryKey("id")]
        public int id { get; set; }

        [Column("purchasedTreasureCoins")]
        public int purchasedTreasureCoins { get; set; }
    }


    [Table("Treasures")]
    public class TreasureDBModel : BaseModel
    {
        [PrimaryKey("uuid", false)]
        public string uuid { get; set; }

        [Column("business_id")]
        public string business_id { get; set; }

        [Column("treasure_name")]
        public string treasure_name { get; set; }

        [Column("treasure_description")]
        public string treasure_description { get; set; }

        [Column("image_index")]
        public string image_index { get; set; }

        [Column("reward_type")]
        public string reward_type { get; set; }

        [Column("free_prize_name")]
        public string free_prize_name { get; set; }

        [Column("Free_image_url")]
        public string image_url { get; set; }

        [Column("treasure_frequency")]
        public float treasure_frequency { get; set; }

        [Column("treasure_discount")]
        public float treasure_discount { get; set; }

        [Column("address")]
        public string address { get; set; }

        [Column("latitude")]
        public double latitude { get; set; }

        [Column("longitude")]
        public double longitude { get; set; }

        [Column("created_at")]
        public DateTimeOffset? created_at { get; set; }

        [Column("business_address")]
        public string business_address { get; set; }

        [Column("created_date_time")]
        public DateTimeOffset? created_date_time { get; set; }
        [Column("treasure_status")]
        public bool treasure_status { get; set; }
    }


    [Table("Treasure_claims")]
    public class TreasureClaimModel : BaseModel
    {
        [PrimaryKey("uuid", false)]
        public string uuid { get; set; }

        [Column("treasure_id")]
        public string treasure_id { get; set; }

        [Column("user_id")]
        public string user_id { get; set; }

        [Column("claim_type")]
        public int claim_type { get; set; } // 0 = scanned, 1 = redeemed

        [Column("scanned_at")]
        public DateTimeOffset? scanned_at { get; set; }

        /// <summary>
        /// Walking / travel distance covered to claim this treasure (meters).
        /// </summary>
        [Column("distance_covered")]
        public double distance_covered { get; set; }

        /// <summary>Walking steps counted on the way to this treasure.</summary>
        [Column("steps")]
        public int steps { get; set; }
    }


    [Table("Users")]
    public class UserModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string authId { get; set; }
        public string email { get; set; }
        public string username { get; set; }

        public int totalDiscountCollected { get; set; }

        public string userScanInfo { get; set; }  // this is the main info which is to be used realistically
        public string bannedInfo { get; set; }
        public string purchaseInfo { get; set; }

        public string treasureInfo { get; set; }

    }

    [Table("UserEmails")]
    public class UserEmailsModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }
        public string Email { get; set; }
    }

    [Table("Discounts")]
    public class DiscountModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }

        public string value { get; set; }      // Use long for int8

        public string user { get; set; }     // UUID stored as string
        public string shop { get; set; }     // UUID stored as string
    }


    [Table("Businesses")]
    public class BusinessModel : BaseModel
    {
        [PrimaryKey("id")]
        public string id { get; set; }

        public string Category { get; set; }
        public string DiscountOffering { get; set; }
        public string ShopName { get; set; }

        // Keeping coordinates as text (convert later)
        public string Latitude { get; set; }
        public string Longitude { get; set; }

        // Actual datetime column in Supabase
        public DateTime CreatedAt { get; set; }
        public string Address { get; set; }
    }



    [Table("tournaments")]
    public class Tournament : BaseModel
    {
        [PrimaryKey("id", false)]
        public Guid Id { get; set; }

        [Column("name")] public string Name { get; set; }
        [Column("image_url")] public string ImageUrl { get; set; }
        [Column("entry_fee")] public int EntryFee { get; set; }
        [Column("max_teams")] public int MaxTeams { get; set; }
        [Column("prize_pool")] public int PrizePool { get; set; }
        [Column("status")] public string Status { get; set; }

        [Column("starts_at")] public DateTimeOffset StartsAt { get; set; }
        [Column("ends_at")] public DateTimeOffset? EndsAt { get; set; }

        [Column("registration_opens_at")] public DateTimeOffset RegistrationOpensAt { get; set; }
        [Column("registration_closes_at")] public DateTimeOffset RegistrationClosesAt { get; set; }
        [Column("registration_duration_hours")] public int RegistrationDurationHours { get; set; }

        [Column("created_by")] public Guid CreatedBy { get; set; }
        [Column("created_at")] public DateTimeOffset CreatedAt { get; set; }
    }
}