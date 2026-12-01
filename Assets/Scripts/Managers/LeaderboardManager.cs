using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

namespace DashingDuck
{
    public class LeaderboardManager : MonoBehaviour
    {
        public UI_Leaderboard LeaderboardPrefab;
        public Transform LeaderboardParent;

        [SerializeField] private List<UI_Leaderboard> _spawnedLeaderboardUIList = new List<UI_Leaderboard>();


        public void SetFullLeaderboardData(List<LeaderboardData> leaderboardDataList)
        {
            foreach (var oldLeaderboard in _spawnedLeaderboardUIList) Destroy(oldLeaderboard.gameObject);
            _spawnedLeaderboardUIList.Clear();

            for (int i = 0; i < leaderboardDataList.Count; i++)
            {
                var leaderboardData = leaderboardDataList[i];
                if (leaderboardData.Rank <= 0)
                    leaderboardData.Rank = i + 1;

                var newLeaderboardUI = Instantiate(LeaderboardPrefab, LeaderboardParent);
                newLeaderboardUI.SetUI_Leaderboard(leaderboardData);

                _spawnedLeaderboardUIList.Add(newLeaderboardUI);
            }

            ResetScrollToTop().Forget();
        }

        /// <summary>
        /// Rows start at the TOP of the list (with 1-2 players the list was centred in the middle).
        /// </summary>
        public static void PinListToTop(Transform listParent)
        {
            var content = listParent as RectTransform;
            if (content == null) return;

            var layout = content.GetComponent<LayoutGroup>();
            if (layout != null)
            {
                var a = layout.childAlignment;
                layout.childAlignment =
                    a == TextAnchor.LowerLeft || a == TextAnchor.MiddleLeft || a == TextAnchor.UpperLeft ? TextAnchor.UpperLeft :
                    a == TextAnchor.LowerRight || a == TextAnchor.MiddleRight || a == TextAnchor.UpperRight ? TextAnchor.UpperRight :
                    TextAnchor.UpperCenter;
            }

            // a list that sizes itself to its rows must grow down from the top, not from the middle
            if (content.GetComponent<ContentSizeFitter>() != null)
            {
                content.anchorMin = new Vector2(content.anchorMin.x, 1f);
                content.anchorMax = new Vector2(content.anchorMax.x, 1f);
                content.pivot = new Vector2(content.pivot.x, 1f);
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, 0f);
            }
        }

        private async UniTaskVoid ResetScrollToTop()
        {
            if (LeaderboardParent == null) return;

            PinListToTop(LeaderboardParent);

            var scroll = LeaderboardParent.GetComponentInParent<ScrollRect>();
            if (scroll == null) return;

            await UniTask.Yield();
            Canvas.ForceUpdateCanvases();
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;

            await UniTask.Yield();
            Canvas.ForceUpdateCanvases();
            if (scroll != null)
                scroll.verticalNormalizedPosition = 1f;
        }

        public void EnableLeaderboard()
        {
            
        }

    }
}