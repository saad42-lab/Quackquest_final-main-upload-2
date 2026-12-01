using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using DashingDuck.Enums;
using TMPro;
using Unity.VisualScripting;
using DashingDuck.UI;
using DashingDuck.Admin;
using UnityEngine.UI;

namespace DashingDuck.Business
{
    public class BusinessGraphManager : MonoBehaviour
    {
        public UI_Graph[] GraphUIs;  // contains the charts for day/month/year charts

        public List<UserScanInfo> BusinessStatsData = new List<UserScanInfo>();

        public GraphType CurrentSelectedGraphType;
        public GameObject[] buttonsG;

        public string MonthNameSelected;
        public string YearNameSelected;

        private bool showRedeemed = false;
        private Sprite unselectedButtonSprite;
        private Sprite selectedButtonSprite;
        const float SelectedButtonScale = 1.12f;


        void Start()
        {
            CacheGraphButtonSprites();
            for (int i = 0; i < (buttonsG != null ? buttonsG.Length : 0); i++)
            {
                if (buttonsG[i] == null) continue;
                var img = buttonsG[i].GetComponent<Image>();
                bool selected = img != null && selectedButtonSprite != null && img.sprite == selectedButtonSprite;
                float scale = selected ? SelectedButtonScale : 1f;
                buttonsG[i].transform.localScale = new Vector3(scale, scale, scale);
            }
            foreach (var ui in GraphUIs) foreach (var timeContent in ui.TimeContentUI) timeContent.ClickEvent += OnClickTimeContent;
        }

        private void CacheGraphButtonSprites()
        {
            if (buttonsG == null || buttonsG.Length < 2) return;
            var dayImg = buttonsG[0] != null ? buttonsG[0].GetComponent<Image>() : null;
            var monthImg = buttonsG[1] != null ? buttonsG[1].GetComponent<Image>() : null;
            if (dayImg != null) unselectedButtonSprite = dayImg.sprite;
            if (monthImg != null) selectedButtonSprite = monthImg.sprite;
        }

        private void SetGraphButtonImage(int index, bool selected)
        {
            if (buttonsG == null || index < 0 || index >= buttonsG.Length || buttonsG[index] == null) return;
            var img = buttonsG[index].GetComponent<Image>();
            if (img == null) return;
            Sprite sprite = selected ? selectedButtonSprite : unselectedButtonSprite;
            if (sprite != null) img.sprite = sprite;
            img.color = Color.white;
            float scale = selected ? SelectedButtonScale : 1f;
            buttonsG[index].transform.localScale = new Vector3(scale, scale, scale);
        }


        public void OnToggleRedeem()
        {
            showRedeemed = !showRedeemed;
        }

        private async Task FetchDataForStats()
        {
            UI_Loading loadingUI = null;
            if (UserUIManager.Instance == null) loadingUI = AdminUIManager.Instance.LoadingUI;
            else loadingUI = UserUIManager.Instance.LoadingUI;

            loadingUI.SetUI_Loading("Fetching stats...", true);

            var response = await SocialLoginManager.Instance.FetchBusinessUserData(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email);

            if (response != null)
            {
                loadingUI.SetUI_Loading("", false);

                var scanInfoList = JsonHelper.ToJsonList<UserScanInfo>(response.scanInfo);

                if (scanInfoList.Count > 0)
                {
                    BusinessStatsData = scanInfoList;
                }
                else
                {
                    loadingUI.SetUI_Loading("No current data for stats...", true);
                    await UniTask.WaitForSeconds(2.5f);
                    loadingUI.SetUI_Loading("", false);
                }
            }

            else
            {
                loadingUI.SetUI_Loading("Error fetching stats, try again in a few minutes...", true);
                await UniTask.WaitForSeconds(1.5f);
                loadingUI.SetUI_Loading("", false);
            }
        }

