using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DashingDuck
{
    public class UI_Leaderboard : MonoBehaviour
    {
        public TMP_Text NameText;
        public TMP_Text TotalDiscountsCollected;
        public TMP_Text DistanceText;

        [Tooltip("Landmark distance column. Empty = made automatically from the distance pill.")]
        public TMP_Text LandmarkDistanceText;

        [SerializeField] TMP_Text RankText;
        [SerializeField] Image PositionImage;
        [SerializeField] Image BackgroundImage;
        [SerializeField] GameObject EndLine;

        [SerializeField] Sprite Rank1PositionSprite;
        [SerializeField] Sprite Rank2PositionSprite;
        [SerializeField] Sprite Rank3PositionSprite;
        [SerializeField] Sprite TopThreeBackgroundSprite;
        [SerializeField] Sprite OtherBackgroundSprite;

        public void SetUI_Leaderboard(LeaderboardData leaderboardData)
        {
            if (NameText != null)
                NameText.text = leaderboardData.Name;

            // Coins next to coin image in the teal pill
            if (TotalDiscountsCollected != null)
            {
                if (!TotalDiscountsCollected.gameObject.activeSelf)
                    TotalDiscountsCollected.gameObject.SetActive(true);

                TotalDiscountsCollected.text = Mathf.Max(0, leaderboardData.TotalDiscountsCollected).ToString();
            }

            if (DistanceText != null)
            {
                DistanceText.text = string.IsNullOrEmpty(leaderboardData.DistanceDisplay)
                    ? FormatDistance(leaderboardData.DistanceMeters)
                    : leaderboardData.DistanceDisplay;
            }

            // landmark distance pill hidden (final distance already includes it)
            SetSteps(leaderboardData.Steps);

            ApplyRankVisuals(Mathf.Max(1, leaderboardData.Rank));
        }

        [Tooltip("Steps line under the name. Empty = made automatically from NameText.")]
        public TMP_Text StepsText;

        /// <summary>Average walking step length; steps are worked out from the distance walked
        /// (coins + landmarks) until the phone's step counter is added.</summary>
        const double MetersPerStep = 0.762;

        private void SetSteps(long steps)
        {
            if (StepsText == null && NameText != null)
            {
                var nameRt = NameText.rectTransform;
                StepsText = Instantiate(NameText, nameRt.parent);
                StepsText.name = "StepsText";

                var rt = StepsText.rectTransform;
                rt.anchoredPosition = nameRt.anchoredPosition + new Vector2(0f, -28f);
                rt.sizeDelta = new Vector2(nameRt.sizeDelta.x, 30f);
                StepsText.enableAutoSizing = true;
                StepsText.fontSizeMin = 12;
                StepsText.fontSizeMax = 20;
                StepsText.fontStyle = FontStyles.Normal;
                StepsText.color = new Color(1f, 1f, 1f, 0.75f);
                StepsText.raycastTarget = false;

                nameRt.anchoredPosition += new Vector2(0f, 12f); // name moves up a little
            }

            if (StepsText != null)
            {
                StepsText.text = $"{System.Math.Max(0, steps):N0} steps";
            }
        }

        /// <summary>Own column (between the name and the coins): distance walked to historic landmarks.</summary>
        private void SetLandmarkDistance(double meters)
        {
            if (LandmarkDistanceText == null && DistanceText != null)
            {
                // copy the distance pill ("Distance Detail") and put it in the free space left of the coins
                var pill = DistanceText.transform.parent as RectTransform;
                if (pill == null) return;

                var copy = Instantiate(pill.gameObject, pill.parent);
                copy.name = "Landmark Distance Detail";
                var copyRt = (RectTransform)copy.transform;
                copyRt.anchoredPosition = new Vector2(32f, pill.anchoredPosition.y);
                copyRt.sizeDelta = new Vector2(170f, pill.sizeDelta.y);
                copy.transform.SetSiblingIndex(pill.GetSiblingIndex());

                // no walking icon, text uses the whole pill
                foreach (var img in copy.GetComponentsInChildren<Image>(true))
                    if (img.gameObject != copy) img.gameObject.SetActive(false);

                LandmarkDistanceText = copy.GetComponentInChildren<TMP_Text>(true);
                var rt = LandmarkDistanceText.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = new Vector2(160f, copyRt.sizeDelta.y - 6f);
                LandmarkDistanceText.alignment = TextAlignmentOptions.Center;
                LandmarkDistanceText.enableAutoSizing = true;
                LandmarkDistanceText.fontSizeMin = 12;
                LandmarkDistanceText.fontSizeMax = 26;
                LandmarkDistanceText.lineSpacing = -10;
                LandmarkDistanceText.raycastTarget = false;
            }

            if (LandmarkDistanceText != null)
                LandmarkDistanceText.text = "<size=70%>Landmark</size>\n" + FormatDistance(meters);
        }

        private void ApplyRankVisuals(int rank)
        {
            if (RankText != null)
                RankText.text = rank.ToString();

            if (PositionImage != null)
            {
                bool showMedal = rank <= 3;
                PositionImage.gameObject.SetActive(showMedal);
                if (showMedal)
                {
                    PositionImage.sprite = rank switch
                    {
                        1 => Rank1PositionSprite,
                        2 => Rank2PositionSprite,
                        _ => Rank3PositionSprite
                    };
                }
            }

            if (BackgroundImage != null)
            {
                if (rank <= 2)
                {
                    BackgroundImage.enabled = true;
                    BackgroundImage.sprite = TopThreeBackgroundSprite;
                }
                else if (rank == 3)
                {
                    BackgroundImage.enabled = true;
                    BackgroundImage.sprite = OtherBackgroundSprite;
                }
                else
                {
                    BackgroundImage.enabled = false;
                }
            }

            if (EndLine != null)
                EndLine.SetActive(rank > 3);
        }

        private static string FormatDistance(double meters)
        {
            if (meters <= 0) return "0 mi";

            double miles = meters / 1609.344;
            if (miles < 0.01)
                return $"{meters:0} m";

            return $"{miles:0.00} mi";
        }
    }
}
