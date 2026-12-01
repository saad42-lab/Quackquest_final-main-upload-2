using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using DashingDuck;
using DashingDuck.Enums;
using DashingDuck.UI;
using Mapbox.Platform;
using UnityEngine;
using UnityEngine.UI;
using ZXing;

public class QRScanner : MonoBehaviour
{
    [Header("UI")]
    public RawImage cameraPreview;   // Assign RawImage in Canvas
    public Text resultText;          // Optional: Show QR result (debug on screen)
    public Button scanButton;        // Reference to your Scan button

    private WebCamTexture camTexture;
    private BarcodeReader barcodeReader;
    private bool isDecoding;
    private float scanInterval = 0.5f; // Time in seconds between scans
    private bool isScanning = false;
    private string _pendingRedeemTreasureId;
    private TreasureInfo _pendingRedeemInfo;

    // QR STUFF
    public Button PouchBtn;
    public UI_Scale PouchScaleUI;
    public UI_ScannedQR ScannedQRPrefab;
    public Transform ScannedQRPrefabParent;
    private List<UI_ScannedQR> _spawnedScannedQRList = new List<UI_ScannedQR>();


    public static QRScanner Instance;


    void Awake()
    {
        Instance = this;
    }


    void Start()
    {
        // Initialize the barcode reader
        barcodeReader = new BarcodeReader { AutoRotate = true, TryInverted = true };

        // Set up the Scan button click listener
        scanButton.onClick.AddListener(StartScanning);

        PouchBtn.onClick.RemoveAllListeners();
        PouchBtn.onClick.AddListener(OnClickPouchBtn);

    }

    public void NotifyPouchOpened()
    {
        if (CitySimulatorUIManager.Instance != null)
            CitySimulatorUIManager.Instance.OnPouchOpened();
    }

    public void NotifyPouchClosed()
    {
        if (CitySimulatorUIManager.Instance != null)
            CitySimulatorUIManager.Instance.OnPouchClosed();
    }


    public async void OnClickPouchBtn()
    {
        if (Session.IsGuest)
        {
            CitySimulatorUIManager.Instance.GuestMessageUI.SetUI_GuesMessage("Sign in to access your pouch and redeem rewards...", true);
            return;
        }

        var areFetched = await FetchScannedQRs();

        if (areFetched)
        {
            if (CitySimulatorUIManager.Instance != null)
                CitySimulatorUIManager.Instance.UpdatePouchEmptyState();
            PouchScaleUI.StartScaling();
        }
        else
        {
            // do whatever you want
        }

    }

    public void StartRedeemScan(TreasureInfo info)
    {
        if (info == null || string.IsNullOrEmpty(info.TreasureID)) return;
        _pendingRedeemTreasureId = info.TreasureID;
        _pendingRedeemInfo = info;
        isScanning = false;
        if (PouchScaleUI != null) PouchScaleUI.StopScaling();
        CitySimulatorUIManager.Instance?.ShowScannerPanel();
        StartScanning();
    }

    /// <summary>Opens the scanner from a historic landmark popup ("Scan to start tracking").</summary>
    public void StartLandmarkScan()
    {
        _pendingRedeemTreasureId = null;
        _pendingRedeemInfo = null;
        isScanning = false;
        if (PouchScaleUI != null) PouchScaleUI.StopScaling();
        CitySimulatorUIManager.Instance?.ShowScannerPanel();
        StartScanning();
    }

    /// <summary>Testing phase: the user walked to the landmark → handle it exactly like a scanned landmark QR.</summary>
    public void SimulateLandmarkScan(string landmarkId, string landmarkName, double distanceWalked = 0, int steps = 0)
    {
        HandleLandmarkScan(new LandmarkQRData { LandmarkID = landmarkId, LandmarkName = landmarkName }, distanceWalked, steps).Forget();
    }