        [ContextMenu("Check Stats")]
        private async void UpdateStatsUI()
        {
            if (BusinessStatsData == null || BusinessStatsData.Count < 1)
                await FetchDataForStats();

            if (BusinessStatsData == null || BusinessStatsData.Count < 1)
                return;

            var activeGraph = GraphUIs.FirstOrDefault(g => g.CurrentGraphType == CurrentSelectedGraphType);
            if (activeGraph == null) return;

            // 🔄 Reset all bars first
            foreach (var bar in activeGraph.Bars)
                bar.BarImg.fillAmount = 0f;

            // 🔍 Apply Redeem/Scanned filter
            var filteredData = showRedeemed
                ? BusinessStatsData.Where(s => s.IsRedeemed).ToList()
                : BusinessStatsData.Where(s => !s.IsRedeemed).ToList();

            // 🧮 Group data based on graph type
            var groups = new Dictionary<int, int>();

            foreach (var stat in filteredData)
            {
                DateTime time = DateTime.Parse(stat.ScannedAtUtc);

                // ---------------- 📅 DAILY GRAPH ----------------
                if (CurrentSelectedGraphType == GraphType.day)
                {
                    if (string.IsNullOrEmpty(MonthNameSelected)) continue;

                    int selectedMonthNumber = DateTime.ParseExact(
                        MonthNameSelected, "MMMM", System.Globalization.CultureInfo.InvariantCulture
                    ).Month;

                    if (time.Month == selectedMonthNumber)
                    {
                        int day = time.Day;
                        if (!groups.ContainsKey(day)) groups[day] = 0;
                        groups[day]++;
                    }
                }

                // ---------------- 🗓️ MONTHLY GRAPH ----------------
                else if (CurrentSelectedGraphType == GraphType.month)
                {
                    if (string.IsNullOrEmpty(YearNameSelected)) continue;

                    int selectedYear = int.Parse(YearNameSelected);

                    if (time.Year == selectedYear)
                    {
                        int month = time.Month;
                        if (!groups.ContainsKey(month)) groups[month] = 0;
                        groups[month]++;
                    }
                }

                // ---------------- 📆 YEARLY GRAPH ----------------
                else if (CurrentSelectedGraphType == GraphType.year)
                {
                    if (string.IsNullOrEmpty(YearNameSelected)) continue;

                    int selectedYear = int.Parse(YearNameSelected);
                    if (time.Year == selectedYear)
                    {
                        if (!groups.ContainsKey(selectedYear)) groups[selectedYear] = 0;
                        groups[selectedYear]++;
                    }
                }
            }

            // 📊 Apply grouped values to bars
            foreach (var kvp in groups)
            {
                int index = (CurrentSelectedGraphType == GraphType.year) ? 0 : kvp.Key - 1; // only 1 bar for year graph
                if (index >= 0 && index < activeGraph.Bars.Length)
                {
                    float fill = Mathf.Min(1f, kvp.Value * 0.05f);
                    activeGraph.Bars[index].BarImg.fillAmount = fill;
                }
            }

            Debug.Log($"✅ Stats updated for [{CurrentSelectedGraphType}] | " +
                      $"Mode: {(showRedeemed ? "Redeemed" : "Scanned")} | " +
                      $"Month: {MonthNameSelected}, Year: {YearNameSelected}");
        }





        private void OnClickTimeContent(string content, GraphType graphType)
        {


            // if (graphType == GraphType.day)
            // {
            //     // we have 12 months to navigate among, as there are 30 days for each month
            //     MonthNameSelected = content;

            //     UpdateStatsUI();
            // }
            if (graphType == GraphType.day)
            {
                MonthNameSelected = content;

                // ✅ resolve year (default 2025 if empty)
                int year = 2025;
                if (!string.IsNullOrEmpty(YearNameSelected))
                    int.TryParse(YearNameSelected, out year);

                // ✅ month number from month name ("February" etc)
                int month = DateTime.ParseExact(
                    MonthNameSelected, "MMMM", System.Globalization.CultureInfo.InvariantCulture
                ).Month;

                // ✅ find day graph and set visible bars
                var dayGraph = GraphUIs.FirstOrDefault(g => g.CurrentGraphType == GraphType.day);
                if (dayGraph != null)
                    dayGraph.SetDayBarsByMonthYear(year, month);

                UpdateStatsUI();
            }

            else if (graphType == GraphType.month)
            {
                // now we will start from year 2025 and all the way to 2026
                YearNameSelected = content;
                SetGraphButtonImage(0, false);
                SetGraphButtonImage(1, true);
                SetGraphButtonImage(2, false);



                UpdateStatsUI();
            }
            else
            {
                SetGraphButtonImage(0, false);
                SetGraphButtonImage(1, false);
                SetGraphButtonImage(2, true);

                UpdateStatsUI();
            }

        }
        public void OnClickDay()
        {
            SetGraphButtonImage(0, true);
            SetGraphButtonImage(1, false);
            SetGraphButtonImage(2, false);


            SetGraph(GraphType.day);
        }

        public void OnClickMonth()
        {
            // switch to month times
            SetGraph(GraphType.month);
        }

        public void OnClickYear()
        {
            // switch to year times
            SetGraph(GraphType.year);
        }

        private void SetGraph(GraphType graphType)
        {
            foreach (var ui in GraphUIs) ui.gameObject.SetActive(false);
            GraphUIs.Where(ui => ui.CurrentGraphType == graphType)?.FirstOrDefault().gameObject.SetActive(true);

            CurrentSelectedGraphType = graphType;

            if (graphType == GraphType.month)
            {
                OnClickTimeContent("2025", graphType);
            }

            else if (graphType == GraphType.year)
            {
                OnClickTimeContent("", graphType);
            }
        }


        void OnDisable()
        {
            foreach (var ui in GraphUIs) foreach (var timeContent in ui.TimeContentUI) timeContent.ClickEvent -= OnClickTimeContent;
        }
    }


}
