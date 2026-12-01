using Cysharp.Threading.Tasks;
using DashingDuck;
using DashingDuck.Enums;
using DashingDuck.UI;
using UnityEngine;
using UnityEngine.EventSystems;


public class UI_NavigationItem : MonoBehaviour, IPointerClickHandler
{
    public UI_Scale _scaleUI;
    private NavigationManager _manager;

    [SerializeField] private CityNavigationType _navigationType;

    private List<UI_Leaderboard> _spawnedLeaderboardList = new List<UI_Leaderboard>();

    // Scale contents
    [SerializeField] private UI_Scale _trophyScaleUI;
    [SerializeField] private UI_Scale _paperClipScaleUI;
    [SerializeField] private UI_Scale _profileScaleUI;
    [SerializeField] private UI_Scale _locationScaleUI;
    [SerializeField] private UI_Scale _markTrailScaleUI;
    [SerializeField] UI_BubbleAnimation _bubbleUIIfAny;
    private async void Start()
    {
        _scaleUI = GetComponent<UI_Scale>();
        await UniTask.WaitUntil(() => NavigationManager.Instance != null);
        _manager = FindFirstObjectByType<NavigationManager>();
    }

    public async void OnPointerClick(PointerEventData eventData)
    {
        var result = await LoadDataAsPerNavigationType(_navigationType);

        if (result) _manager.OnNavItemClicked(this);
    }

