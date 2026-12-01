using Cysharp.Threading.Tasks;
using UnityEngine;
using Supabase.Gotrue;
using System;
using TMPro;
using DashingDuck;
using static Supabase.Postgrest.Constants;
using ZXing.QrCode.Internal;
using DashingDuck.Enums;
using UnityEngine.Networking;
using DashingDuck.DashingDuck.ClassModels;

//using DashingDuck;

public class SocialLoginManager : MonoBehaviour
{
    public static SocialLoginManager Instance;
    public TMP_Text TestText;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    async void Start()
    {
        // Wait for SupabaseManager to be ready
        await UniTask.WaitUntil(() => SupabaseManager.Instance != null);
        await UniTask.WaitUntil(() => SupabaseManager.Instance.IsInitialized);
        await UniTask.WaitUntil(() => AuthUIManager.Instance != null);

        Debug.Log("✅ Supabase is initialized");
        AuthUIManager.Instance.LoginEvent += OnUserLoggedIn;

        // Optional: test login immediately
        // await SignInWithGoogle();
    }

    /// <summary>
    /// Primary login using email and password
    /// </summary>
    private async void OnUserLoggedIn()
    {
        Debug.Log($"user has logged in callback");

        // lets try adding something
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (client == null) return;
        if (authUser == null) return;
        var table = client.From<UserModel>(); // ✅ specify UserModel
        var myClient = SupabaseManager.Instance.SupabaseClient;

        try
        {
            // create a new data for user model
            var userModel = new UserModel
            {
                authId = authUser.Id,
                email = authUser.Email,
                //shopScannedForQRName = "DefaultName",
                //shopScannedForQRTimeStamp = null,
                //username = $"user_{UnityEngine.Random.Range(0, 10000)}",
                username = $"{SocialLoginManager.Instance.GetUsernameFromEmail(authUser.Email)}",
            };

            await UpdateUserTable(userModel);
            Debug.Log("✅ User added to Supabase table");
        }
        catch (Exception e)
        {
            Debug.LogError($"Data insertion error => {e.Message}");
        }
    }


    /// <summary>
    /// When the user logs in for the first i.e after signing up, a default data needs to be there in the supabase user's table
    /// </summary>
    /// <returns>TRUE if data is uploaded or there already exits a user with his credential/email in most cases</returns>
    public async Task<bool> UpdateUserDefaultDataOnFirstSignin(User authUser)
    {
        // at this place we need to put some data in the users table
        // var supabaseClient = SupabaseManager.Instance.SupabaseClient;
        // var authUser = supabaseClient.Auth.CurrentUser;

        // first fetch this user from the user table and if it doesn't exist only then update the user table
        var userExists = await SocialLoginManager.Instance.FetchUserData(authUser.Email);

        if (userExists == null)
        {
            var updatedData = await SocialLoginManager.Instance.UpdateUserTable(new DashingDuck.UserModel
            {
                authId = authUser.Id,
                email = authUser.Email,
                //shopScannedForQRName = "DefaultName",
                //shopScannedForQRTimeStamp = null,
                username = $"{SocialLoginManager.Instance.GetUsernameFromEmail(authUser.Email)}",
                totalDiscountCollected = 0
            });

            return true;
            // if (updatedData)
            // {
            //     Debug.Log($"Data updated for the first time");
            // }
        }

        return true;
    }


    // [ContextMenu("Fetching texture test")]
    // async void FetchTexture()
    // {
    //     Texture2D tex = await DownloadTexture("CustomFileName");
    //     if (tex == null) return;
    //
    //     img.sprite = Sprite.Create(
    //         tex,
    //         new Rect(0, 0, tex.width, tex.height),
    //         new Vector2(0.5f, 0.5f)
    //     );
    // }


    // Treasure stuff

    public async Task<bool> InsertTreasureIntoDB(TreasureInfo info)
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            var model = new TreasureDBModel
            {
                business_id = info.BusinessUUID,
                treasure_name = info.TreasureName,
                treasure_description = info.TreasureDescription,
                image_index = info.TreasureImageIndex,

                image_url = info.ImageUrl,

                reward_type = info.RewardType,
                free_prize_name = info.FreePrizeName,

                treasure_frequency = info.TreasureFrequency,
                treasure_discount = info.TreasureDiscount,
                address = info.Address,
                latitude = info.Latitude,
                longitude = info.Longitude,
                business_address = info.BusinessAddress,
                treasure_status = true,
                created_date_time = DateTimeOffset.UtcNow

            };        