    private async UniTask HandleLandmarkScan(LandmarkQRData landmarkQR, double distanceWalked = 0, int steps = 0)
    {
        var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
        var confirmUI = CitySimulatorUIManager.Instance.GetConfirmUI();

        var landmark = HistoricLandmarks.FindLandmark(landmarkQR.LandmarkID);
        string name = landmark != null ? HistoricLandmarks.GetLandmarkName(landmark) : landmarkQR.LandmarkName;
        string heading = name; // popup heading = landmark name, e.g. "Old Fort"

        // walked here with "Start Tracking" → save that distance / steps with the scan
        if (distanceWalked <= 0 && steps <= 0 &&
            HistoricLandmarks.TakePendingArrival(landmarkQR.LandmarkID, out var pendingMeters, out var pendingSteps))
        {
            distanceWalked = pendingMeters;
            steps = pendingSteps;
        }

        // description is revealed only now, after the scan
        string description = landmark != null ? HistoricLandmarks.GetLandmarkDescription(landmark) : "";
        string descLine = string.IsNullOrEmpty(description) ? "" : description + "\n\n";

        loadingUI.SetUI_Loading("Scanning historic landmark...", true);
        var result = await HistoricLandmarks.ScanLandmark(landmarkQR.LandmarkID, name, distanceWalked, steps);
        loadingUI.SetUI_Loading("", false);

        StopCamera();
        CitySimulatorUIManager.Instance?.HideScannerPanel();

        bool trailWasActive = HistoricLandmarks.IsTrailActive;

        switch (result)
        {
            case DashingDuck.Enums.ScanResult.Success:
                if (!trailWasActive) HistoricLandmarks.StartTrail();
                await CitySimulatorUIManager.Instance.RefreshWalletScrath();
                confirmUI.SetUI_Confirm(null,
                    trailWasActive
                        ? $"{descLine}{name} added to your pouch!\nGo to the next landmark."
                        : $"{descLine}{name} added to your pouch!\nYour trail has started. Go to the next landmark.",
                    true, heading, "Close");
                break;

            case DashingDuck.Enums.ScanResult.AlreadyScanned:
                if (!trailWasActive) HistoricLandmarks.StartTrail();
                confirmUI.SetUI_Confirm(null,
                    trailWasActive
                        ? $"{descLine}This landmark is already in your pouch.\nGo to the next landmark."
                        : $"{descLine}This landmark is already in your pouch.\nYour trail has started. Go to the next landmark.",
                    true, heading, "Close");
                break;

            default:
                confirmUI.SetUI_Confirm(null, "Couldn't scan this landmark, try again...", true, heading, "Close");
                break;
        }
    }

    void StopCamera()
    {
        isScanning = false;
        if (camTexture != null && camTexture.isPlaying)
            camTexture.Stop();
    }

    // Start scanning when button is pressed
    public async void StartScanning()
    {
        if (Session.IsGuest)
        {
            CitySimulatorUIManager.Instance.GuestMessageUI.SetUI_GuesMessage("Sign in to access your pouch and redeem rewards...", true);
            return;
        }

        if (camTexture == null || !camTexture.isPlaying)
        {
            camTexture = new WebCamTexture(640, 480); // Set lower resolution (640x480)
            if (cameraPreview != null)
            {
                cameraPreview.texture = camTexture;
                if (cameraPreview.material != null)
                    cameraPreview.material.mainTexture = camTexture;
            }
            camTexture.Play(); // Start the camera when the button is pressed
        }

        if (!isScanning)
        {
            //StartCoroutine(ScanQRCode());
            await ScanQRCodeAsync();
        }
    }
    private async Task<bool> FetchScannedQRs()
    {
        var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
        loadingUI.SetUI_Loading("Fetching scanned data...", true);

        var responseModel = await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

        if (responseModel != null)
        {
            if (string.IsNullOrEmpty(responseModel.userScanInfo))
            {
                loadingUI.SetUI_Loading("", false);
                return true;
            }
            else
            {
                loadingUI.SetUI_Loading("", false);

                var scanInfoList = JsonHelper.ToJsonList<UserScanInfo>(responseModel.userScanInfo);
                foreach (var qr in _spawnedScannedQRList) Destroy(qr.gameObject);
                _spawnedScannedQRList.Clear();

                foreach (var info in scanInfoList)
                {
                    var newScannedQR = Instantiate(ScannedQRPrefab, ScannedQRPrefabParent);
                    newScannedQR.SetUI_ScannedQR(info);
                    _spawnedScannedQRList.Add(newScannedQR);
                }

                return true;
            }
        }
        else
        {
            loadingUI.SetUI_Loading("Couldn't fint anything in the pouch, try again in a few minutes...", true);
            await UniTask.WaitForSeconds(2.0f);
            loadingUI.SetUI_Loading("", false);
            return false;
        }
    }

