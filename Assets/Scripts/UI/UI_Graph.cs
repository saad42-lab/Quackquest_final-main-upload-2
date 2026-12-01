using DashingDuck.Enums;
using DG.Tweening.Core;
using TMPro;
using UnityEngine;

namespace DashingDuck.Business
{
    /// <summary>
    /// Represents a single graph (Day, Month, or Year).
    /// Holds references to its UI_Bar elements and manages updates.
    /// </summary>
    public class UI_Graph : MonoBehaviour
    {
        [Header("Graph Settings")]
        public GraphType CurrentGraphType;

        [Header("Bars")]
        public UI_Bar[] Bars;   // Assign all bar references here (30, 12, or 1)


        public GameObject BarScrollContent;  // inside is the horizontal scroll e.g all the months for the day graph

        public UI_TimeContent[] TimeContentUI;

        public TMP_Text TimeContentMainHeadingText;

        void Start()
        {
            foreach (var ui in TimeContentUI) ui.ClickEvent += OnClickTimeContent;
        }

        private void OnClickTimeContent(string content, GraphType graphType)
        {
            Debug.Log($"Click registered on ui graph side");
            TimeContentMainHeadingText.text = content;
        }

        void OnDisable()
        {
            foreach (var ui in TimeContentUI) ui.ClickEvent -= OnClickTimeContent;
        }
        public void SetDayBarsByMonthYear(int year, int month)
        {
            int days = DateTime.DaysInMonth(year, month);

            for (int i = 0; i < Bars.Length; i++)
            {
                if (Bars[i] == null) continue;
                Bars[i].gameObject.SetActive(i < days);
            }

            Debug.Log($"📅 Day Graph Bars Active = {days} (Year={year}, Month={month})");
        }

        // Now all we know that there are 3 main types of grapsh, so we need different scrolls depedning on the type of the graph

    }
}