             await client
                .From<TreasureDBModel>()   // ✅ typed
                .Insert(model);            // ✅ model, not dictionary

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("InsertTreasureIntoDB error: " + e.Message);
            return false;
        }
    }

    public async Task<List<TreasureDBModel>> GetTreasuresByBusiness(string businessId)
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            var response = await client
                .From<TreasureDBModel>()
                .Where(x => x.business_id == businessId)
                .Order(x => x.created_date_time, Supabase.Postgrest.Constants.Ordering.Ascending)
                .Get();

            return response.Models;
        }
        catch (Exception e)
        {
            Debug.LogError("GetTreasuresByBusiness error: " + e.Message);
            return new List<TreasureDBModel>();
        }
    }
    public async Task<bool> UpdateTreasure(TreasureInfo info)
    {
        Debug.Log("Business Address = " + info.BusinessAddress);
        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            var model = new TreasureDBModel
            {
                uuid = info.TreasureID,

                business_id = info.BusinessUUID,
                treasure_name = info.TreasureName,
                treasure_description = info.TreasureDescription,
                image_index = info.TreasureImageIndex,
                image_url = info.ImageUrl,

                reward_type = info.RewardType,
                free_prize_name = info.FreePrizeName,

                treasure_frequency = info.TreasureFrequency,
                treasure_discount = info.TreasureDiscount,

                address = info.Address,
                latitude = info.Latitude,
                longitude = info.Longitude,

                treasure_status = info.TreasureStatus,
                business_address = info.BusinessAddress,
                created_date_time = info.CreatedDateTime,

        };

            await client
                .From<TreasureDBModel>()
                .Update(model);

            Debug.Log("Updating Treasure ID = " + model.uuid);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError(e.Message);
            Debug.LogError("Update Error: " + e);
            return false;
        }
    }
    public async Task<ScanResult> ScanTreasure(string treasureId, double? distanceCoveredMeters = null)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var user = client.Auth.CurrentUser;

        if (user == null) return ScanResult.Failed;

        try
        {
            var existing = await client
                .From<TreasureClaimModel>()
                .Where(x => x.treasure_id == treasureId && x.user_id == user.Id)
                .Get();

            if (existing.Models.Count > 0)
            {
                Debug.Log("Already scanned");
                return ScanResult.AlreadyScanned;
            }

            double distanceMeters = distanceCoveredMeters ?? 0;

            // Prefer distance tracked during navigation to this treasure
            if (distanceMeters <= 0 &&
                TreasureNavigationManager.Instance != null)
            {
                distanceMeters = TreasureNavigationManager.Instance
                    .GetAndClearClaimDistance(treasureId);
            }

            // Fallback: straight-line distance from current GPS to treasure
            if (distanceMeters <= 0)
            {
                distanceMeters = await CalculateDistanceToTreasureMeters(treasureId);
            }

            var claim = new TreasureClaimModel
            {
                treasure_id = treasureId,
                user_id = user.Id,
                claim_type = 0,
                scanned_at = DateTime.UtcNow,
                distance_covered = distanceMeters
            };

            await client
                .From<TreasureClaimModel>()
                .Insert(claim);

            Debug.Log($"Treasure claimed. Distance covered: {distanceMeters:0} m");
            return ScanResult.Success;
        }
        catch (Exception e)
        {
            Debug.LogError("ScanTreasure error: " + e.Message);
            return ScanResult.Failed;
        }
    }

    private async Task<double> CalculateDistanceToTreasureMeters(string treasureId)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var response = await client
                .From<TreasureDBModel>()
                .Where(x => x.uuid == treasureId)
                .Get();

            if (response.Models == null || response.Models.Count == 0)
                return 0;

            var treasure = response.Models[0];

            if (GPSManager.Instance == null)
                return 0;

            return DistanceInMeters(
                GPSManager.Instance.CurrentLatitude,
                GPSManager.Instance.CurrentLongitude,
                treasure.latitude,
                treasure.longitude);
        }
        catch (Exception e)
        {
            Debug.LogWarning("CalculateDistanceToTreasureMeters: " + e.Message);
            return 0;
        }
    }

    private static double DistanceInMeters(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371000.0;
        double dLat = (lat2 - lat1) * Math.PI / 180.0;
        double dLon = (lon2 - lon1) * Math.PI / 180.0;

        double a =
            Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
            Math.Cos(lat1 * Math.PI / 180.0) *
            Math.Cos(lat2 * Math.PI / 180.0) *
            Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return R * c;
    }

    public async Task<bool> DeleteTreasure(string treasureId)
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            await client
                .From<TreasureDBModel>()
                .Where(x => x.uuid == treasureId)
                .Delete();

            Debug.Log($"Treasure deleted: {treasureId}");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("DeleteTreasure error: " + e.Message);
            return false;
        }
    }

    public async Task<RedeemedResult> RedeemTreasure(string treasureId)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var user = client.Auth.CurrentUser;

        //var user = FetchUserData(client.Auth.CurrentUser.Email);

        if (user == null) return RedeemedResult.Failed;

        try
        {
            var response = await client
                .From<TreasureClaimModel>()
                .Where(x => x.treasure_id == treasureId && x.user_id == user.Id)
                .Get();

            if (response.Models.Count == 0)
            {
                return RedeemedResult.NotScanned;
            }

            var claim = response.Models[0];

            if (claim.claim_type == 1)
            {
                return RedeemedResult.AlreadyRedeemed;
            }

            claim.claim_type = 1;

            await client
                .From<TreasureClaimModel>()
                .Update(claim);

            return RedeemedResult.Success;
        }
        catch (Exception e)
        {
            Debug.LogError("RedeemTreasure error: " + e.Message);
            return RedeemedResult.Failed;
        }
    }

    public async Task<List<TreasureClaimModel>> GetUserClaims(string userId)
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        try
        {
            var response = await client
                .From<TreasureClaimModel>()
                .Where(x => x.user_id == userId)
                .Get();

            return response.Models;
        }
        catch (Exception e)
        {
            Debug.LogError("GetUserClaims error: " + e.Message);
            return new List<TreasureClaimModel>();
        }
    }

    public async Task<List<TreasureDBModel>> GetAllTreasures()
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        var response = await client
            .From<TreasureDBModel>()
            .Get();

        return response.Models;
    }

    public async Task<DateTimeOffset?> GetLatestScanTime(string treasureId)
    {
        var client = SupabaseManager.Instance.SupabaseClient;

        var response = await client
            .From<TreasureClaimModel>()
            .Where(x => x.treasure_id == treasureId)
            .Order(x => x.scanned_at, Supabase.Postgrest.Constants.Ordering.Descending)
            .Limit(1)
            .Get();

        if (response.Models.Count == 0)
            return null; // no one scanned yet

        return response.Models[0].scanned_at;
    }

    private const string SUPABASE_URL = "https://uzammlqhuspgwballkaf.supabase.co";

    private const string SUPABASE_ANON_KEY =
        "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6InV6YW1tbHFodXNwZ3diYWxsa2FmIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NjAwNDI3MDcsImV4cCI6MjA3NTYxODcwN30.9SZuF957ha2uT-GuZAoF0F1G_9uIi-evaxhaPD4jtzA";

    public const string BROADCASTING_BUCKET_NAME = "BroadcastingBucket";
    public const string CUSTOMICON_BUCKET_NAME = "CustomIconBucket";
    public const string TREASURE_HUNT_BUCKET = "TreasureHuntBucket";


    // ── UPLOAD ────────────────────────────────────────────

    /// <summary>
    /// Uploads a texture to the supabase bucket, boolean identifies whether uploaded successfully or not, string gives us the file public  URL
    /// </summary>
    /// <param name="texture"></param>
    /// <param name="fileName"></param>
    /// <returns></returns>
    public async UniTask<bool> UploadTexture(Texture2D texture, string fileName,
        string bucketName = BROADCASTING_BUCKET_NAME)
    {
        byte[] imageData = texture.EncodeToPNG();
        string uploadUrl = $"{SUPABASE_URL}/storage/v1/object/{bucketName}/{fileName}";

        using (UnityWebRequest request = new UnityWebRequest(uploadUrl, "PUT"))
        {
            request.uploadHandler = new UploadHandlerRaw(imageData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {SUPABASE_ANON_KEY}");
            request.SetRequestHeader("Content-Type", "image/png");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Upload failed: {request.error}");
                return false;
            }

            string publicUrl = $"{SUPABASE_URL}/storage/v1/object/public/{bucketName}/{fileName}";
            Debug.Log($"Upload successful! URL: {publicUrl}");
            return true;
        }
    }

    public async UniTask<string> UploadTextureAndGetURL(Texture2D texture, string fileName,
    string bucketName = BROADCASTING_BUCKET_NAME)
    {
        byte[] imageData = texture.EncodeToPNG();
        string uploadUrl = $"{SUPABASE_URL}/storage/v1/object/{bucketName}/{fileName}";

        using (UnityWebRequest request = new UnityWebRequest(uploadUrl, "PUT"))
        {
            request.uploadHandler = new UploadHandlerRaw(imageData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {SUPABASE_ANON_KEY}");
            request.SetRequestHeader("Content-Type", "image/png");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Upload failed: {request.error}");
                return null;
            }

            string publicUrl = $"{SUPABASE_URL}/storage/v1/object/public/{bucketName}/{fileName}";
            Debug.Log($"Upload successful! URL: {publicUrl}");

            return publicUrl;
        }
    }

    // ── DOWNLOAD ──────────────────────────────────────────
    public async UniTask<Texture2D> DownloadTexture(string fileName, string bucketName = BROADCASTING_BUCKET_NAME)
    {
        string downloadUrl = $"{SUPABASE_URL}/storage/v1/object/public/{bucketName}/{fileName}";

        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(downloadUrl))
        {
            request.SetRequestHeader("Authorization", $"Bearer {SUPABASE_ANON_KEY}");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Download failed: {request.error}");
                return null;
            }

            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            Debug.Log($"Download successful!");
            return texture;
        }
    }

    // ── DOWNLOAD BY FULL URL ───────────────────────────────
    public async UniTask<Texture2D> DownloadTextureByURL(string fullUrl)
    {
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(fullUrl))
        {
            request.SetRequestHeader("Authorization", $"Bearer {SUPABASE_ANON_KEY}");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"Download failed: {request.error}");
                return null;
            }

            Texture2D texture = DownloadHandlerTexture.GetContent(request);
            Debug.Log($"Download successful!");
            return texture;
        }
    }

    // ── DELETE FILE FROM BUCKET ───────────────────────────
    public async UniTask<bool> DeleteFile(string fileName, string bucketName = BROADCASTING_BUCKET_NAME)
    {
        string deleteUrl = $"{SUPABASE_URL}/storage/v1/object/{bucketName}/{fileName}";

        using (UnityWebRequest request = new UnityWebRequest(deleteUrl, "DELETE"))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Authorization", $"Bearer {SUPABASE_ANON_KEY}");

            await request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"File delete failed: {request.error}");
                return false;
            }

            Debug.Log($"File deleted successfully: {fileName}");
            return true;
        }
    }

    public string GetUsernameFromEmail(string email)
    {
        if (string.IsNullOrEmpty(email))
        {
            Debug.LogError("Email is null or empty.");
            return string.Empty;
        }

        // Get the part before the '@' sign in the email
        string username = email.Split('@')[0];

        return username;
    }

    public async Task<UserModel> FetchUserData(string email)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            // Use Postgrest.Operator.Equal for the equality operator
            var response = await client.From<UserModel>()
                .Filter("email", Operator.Equals, email) // Use Operator.Equal instead of "eq"
                .Single(); // Fetch only one record

            return response; // Return the user data if found
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error fetching user data: {ex.Message}");
            return null; //
        }
    }

    public async Task<List<UserEmailsModel>> FetchUserEmailsFromSupabase()
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        try
        {
            var response = await client.From<UserEmailsModel>()
                .Get();

            return response.Models;
        }
        catch (Exception e)
        {
            Debug.LogError($"Fetching user emails from supabase error => {e.Message}");
            return null;
        }
    }


    /// <summary>
    /// Used to add admin(s)
    /// </summary>
    /// <param name="adminInfo">new admin info, the one you are adding</param>
    /// <param name="isInserting"></param>
    /// <returns></returns>
    public async Task<bool> UpdateAdminInfoData(AdminUserModel adminModel, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                var table = client.From<AdminUserModel>();
                if (isInserting) await table.Insert(adminModel);
                else await table.Update(adminModel);
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Updating admin user model error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    public async Task<bool> DeleteNotificationModels()
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                await client.From<NotificationModel>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.NotEqual,
                        "00000000-0000-0000-0000-000000000000")
                    .Delete();
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Deleting all notification model error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    public async Task<bool> UpdateNotificationModelData(NotificationModel notificationModel, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                var table = client.From<NotificationModel>();
                if (isInserting) await table.Insert(notificationModel);
                else await table.Update(notificationModel);
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Updating notification model error => {e.Message}");
                return false;
            }
        }
        else return false;
    }



    public async Task<List<NotificationModel>> FetchNotificationModelData()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            //var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<NotificationModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<NotificationModel> alModels = response.Models;

            return alModels;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching notification model error => {e.Message}");
            return null;
        }
    }

    public async Task<List<CustomIconModel>> FetchCustomIconModelData()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            //var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<CustomIconModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<CustomIconModel> alModels = response.Models;

            return alModels;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching custom icon error => {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// Updates the custom icon content to the backend
    /// </summary>
    /// <param name="customIconModel">The model (main data)</param>
    /// <param name="isInserting">set to false if inserting for the first time</param>
    /// <returns></returns>
    public async Task<bool> UpdateCustomIconData(CustomIconModel customIconModel, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                var table = client.From<CustomIconModel>();
                if (isInserting) await table.Insert(customIconModel);
                else await table.Update(customIconModel);
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Updating custom icon model user model error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    /// <summary>
    /// Deletes all rows from the custom icon table
    /// </summary>
    /// <returns>true if successful, false otherwise</returns>
    public async Task<bool> DeleteCustomIconRows()
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                await client.From<CustomIconModel>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.NotEqual,
                        "00000000-0000-0000-0000-000000000000")
                    .Delete();
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Deleting all broadcasting rows error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    /// <summary>
    /// Deletes all rows from the broadcasting table
    /// </summary>
    /// <returns>true if successful, false otherwise</returns>
    public async Task<bool> DeleteAllBroadcastingRows()
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                await client.From<BroadcastingPopupModel>()
                    .Filter("id", Supabase.Postgrest.Constants.Operator.NotEqual,
                        "00000000-0000-0000-0000-000000000000")
                    .Delete();
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Deleting all broadcasting rows error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    /// <summary>
    /// Updates the broadcasting content to the backend
    /// </summary>
    /// <param name="broadcastModel">The model (main data)</param>
    /// <param name="isInserting">set to false if inserting for the first time</param>
    /// <returns></returns>
    public async Task<bool> UpdateBroadcastPopupData(BroadcastingPopupModel broadcastModel, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                var table = client.From<BroadcastingPopupModel>();
                if (isInserting) await table.Insert(broadcastModel);
                else await table.Update(broadcastModel);
                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Updating broadcast user model error => {e.Message}");
                return false;
            }
        }
        else return false;
    }

    public async Task<List<BroadcastingPopupModel>> FetchBroadcastingPopupData()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            //var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<BroadcastingPopupModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<BroadcastingPopupModel> allAdmins = response.Models;

            return allAdmins;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching broadcasting popup error => {e.Message}");
            return null;
        }
    }

    public async Task<bool> UpdateUserPurchasing(UserModel model, bool isInserting = false)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var table = client.From<UserModel>();
            if (isInserting) await table.Insert(model);
            else await table.Update(model);

            return true;
        }
        catch (Exception e)
        {
            Debug.Log($"User purchasing update error => {e.Message}");
            return false;
        }
    }


    public async Task<List<PurchaseInfo>> FetchUserPurchasings()
    {
        try
        {
            var userModel = await FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
            if (userModel == null) return null;

            // now get the list of purchasing information
            if (userModel.purchaseInfo == string.Empty) return null;
            var purchaseInfoList = JsonHelper.ToJsonList<PurchaseInfo>(userModel.purchaseInfo);

            if (purchaseInfoList == null || purchaseInfoList.Count == 0) return null;

            return purchaseInfoList;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching user purchasing error => {e.Message}");
            return null;
        }
    }

    public async Task<List<AdminUserModel>> FetchAllAdmins()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<AdminUserModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<AdminUserModel> allAdmins = response.Models;

            return allAdmins;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching all admins error => {e.Message}");
            return null;
        }
    }


    /// <summary>
    /// Uploads the business model into the supabase with either update or insert criteria
    /// </summary>
    /// <param name="model">Your business model class defined</param>
    /// <param name="isInserting">Either inserting or updating</param>
    /// <returns>true if inserted/updated successfully, otherwise false</returns>
    public async Task<bool> UploadBusinessUserData(BusinessUserModel model, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        if (authUser != null)
        {
            try
            {
                var table = client.From<BusinessUserModel>();

                // For inserting, perform the insert operation
                if (isInserting)
                {
                    await table.Insert(model);
                    // return true;
                }
                else
                {
                    await table.Update(model);
                    //    return true;
                }

                return true;
            }
            catch (Exception e)
            {
                Debug.Log($"Updating business user model error => {e.Message}");
                return false;
            }
        }
        else
        {
            return false;
        }
    }


    public async Task<RedeemResult> Redeem(QRData qrData, UserScanInfo newScanInfo)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var authUser = client.Auth.CurrentUser;

            // 1) USER SIDE
            var userResponse = await FetchUserData(authUser.Email);
            if (userResponse == null)
                return new RedeemResult { IsRedeemed = false, ReturnMsg = "User not found!" };

            List<UserScanInfo> userScanInfoList = string.IsNullOrEmpty(userResponse.userScanInfo)
                ? new List<UserScanInfo>()
                : JsonHelper.ToJsonList<UserScanInfo>(userResponse.userScanInfo);

            var existingUserScan = userScanInfoList.FirstOrDefault(scan =>
                scan.ObtainedQRData.QRName == newScanInfo.ObtainedQRData.QRName);

            if (existingUserScan != null)
            {
                existingUserScan.IsRedeemed = true;
                existingUserScan.ScannedAtUtc = newScanInfo.ScannedAtUtc;
            }
            else
            {
                userScanInfoList.Add(newScanInfo);
            }

            userResponse.userScanInfo = JsonHelper.FromJsonList(userScanInfoList);
            bool userUpload = await UpdateUserTable(userResponse, false);
            if (!userUpload)
                return new RedeemResult { IsRedeemed = false, ReturnMsg = "Couldn't update user info." };


            // 2) BUSINESS SIDE
            var businessResponse = await client.From<BusinessUserModel>()
                .Filter("uuid", Operator.Equals, qrData.uuid)
                .Single();

            if (businessResponse == null)
                return new RedeemResult { IsRedeemed = false, ReturnMsg = "Business not found!" };

            List<UserScanInfo> businessScanList = string.IsNullOrEmpty(businessResponse.scanInfo)
                ? new List<UserScanInfo>()
                : JsonHelper.ToJsonList<UserScanInfo>(businessResponse.scanInfo);

            // 🔥 FIX: match by username + QR
            var existingBizScan = businessScanList.FirstOrDefault(scan =>
                    scan.ScannerUsername == newScanInfo.ScannerUsername &&
                    scan.ObtainedQRData.QRName == newScanInfo.ObtainedQRData.QRName
            // if your QRs really have unique uuid per QR, prefer this:
            // scan.ObtainedQRData.uuid == newScanInfo.ObtainedQRData.uuid
            );

            if (existingBizScan != null)
            {
                existingBizScan.IsRedeemed = true;
                existingBizScan.ScannedAtUtc = newScanInfo.ScannedAtUtc;
            }
            else
            {
                businessScanList.Add(newScanInfo);
            }

            businessResponse.scanInfo = JsonHelper.FromJsonList(businessScanList);

            bool isUploaded = await UploadBusinessUserData(businessResponse, false);

            return new RedeemResult
            {
                IsRedeemed = isUploaded,
                ReturnMsg = isUploaded ? "Redeemed successfully!" : "Upload failed!"
            };
        }
        catch (Exception e)
        {
            Debug.LogError($"Redeem error => {e.Message}");
            return new RedeemResult { IsRedeemed = false, ReturnMsg = "Exception occurred during redeem." };
        }
    }

    public async Task<List<BusinessUserModel>> FetchAllBusinessUsers()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<BusinessUserModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<BusinessUserModel> allBusinesses = response.Models;

            return allBusinesses;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching all business error => {e.Message}");
            return null;
        }
    }

    public async Task<List<UserModel>> FetchAllUsers()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var authUser = client.Auth.CurrentUser;

            var response = await client
                .From<UserModel>()
                .Select("*") // selects all columns
                .Get();

            // Extract the models list
            List<UserModel> allUsers = response.Models;

            return allUsers;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching all users error => {e.Message}");
            return null;
        }
    }


    /// <summary>
    /// Coins this business has bought. Each coin = one extra treasure. Returns 0 if not found.
    /// </summary>
    public async Task<int> GetPurchasedTreasureCoins(int businessId)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var response = await client.From<BusinessTreasureCoinsModel>()
                .Filter("id", Operator.Equals, businessId.ToString())
                .Single();

            return response != null ? response.purchasedTreasureCoins : 0;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching purchased treasure coins error => {e.Message}");
            return 0;
        }
    }

    /// <summary>
    /// Adds the bought coins to the business's existing purchased coins (never replaces them).
    /// </summary>
    public async Task<bool> AddPurchasedTreasureCoins(string email, int coins)
    {
        try
        {
            var businessModel = await FetchBusinessUserData(email);
            if (businessModel == null) return false;

            var client = SupabaseManager.Instance.SupabaseClient;
            var coinsModel = await client.From<BusinessTreasureCoinsModel>()
                .Filter("id", Operator.Equals, businessModel.id.ToString())
                .Single();
            if (coinsModel == null) return false;

            coinsModel.purchasedTreasureCoins += coins;
            await client.From<BusinessTreasureCoinsModel>().Update(coinsModel);

            Debug.Log($"[TreasureCoins] Added {coins} coin(s), total purchased: {coinsModel.purchasedTreasureCoins}");
            return true;
        }
        catch (Exception e)
        {
            Debug.Log($"Adding purchased treasure coins error => {e.Message}");
            return false;
        }
    }

    public async Task<BusinessUserModel> FetchBusinessUserData(string email)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            var response = await client.From<BusinessUserModel>()
                .Filter("email", Operator.Equals, email) // Use Operator.Equal instead of "eq"
                .Single(); // Fetch only one record

            return response;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching business user model error => {e.Message}");
            return null;
        }
    }

    public async Task<bool> AddUserEmailToSupabseStorage(User user)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        try
        {
            var table = client.From<UserEmailsModel>();

            var newUserEmailModel = new UserEmailsModel
            {
                Email = user.Email
            };

            await table.Insert(newUserEmailModel);
            Debug.Log($"User's email {user.Email} has been added to supabase storage");
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Updating user email supabase storage error -> {e.Message}");
            return false;
        }
    }

    public async Task<List<UserModel>> FetchUsersForLeaderboard(int limit)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            // Fetch users, limit the number of results using the 'limit' parameter
            var response = await client.From<UserModel>()
                .Limit(limit) // Limit the number of results returned
                .Order("totalDiscountCollected", Ordering.Descending) // Directly order by numeric column
                .Get(); // Get all records that match

            // If there are users, return the list of users
            if (response.Models.Count > 0) // Use Models property to get the list
            {
                return response.Models; // Return the list of users
            }

            Debug.Log("No users found.");
            return new List<UserModel>(); // Return an empty list if no users are found
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error fetching leaderboard data: {ex.Message}");
            return null;
        }
    }


    /// <summary>
    /// Gets updated when a user scans his QR
    /// </summary>
    /// <returns></returns>
    public async Task<BusinessUserModel> FetchBusinessUserForScanningUpdate(QRData qrData)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;
            var authUser = client.Auth.CurrentUser;

            var response = await client.From<BusinessUserModel>().Filter("uuid", Operator.Equals, qrData.uuid).Single();

            // now update this business user scanInfo part
            // remember we need to add 

            return response;
        }
        catch (Exception e)
        {
            Debug.Log($"Fetching business user for scanning error => {e.Message}");
            return null;
        }
    }

    #region Qr

    [ContextMenu("Fetch Top Users by QR Count")]
    public async Task LogAllUsersScanInfo()
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            // Fetch all users from the UserModel table
            var response = await client.From<UserModel>()
                .Select("*") // Select all fields from the table
                .Get(); // Get all records

            if (response.Models.Count > 0)
            {
                foreach (var user in response.Models)
                {
                    // Check if userScanInfo is not null or empty
                    if (!string.IsNullOrEmpty(user.userScanInfo))
                    {
                        // Deserialize userScanInfo into a List of ScanInfo objects
                        var userScans = JsonUtility.FromJson<ScanInfoListWrapper>(user.userScanInfo);

                        if (userScans != null && userScans.items != null)
                        {
                            // Log the user's scan info as a serialized JSON string (full scan info)
                            Debug.Log($"User: {user.username} ({user.email})");

                            // Count the number of QR items (i.e., number of scans in the list)
                            int qrItemCount = userScans.items.Count;

                            Debug.Log($"QR Item Count for {user.username}: {qrItemCount}");
                        }
                        else
                        {
                            Debug.LogWarning($"Invalid userScanInfo format for user: {user.username}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"No scan info for user: {user.username}");
                    }
                }
            }
            else
            {
                Debug.Log("No users found.");
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Error fetching user scan info: {e.Message}");
        }
    }


    public async Task<List<LeaderboardDataQ>> RankUsersByScanCount(int topCount)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            // Fetch all users from the UserModel table
            var response = await client.From<UserModel>()
                .Select("*") // Select all fields from the table
                .Get(); // Get all records

            List<LeaderboardDataQ> leaderboardDataList = new List<LeaderboardDataQ>();

            if (response.Models.Count > 0)
            {
                foreach (var user in response.Models)
                {
                    // Check if userScanInfo is not null or empty
                    if (!string.IsNullOrEmpty(user.userScanInfo))
                    {
                        // Deserialize userScanInfo into a List of ScanInfo objects
                        var userScans = JsonUtility.FromJson<ScanInfoListWrapper>(user.userScanInfo);

                        if (userScans != null && userScans.items != null)
                        {
                            // Count the number of QR items (i.e., number of scans in the list)
                            int qrItemCount = userScans.items.Count;

                            // Create leaderboard data entry with Name and QRItemCount
                            var leaderboardEntry = new LeaderboardDataQ
                            {
                                Name = user.username, // Assuming the user name is stored in 'username'
                                QRItemCount = qrItemCount // Count of QR items (or scans)
                            };

                            leaderboardDataList.Add(leaderboardEntry);
                        }
                        else
                        {
                            Debug.LogWarning($"Invalid userScanInfo format for user: {user.username}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"No scan info for user: {user.username}");
                    }
                }
            }

            // Sort the leaderboard by QRItemCount (descending order)
            leaderboardDataList = leaderboardDataList
                .OrderByDescending(x => x.QRItemCount) // Sort by QR items count
                .Take(topCount) // Get the top N users (e.g., top 10)
                .ToList();

            // Return the sorted leaderboard data (with rank based on QR scan count)
            return leaderboardDataList;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error fetching leaderboard data: {e.Message}");
            return new List<LeaderboardDataQ>(); // Return an empty list in case of error
        }
    }

    /// <summary>
    /// Ranks users by TOTAL distance covered across all treasure claims.
    /// Example: 2 far treasures can beat 5 nearby treasures.
    /// </summary>
    public async Task<List<LeaderboardDataQ>> RankUsersByTreasureClaimCount(int topCount)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            var claimsResponse = await client.From<TreasureClaimModel>().Select("*").Get();
            var usersResponse = await client.From<UserModel>().Select("*").Get();

            // landmark distance per user (own column in each row)
            var landmarkStats = await HistoricLandmarks.GetStatsByUser();

            var claims = claimsResponse?.Models ?? new List<TreasureClaimModel>();
            if (claims.Count == 0 && landmarkStats.Count == 0)
                return new List<LeaderboardDataQ>();

            var usersByAuthId = new Dictionary<string, UserModel>();
            if (usersResponse?.Models != null)
            {
                foreach (var user in usersResponse.Models)
                {
                    if (!string.IsNullOrEmpty(user.authId) && !usersByAuthId.ContainsKey(user.authId))
                        usersByAuthId[user.authId] = user;
                    if (!string.IsNullOrEmpty(user.id) && !usersByAuthId.ContainsKey(user.id))
                        usersByAuthId[user.id] = user;
                }
            }

            // players who only walked to landmarks (no coin yet) are listed too
            var userIds = claims.Where(c => !string.IsNullOrEmpty(c.user_id)).Select(c => c.user_id)
                .Concat(landmarkStats.Where(kv => kv.Value.meters > 0 || kv.Value.steps > 0).Select(kv => kv.Key))
                .Distinct();

            var leaderboardDataList = userIds
                .Select(uid => new { Key = uid, Claims = claims.Where(c => c.user_id == uid).ToList() })
                .Select(g =>
                {
                    string name = "Unknown";
                    if (usersByAuthId.TryGetValue(g.Key, out var userModel) &&
                        !string.IsNullOrEmpty(userModel.username))
                    {
                        name = userModel.username;
                    }

                    int claimCount = g.Claims.Count;
                    double totalDistanceMeters = g.Claims.Sum(c => c.distance_covered);
                    landmarkStats.TryGetValue(g.Key, out var landmark);

                    // final distance = coins (user → treasure) + landmarks (walked or driven)
                    double finalMeters = totalDistanceMeters + landmark.meters;

                    return new LeaderboardDataQ
                    {
                        Name = name,
                        // Coins = how many treasures claimed
                        TotalDiscountsCollected = claimCount,
                        // Ranking score = final distance (treasures + landmarks)
                        DistanceMeters = finalMeters,
                        QRItemCount = (int)Math.Round(finalMeters),
                        LandmarkMeters = landmark.meters,
                        // steps are counted only on the walk to landmarks
                        Steps = landmark.steps
                    };
                })
                .OrderByDescending(x => x.DistanceMeters)
                .ThenByDescending(x => x.Steps)
                .Take(topCount)
                .ToList();

            return leaderboardDataList;
        }
        catch (Exception e)
        {
            Debug.LogError($"Error ranking users by treasure distance: {e.Message}");
            return new List<LeaderboardDataQ>();
        }
    }

    //     public async Task LogAllUsersScanInfo()
    // {
    //     try
    //     {
    //         var client = SupabaseManager.Instance.SupabaseClient;

    //         // Fetch all users from the UserModel table
    //         var response = await client.From<UserModel>()
    //             .Select("*") // Select all fields from the table
    //             .Get(); // Get all records

    //         if (response.Models.Count > 0)
    //         {
    //             foreach (var user in response.Models)
    //             {
    //                 // Check if userScanInfo is not null or empty
    //                 if (!string.IsNullOrEmpty(user.userScanInfo))
    //                 {
    //                     // Deserialize userScanInfo into a List of ScanInfo objects
    //                     var userScans = JsonHelper.ToJson<List<ScanInfo>>(user.userScanInfo);

    //                     if (userScans != null)
    //                     {
    //                         // Log each scan info for the user
    //                         Debug.Log($"User: {user.username} ({user.email})");
    //                         foreach (var scan in userScans)
    //                         {
    //                             Debug.Log($"QRName: {scan.QRName}, IsActive: {scan.IsActive}, Content: {scan.Content}, UUID: {scan.uuid}");
    //                         }
    //                     }
    //                     else
    //                     {
    //                         Debug.LogWarning($"Invalid scan info format for user: {user.username}");
    //                     }
    //                 }
    //                 else
    //                 {
    //                     Debug.LogWarning($"No scan info for user: {user.username}");
    //                 }
    //             }
    //         }
    //         else
    //         {
    //             Debug.Log("No users found.");
    //         }
    //     }
    //     catch (Exception e)
    //     {
    //         Debug.LogError($"Error fetching user scan info: {e.Message}");
    //     }
    // }
    public async void QrGet()
    {
        await FetchTopUsersByQRCount(10);
    }

    public async Task<List<LeaderboardDataQ>> FetchTopUsersByQRCount(int topCount)
    {
        try
        {
            var client = SupabaseManager.Instance.SupabaseClient;

            // Fetch all users from the UserModel table
            var response = await client.From<UserModel>()
                .Select("*") // Select all fields from the table
                .Get(); // Get all records

            List<LeaderboardDataQ> leaderboardDataList = new List<LeaderboardDataQ>();

            if (response.Models.Count > 0)
            {
                foreach (var user in response.Models)
                {
                    // Check if userScanInfo is not null or empty
                    if (string.IsNullOrEmpty(user.userScanInfo))
                    {
                        // Debug.LogWarning("userScanInfo is null or empty for user: " + user.uuid);
                        continue; // Skip this user if userScanInfo is null or empty
                    }

                    // Deserialize userScanInfo into a list of scans (assuming it's a JSON string)
                    var userScans = JsonHelper.ToJson<List<ScanInfo>>(user.userScanInfo);

                    if (userScans != null)
                    {
                        // Count the number of QR items (i.e., number of scans in the list)
                        int qrItemCount = userScans.Count;

                        // Create leaderboard data entry with Name and TotalDiscountsCollected
                        var leaderboardEntry = new LeaderboardDataQ
                        {
                            Name = user.username, // Assuming the user name is stored in 'username'
                            // TotalDiscountsCollected = int.Parse(user.totalDiscountCollected),  // Assuming this field exists
                            QRItemCount = qrItemCount // Count of QR items (or scans)
                        };
                        Debug.Log(
                            $"Leaderboard entry: {leaderboardEntry.Name}, QRItemCount: {leaderboardEntry.QRItemCount}, TotalDiscountsCollected: {leaderboardEntry.TotalDiscountsCollected}");
                        // leaderboardDataList.Add(leaderboardEntry);
                    }
                    else
                    {
                        // Debug.LogWarning("Invalid userScanInfo format for user: " + user.uuid);
                    }
                }
            }

            // Sort the leaderboard by QRItemCount (descending order) and then by TotalDiscountsCollected
            leaderboardDataList = leaderboardDataList
                .OrderByDescending(x => x.QRItemCount) // Sort by QR items count
                .ThenByDescending(x => x.TotalDiscountsCollected) // Then by total discounts collected
                .Take(topCount) // Get the top N users (e.g., top 10)
                .ToList();

            return leaderboardDataList; // Return the sorted leaderboard data
        }
        catch (Exception e)
        {
            Debug.LogError($"Error fetching leaderboard data: {e.Message}");
            return new List<LeaderboardDataQ>(); // Return an empty list in case of error
        }
    }

    #endregion


    public async Task<bool> UpdateUserTable(UserModel userModel, bool isInserting = true)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        var table = client.From<UserModel>();

        if (authUser == null) return false;

        var myClient = SupabaseManager.Instance.SupabaseClient;

        try
        {
            if (isInserting) await table.Insert(userModel);
            else await table.Update(userModel);


            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Discount addition error {e.Message}");
            return false;
        }
    }

    public async Task<bool> UpdateDiscountTable(DiscountModel discountModel)
    {
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;

        var table = client.From<DiscountModel>();

        if (authUser == null) return false;

        var myClient = SupabaseManager.Instance.SupabaseClient;

        try
        {
            await table.Insert(discountModel);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Discount addition error {e.Message}");
            return false;
        }
    }


    private async UniTaskVoid WaitForUserSession()
    {
        Debug.Log("Waiting for user session...");
        TestText.text = "Waiting for user session";

        // Poll until CurrentUser is set
        while (SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser == null)
        {
            await UniTask.Delay(500); // check every 0.5s
        }

        var user = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;
        Debug.Log($"✅ Logged in as {user.Email}");
        TestText.text = $"Logged in as {user.Email}";
    }


    public void GoogleLogin()
    {
        SignInWithGoogle();
    }


    [ContextMenu("Login With Google")]
    public async UniTask SignInWithGoogle()
    {
        await SupabaseManager.Instance.SupabaseClient.Auth.SignOut(Constants.SignOutScope.Global);

        var provider = Constants.Provider.Google;
        string redirectUri = "https://uzammlqhuspgwballkaf.supabase.co/auth/v1/callback";

        var options = new SignInOptions
        {
            RedirectTo = redirectUri
        };

        TestText.text = "Signing with google intitiated";

        try
        {
            var response = await SupabaseManager.Instance.SupabaseClient.Auth.SignIn(provider, options);

            if (response.Uri != null)
            {
                // #if UNITY_EDITOR
                string url = response.Uri.AbsoluteUri + "&prompt=select_account consent";
                Application.OpenURL(url);
                // #endif
            }

            Debug.Log("Google login started. Complete login in the browser.");

            // Start polling for session
            WaitForUserSession().Forget();
        }
        catch (Exception e)
        {
            TestText.text = "Google login failed";
            Debug.LogError($"Google login failed: {e.Message}");
        }
    }


    [ContextMenu("Refresh Session")]
    public async void Refresh()
    {
        await SupabaseManager.Instance.SupabaseClient.Auth.RefreshSession();
        Debug.Log($"User status {SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser == null}");
    }


    void OnApplicationFocus(bool focus)
    {
        if (!focus)
        {
            Debug.Log($"You just lost focus to Unity");
            return;
        }
        else
        {
            Debug.Log($"Regained focus to unity");
        }
    }

    void OnDisable()
    {
        UnSubscribe();
    }

    void OnDestroy()
    {
        UnSubscribe();
    }

    void UnSubscribe()
    {
        if (AuthUIManager.Instance != null) AuthUIManager.Instance.LoginEvent -= OnUserLoggedIn;
    }
}


// public class LeaderboardData
// {
//     public string uuid;
//     public int QRItemCount;  // The number of QR items for the user
// }