    [ContextMenu("Fetch user data")]
    private async void FetchTestData()
    {
        Debug.Log($"Fetching user data");
        Debug.Log($"email sent is {SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email}");
        var userData = await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);
        if (userData != null)
        {
            Debug.Log($"after getting user data, username is {userData.username}, email is {userData.email}");
        }
        else
        {
            Debug.Log($"Couldn't fetch user data");
        }
    }

    /// <summary>
    /// Main scanning async method, the moment the cam is turned on it starts scanning things up 
    /// </summary>
    /// <returns></returns>
    private async UniTask ScanQRCodeAsync()
    {
        isScanning = true;
        Debug.Log($"Scan started");
        var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();
        var confirmUI = CitySimulatorUIManager.Instance.GetConfirmUI();

        while (camTexture.isPlaying)
        {
            if (camTexture.width > 100)
            {
                try
                {
                    var data = barcodeReader.Decode(camTexture.GetPixels32(), camTexture.width, camTexture.height);

                    if (data != null)
                    {
                        // here we need to check if the QR we got has data related to normal QRs, or the Treasures

                        loadingUI.SetUI_Loading("Add QR scans...", true);
                        var qrString = data.Text;

                        TreasureInfo treasureScanData = null;

                        try
                        {
                            treasureScanData = JsonHelper.ToJson<TreasureInfo>(qrString);
                        }
                        catch
                        {
                            treasureScanData = null;
                        }

                        if (treasureScanData != null && !string.IsNullOrEmpty(treasureScanData.TreasureID))
                        {
                            if (!string.IsNullOrEmpty(_pendingRedeemTreasureId))
                            {
                                if (treasureScanData.TreasureID != _pendingRedeemTreasureId)
                                {
                                    loadingUI.SetUI_Loading("", false);
                                    confirmUI.SetUI_Confirm(null, "Wrong QR, scan the shop QR for this reward...", true);
                                    continue;
                                }

                                loadingUI.SetUI_Loading("Redeeming...", true);
                                var redeemResult = await SocialLoginManager.Instance.RedeemTreasure(_pendingRedeemTreasureId);
                                loadingUI.SetUI_Loading("", false);

                                var redeemInfo = _pendingRedeemInfo;
                                _pendingRedeemTreasureId = null;
                                _pendingRedeemInfo = null;
                                StopCamera();
                                CitySimulatorUIManager.Instance?.HideScannerPanel();

                                switch (redeemResult)
                                {
                                    case RedeemedResult.Success:
                                        await CitySimulatorManager.Instance.PlayTreasureReward();
                                        CitySimulatorUIManager.Instance?.OnTreasureRedeemed?.Invoke(redeemInfo);
                                        await CitySimulatorUIManager.Instance.RefreshWalletScrath();
                                        confirmUI.SetUI_Confirm(null, "Redeemed successfully...", true);
                                        break;
                                    case RedeemedResult.AlreadyRedeemed:
                                        confirmUI.SetUI_Confirm(null, "Already redeemed...", true);
                                        break;
                                    case RedeemedResult.NotScanned:
                                        confirmUI.SetUI_Confirm(null, "Scan first!", true);
                                        break;
                                    case RedeemedResult.Failed:
                                        confirmUI.SetUI_Confirm(null, "Couldn't redeem, try again...", true);
                                        break;
                                }
                                return;
                            }

                            // This is a Treasure QR
                            loadingUI.SetUI_Loading("Scanning your treasure...", true);

                            var scanResult = await SocialLoginManager.Instance.ScanTreasure(treasureScanData.TreasureID);

                            loadingUI.SetUI_Loading("", false);

                            switch (scanResult)
                            {
                                case DashingDuck.Enums.ScanResult.Success:
                                    CitySimulatorUIManager.Instance?.TurnOffTreasureForCurrentUser(treasureScanData);

                                    confirmUI.SetUI_Confirm(async isConfirmed =>
                                    {
                                        if (isConfirmed)
                                        {

                                            // turn off the pouch 
                                            PouchScaleUI.StopScaling();


                                            await CitySimulatorManager.Instance.PlayTreasureReward();

                                            // play the white screen animation
                                            Animator _whiteScreenAnim = CitySimulatorUIManager.Instance.GetWhiteScreenAnim();
                                            _whiteScreenAnim.CrossFade("Appear", .1f);
                                            await UniTask.WaitForSeconds(0.5f);
                                            _whiteScreenAnim.CrossFade("Disappear", .1f);

                                            ;

                                            var afterClaimUI = CitySimulatorUIManager.Instance.GetAfterClaimUI();
                                            afterClaimUI.SetUI_AfterClaim(treasureScanData, async () =>
                                            {
                                                await CitySimulatorUIManager.Instance.RefreshWalletScrath();
                                                afterClaimUI.DisableScreen();
                                                QRScanner.Instance.OnClickPouchBtn();
                                            },
                                            null,
                                            true);

                                            // Claim already done via camera ScanTreasure — refresh wallet
                                            await CitySimulatorUIManager.Instance.RefreshWalletScrath();
                                        }
                                    }, "Scan successful...", true);


                                    break;

                                case DashingDuck.Enums.ScanResult.AlreadyScanned:
                                    CitySimulatorUIManager.Instance?.TurnOffTreasureForCurrentUser(treasureScanData);
                                    confirmUI.SetUI_Confirm(null, "You already scanned this treasure...", true);
                                    break;

                                case DashingDuck.Enums.ScanResult.Failed:
                                    confirmUI.SetUI_Confirm(null, "Couldn't scan, try again...", true);
                                    break;
                            }

                            return;
                        }

                        // Historic landmark QR -> save it to the pouch and start the trail
                        if (HistoricLandmarks.TryParseQR(qrString, out var landmarkQR))
                        {
                            DashingDuck.TrailPathRenderer.StartRecording(); // real QR scan → gold walked line starts here
                            await HandleLandmarkScan(landmarkQR);
                            return;
                        }


                        return;  // we are removing the normal scan feature, only keeping the treasure scans

                        var qrData = JsonHelper.ToJson<QRData>(qrString);

                        // now we got the data, we need to upload scanned info in our user's model and show the UI as well
                        var userData = await SocialLoginManager.Instance.FetchUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

                        if (userData != null)
                        {

                            // first we need to check if the user has already a scan been saved in his backend
                            var existingScanInfoList = JsonHelper.ToJsonList<UserScanInfo>(userData.userScanInfo);

                            foreach (var scanInfo in existingScanInfoList)
                            {
                                // use the qr shop name, because we cannot scan the same shop twice
                                if (scanInfo.ObtainedQRData.QRName == qrData.QRName)
                                {
                                    // we already have this data in our backend...
                                    loadingUI.SetUI_Loading($"You have already scanned {qrData.QRName}, you may redeem it if you want...", true);

                                    await UniTask.WaitForSeconds(3.0f);
                                    loadingUI.SetUI_Loading("", false);

                                    return;
                                }
                            }


                            var scanInfoStr = userData.userScanInfo;

                            List<UserScanInfo> scanInfoList = new List<UserScanInfo>();

                            var scanInfoToUpdate = new UserScanInfo
                            {
                                ObtainedQRData = qrData,
                                ScannedAtUtc = DateTime.UtcNow.ToString("o"), // "o" = ISO 8601 format
                                IsRedeemed = false,
                                ScannerEmail = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email,
                                ScannerUsername = SocialLoginManager.Instance.GetUsernameFromEmail(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email)
                            };


                            if (scanInfoStr == string.Empty)
                            {
                                scanInfoList.Add(scanInfoToUpdate);
                            }
                            else
                            {
                                scanInfoList = JsonHelper.ToJsonList<UserScanInfo>(userData.userScanInfo);
                                scanInfoList.Add(scanInfoToUpdate);
                            }

                            userData.userScanInfo = JsonHelper.FromJsonList<UserScanInfo>(scanInfoList);

                            // now upload back to database
                            bool isUpdated = await SocialLoginManager.Instance.UpdateUserTable(userData, false);
                            if (isUpdated)
                            {

                                // now we need to update our user scanned info to our business side owner as well, whom qr we just scanned
                                var businessResponseModel = await SocialLoginManager.Instance.FetchBusinessUserForScanningUpdate(qrData);
                                if (businessResponseModel != null)
                                {
                                    List<UserScanInfo> businessScanInfoList = new List<UserScanInfo>();

                                    if (businessResponseModel.scanInfo == string.Empty)
                                    {
                                        businessScanInfoList.Add(scanInfoToUpdate);
                                    }
                                    else
                                    {
                                        businessScanInfoList = JsonHelper.ToJsonList<UserScanInfo>(businessResponseModel.scanInfo);
                                        businessScanInfoList.Add(scanInfoToUpdate);
                                    }

                                    businessResponseModel.scanInfo = JsonHelper.FromJsonList<UserScanInfo>(businessScanInfoList);


                                    var isBusinessUpdated = await SocialLoginManager.Instance.UploadBusinessUserData(businessResponseModel, false);
                                    if (isBusinessUpdated)
                                    {
                                        loadingUI.SetUI_Loading("QR scan added, you can check your wallet now...", true);
                                        await UniTask.WaitForSeconds(2.0f);
                                        loadingUI.SetUI_Loading("", false);
                                    }
                                    else
                                    {
                                        loadingUI.SetUI_Loading("Error adding QR scans, try again in a few minutes...", true);
                                        await UniTask.WaitForSeconds(2.0f);
                                        loadingUI.SetUI_Loading("", false);
                                    }


                                }

                                // you can optionally open the wallet automatically for the user as well
                            }
                            else
                            {
                                loadingUI.SetUI_Loading("Error adding QR scans, try again in a few minutes...", true);
                                await UniTask.WaitForSeconds(2.0f);
                                loadingUI.SetUI_Loading("", false);
                            }
                        }
                        else
                        {
                            // it means there is no data in the user's model, we can still upload something
                        }
                    }
                }
                catch (System.Exception ex)
                {
                    loadingUI.SetUI_Loading("Error adding QR scans, try again in a few minutes...", true);
                    await UniTask.WaitForSeconds(2.0f);
                    loadingUI.SetUI_Loading("", false);
                    Debug.LogError("Error decoding QR: " + ex.Message);
                }
            }

            await UniTask.Delay((int)(scanInterval * 1000)); // Wait before scanning again
        }

        isScanning = false;
    }



    // private async UniTask ScanQRCodeAsync()
    // {
    //     isScanning = true;

    //     while (camTexture.isPlaying)
    //     {
    //         if (camTexture.width > 100)
    //         {
    //             try
    //             {
    //                 var data = barcodeReader.Decode(camTexture.GetPixels32(), camTexture.width, camTexture.height);
    //                 if (data != null)
    //                 {
    //                     Debug.Log("✅ QR Found: " + data.Text);

    //                     var qrValue = data.Text;

    //                     var discountData = new DiscountModel
    //                     {
    //                         shop = "defaultName",
    //                         user = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Id,
    //                         value = qrValue
    //                     };

    //                     // since this discount is added in its relative backend part, we need to update the current user as well..
    //                     var client = SupabaseManager.Instance.SupabaseClient;
    //                     var authUser = client.Auth.CurrentUser;
    //                     UserModel userModelToUpdate = null;

    //                     var userDataInDatabase = await SocialLoginManager.Instance.FetchUserData(authUser.Email);
    //                     if (userDataInDatabase != null)
    //                     {
    //                         // Upload updated model/data
    //                         Debug.Log($"data exists already so we are updating");
    //                         int currentDiscount = userDataInDatabase.totalDiscountCollected; // Now it's an int
    //                         int newDiscount = currentDiscount + int.Parse(qrValue); // Add the new discount value


    //                         var updatedModel = new UserModel
    //                         {
    //                             id = authUser.Id,
    //                             authId = userDataInDatabase.authId,
    //                             email = userDataInDatabase.email,
    //                             shopScannedForQRName = "DefaultName",
    //                             shopScannedForQRTimeStamp = null,
    //                             username = $"{userDataInDatabase.username}",
    //                             totalDiscountCollected = newDiscount // Use updated discount value
    //                         };

    //                         userModelToUpdate = updatedModel;

    //                     }
    //                     else
    //                     {
    //                         // If user data doesn't exist, create a new entry
    //                         var newModel = new UserModel
    //                         {
    //                             id = authUser.Id,
    //                             authId = authUser.Id,
    //                             email = authUser.Email,
    //                             shopScannedForQRName = "DefaultName",
    //                             shopScannedForQRTimeStamp = null,
    //                             username = $"{SocialLoginManager.Instance.GetUsernameFromEmail(authUser.Email)}",
    //                             totalDiscountCollected = 0 // Initially set to 0
    //                         };

    //                         userModelToUpdate = newModel;
    //                     }


    //                     // Await the async Supabase call
    //                     var isDiscountAdded = await SocialLoginManager.Instance.UpdateDiscountTable(discountData);
    //                     //var isUserUpdated = await SocialLoginManager.Instance.UpdateUserTable(userModelToUpdate);

    //                     // updating the data in the users table
    //                     try
    //                     {
    //                         var response = await client.From<UserModel>()
    //                         .Upsert(userModelToUpdate); // Using upsert to create the new record
    //                         Debug.Log($"User updated successfully!, previous totalDiscountsValue: {userDataInDatabase.totalDiscountCollected}, new value is {userModelToUpdate.totalDiscountCollected}");
    //                     }
    //                     catch (Exception e)
    //                     {
    //                         Debug.Log($"Updating user error {e.Message}");
    //                     }

    //                     // Debug.Log($"Data addition status {isDiscountAdded}, user update status {isUserUpdated}");

    //                     // if data is added successfully, show a UI message
    //                     if (isDiscountAdded)
    //                     {
    //                         var confirmUI = CitySimulatorUIManager.Instance.GetConfirmUI();
    //                         var pouchUI = CitySimulatorUIManager.Instance.PouchUI;

    //                         confirmUI.AnimateDuckyDollar(pouchUI.GetComponent<RectTransform>());

    //                         confirmUI.SetUI_Confirm((isConfirmed) =>
    //                         {
    //                             Debug.Log($"confirmation is {isConfirmed}");
    //                             // do anything else based on either confirmed or not confirmed
    //                         }, $"A discount of {qrValue}% for the shop DEFAULT NAME has been added to your pouch", true);
    //                     }

    //                     if (resultText != null)
    //                         resultText.text = "QR Result: " + data.Text;

    //                     HandleQRResult(data.Text);

    //                     camTexture.Stop();  // Stop scanning after finding one
    //                     break; // Exit the loop after a successful scan
    //                 }
    //             }
    //             catch (System.Exception ex)
    //             {
    //                 Debug.LogError("Error decoding QR: " + ex.Message);
    //             }
    //         }

    //         await UniTask.Delay((int)(scanInterval * 1000)); // Wait before scanning again
    //     }

    //     isScanning = false;
    // }


    #region Dummy QR Test