    public async Task<bool> LoadDataAsPerNavigationType(CityNavigationType navigationType)
    {
        var loadingUI = CitySimulatorUIManager.Instance.GetLoadingUI();


        if (navigationType == CityNavigationType.trophy)
        {
            loadingUI.SetUI_Loading("Loading...", true);

            // setting placeholder until ranked data loads
            string userName;
            var currentEmail = SupabaseManager.Instance?.SupabaseClient?.Auth?.CurrentUser?.Email;
            if (Session.IsGuest || string.IsNullOrEmpty(currentEmail))
                userName = "Guest";
            else
                userName = SocialLoginManager.Instance.GetUsernameFromEmail(currentEmail);

            CitySimulatorUIManager.Instance.SetLeaderBoardUserNameText(userName);

            _trophyScaleUI.StartScaling();
            _paperClipScaleUI.StopScaling();
            _profileScaleUI.StopScaling();
            _locationScaleUI.StopScaling();
            if (_markTrailScaleUI != null) _markTrailScaleUI.StopScaling();

            foreach (var leaderboard in _spawnedLeaderboardList) Destroy(leaderboard.gameObject);
            _spawnedLeaderboardList.Clear();

            var parent = CitySimulatorUIManager.Instance.LeaderboardParent;
            var leaderboardPrefab = CitySimulatorUIManager.Instance.LeaderboardPrefabUI;

            // Rank by TOTAL distance covered across treasure claims (meters)
            var rankedUsers = await SocialLoginManager.Instance.RankUsersByTreasureClaimCount(20);

            if (rankedUsers != null && rankedUsers.Count > 0)
            {
                _bubbleUIIfAny.SetUI_BubbleAnimation("Join now...");

                for (int i = 0; i < rankedUsers.Count; i++)
                {
                    var entry = rankedUsers[i];
                    var newLeaderboardUI = Instantiate(leaderboardPrefab, parent);
                    newLeaderboardUI.SetUI_Leaderboard(new LeaderboardData()
                    {
                        Name = entry.Name,
                        Rank = i + 1,
                        TotalDiscountsCollected = entry.TotalDiscountsCollected, // coins
                        DistanceMeters = entry.DistanceMeters,
                        LandmarkMeters = entry.LandmarkMeters,
                        Steps = entry.Steps
                    });

                    _spawnedLeaderboardList.Add(newLeaderboardUI);
                }

                CitySimulatorUIManager.Instance.ResetLeaderboardScrollToTop();

                loadingUI.SetUI_Loading("", false);
                CloseMapListBtns();

                return true;
            }

            loadingUI.SetUI_Loading("Couldn't find any leaderboard data", true);
            await UniTask.WaitForSeconds(1.5f);
            loadingUI.SetUI_Loading("", false);
            CloseMapListBtns();

            return false;
        }

        else if (navigationType == CityNavigationType.paperClip)
        {
            _profileScaleUI.StopScaling();
            _locationScaleUI.StopScaling();
            _trophyScaleUI.StopScaling();
            if (_markTrailScaleUI != null) _markTrailScaleUI.StopScaling();
            _paperClipScaleUI.StartScaling();
            CloseMapListBtns();

            return true;
        }

        else if (navigationType == CityNavigationType.markTrail)
        {
            loadingUI.SetUI_Loading("Loading...", true);
            await CitySimulatorUIManager.Instance.RefreshMarkTrail();
            loadingUI.SetUI_Loading("", false);

            _profileScaleUI.StopScaling();
            _locationScaleUI.StopScaling();
            _trophyScaleUI.StopScaling();
            _paperClipScaleUI.StopScaling();
            if (_markTrailScaleUI != null) _markTrailScaleUI.StartScaling();
            CloseMapListBtns();

            return true;
        }

        else if (navigationType == CityNavigationType.profile)
        {
            // make sure this is a user and not a business user
            if (SupabaseManager.Instance.SelectedGameType == GameType.Business)
            {
                CitySimulatorUIManager.Instance.GetConfirmUI().SetUI_Confirm(isConfirmed => { }, "Switch to user to make customization purchases...", true);
                return false;
            }

            if (Session.IsGuest)
            {
                CitySimulatorUIManager.Instance.GuestMessageUI.SetUI_GuesMessage("Sign in to customize your profile and access more features...", true);
                return false;
            }

            // also make a temporary check for IAP until and unless the bundle is uploaded on play console

            // if (CitySimulatorUIManager.Instance.IsTestingForIAP)
            // {
            //     CitySimulatorUIManager.Instance.GetConfirmUI().SetUI_Confirm(isConfirmed => { }, "You can use the in-app purchasing once the bundle is live on play console...", true);
            //     return false;
            // }



            _paperClipScaleUI.StopScaling();
            _trophyScaleUI.StopScaling();
            _locationScaleUI.StopScaling();
            if (_markTrailScaleUI != null) _markTrailScaleUI.StopScaling();

            _profileScaleUI.StartScaling();

            if (CitySimulatorUIManager.Instance.IsTestingForIAP) await CitySimulatorUIManager.Instance.LoadShopContentOffline();
            else await CitySimulatorUIManager.Instance.LoadShopContent();
            CloseMapListBtns();

            return true;
        }

        else if (navigationType == CityNavigationType.location)
        {
            _locationScaleUI.StartScaling();
            _paperClipScaleUI.StopScaling();
            _trophyScaleUI.StopScaling();
            _profileScaleUI.StopScaling();
            if (_markTrailScaleUI != null) _markTrailScaleUI.StopScaling();
            CloseMapListBtns();
            return true;
        }

        return false;
    }

    public void OnClickPaperClipCross()
    {
        _paperClipScaleUI.StopScaling();
        CrossGeneral();
    }

    public void OnClickMarkTrailCross()
    {
        if (_markTrailScaleUI != null) _markTrailScaleUI.StopScaling();
        CrossGeneral();
    }

    public void OnClickTrophyCross()
    {
        _trophyScaleUI.StopScaling();
        CrossGeneral();
    }

    public void OnClickProfileCross()
    {
        _profileScaleUI.StopScaling();
        CrossGeneral();
    }

    public void OnClickLocationCross()
    {
        _locationScaleUI.StopScaling();
        CrossGeneral();
    }


    void CrossGeneral()
    {
        Camera.main.GetComponent<MapCamera2>().enabled = true;

        CitySimulatorUIManager.Instance.ListViewBtn.gameObject.SetActive(true);
        // CitySimulatorUIManager.Instance.duckCanvasPanel.gameObject.SetActive(false);


    }
    public void CloseMapListBtns()
    {
        //tAdd
        CitySimulatorUIManager.Instance.ListViewBtn.gameObject.SetActive(false);
        CitySimulatorUIManager.Instance.MapViewBtn.gameObject.SetActive(false);
    }
}