#if UNITY_EDITOR
    [ContextMenu("🧪 Test QR Scan (Dummy Data)")]
    private async void TestQRScan()
    {
        Debug.Log("🧪 Simulating QR Scan...");

        // Simulate dummy QR value
        string dummyQRValue = "25"; // you can change this to test discount values

        var discountData = new DiscountModel
        {
            shop = "defaultName",
            user = "test_user_id",
            value = dummyQRValue
        };

        // since this discount is added in its relative backend part, we need to update the current user as well..
        var client = SupabaseManager.Instance.SupabaseClient;
        var authUser = client.Auth.CurrentUser;
        UserModel userModelToUpdate = null;

        var userDataInDatabase = await SocialLoginManager.Instance.FetchUserData(authUser.Email);
        if (userDataInDatabase != null)
        {
            Debug.Log($"Data exists already in the supabase, totalDiscountCollected : {userDataInDatabase.totalDiscountCollected}");

            // Ensure totalDiscountCollected is valid as an integer
            int currentDiscount = userDataInDatabase.totalDiscountCollected;

            // Update the discount with the new value
            int newDiscount = currentDiscount + int.Parse(dummyQRValue);

            var updatedModel = new UserModel
            {
                id = authUser.Id,
                authId = userDataInDatabase.authId,
                email = userDataInDatabase.email,
                //shopScannedForQRName = "DefaultName",
                //shopScannedForQRTimeStamp = null,
                username = $"{userDataInDatabase.username}",
                totalDiscountCollected = newDiscount // Store as integer
            };

            userModelToUpdate = updatedModel;

            // Now, we can update the user data with the `upsert` method:
            try
            {
                var response = await client.From<UserModel>()
                    .Upsert(userModelToUpdate); // Using upsert to create/update the record
                Debug.Log("User data updated successfully!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error updating user data: {ex.Message}");
            }
        }
        else
        {
            // If user data doesn't exist, create a new entry
            var newModel = new UserModel
            {
                authId = authUser.Id,
                email = authUser.Email,
                //shopScannedForQRName = "DefaultName",
                //shopScannedForQRTimeStamp = null,
                username = $"{SocialLoginManager.Instance.GetUsernameFromEmail(authUser.Email)}",
                totalDiscountCollected = 0  // Initially set to 0 as integer
            };

            userModelToUpdate = newModel;

            // Now, we can insert the new user data:
            try
            {
                var response = await client.From<UserModel>()
                    .Upsert(userModelToUpdate); // Using upsert to create the new record
                Debug.Log("New user data added successfully!");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error adding new user data: {ex.Message}");
            }
        }

        Debug.Log($"🧩 Dummy discount prepared: {discountData.value}% for {discountData.shop}");

        // Simulate the same async call (you can comment this out if you don’t want network calls)
        bool isDiscountAdded = true; // ← pretend the Supabase update worked
                                     // bool isDiscountAdded = await SocialLoginManager.Instance.UpdateDiscount(discountData);

        if (isDiscountAdded)
        {
            // Now since the discount is added, we need to show the ducky dollar animation
            var confirmUI = CitySimulatorUIManager.Instance.GetConfirmUI();
            var pouchUI = CitySimulatorUIManager.Instance.PouchUI;

            confirmUI.AnimateDuckyDollar(pouchUI.GetComponent<RectTransform>());

            confirmUI.SetUI_Confirm((isConfirmed) =>
            {
                Debug.Log($"confirmation is {isConfirmed}");
                // Here you can trigger your new features or next UI steps
            }, $"A discount of {dummyQRValue}% for the shop DEFAULT NAME has been added to your pouch", true);
        }

        if (resultText != null)
            resultText.text = "QR Result: " + dummyQRValue;

        HandleQRResult(dummyQRValue);

        Debug.Log("✅ Dummy QR Scan Completed!");
    }
#endif







    #endregion

    // Handle the QR result (points for now)
    private void HandleQRResult(string qrValue)
    {
        if (int.TryParse(qrValue, out int amount))
        {
            PouchManager.Instance?.TryAddDiscount(amount);
        }
        else
        {
            Debug.LogWarning("⚠ QR must be a number for now (points). Example: '5'");
        }
    }
}
