using System;
using System.Globalization;
using DashingDuck;
using DashingDuck.Scriptables;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    public class UI_TreasureWallet : MonoBehaviour
    {
        [SerializeField] Button _redeemBtn;
        [SerializeField] TMP_Text _treasureNameText;
        [SerializeField] TMP_Text _treasureDiscountText;
        [SerializeField] TMP_Text _treasureStatusText;
        [SerializeField] Image _treasureImage;
        [SerializeField] TMP_Text _expireText;
        [SerializeField] Image _redeemImage;
        [SerializeField] Image _statusImage;
        [SerializeField] Image _expireIcon;
        [SerializeField] Sprite _inactiveStatusSprite;
        [SerializeField] Sprite _expiredIconSprite;
        [SerializeField] GameObject _inactiveStatusBar;
        [SerializeField] Sprite _disabledRedeemSprite;
        [SerializeField] TMP_Text _locationText;
        [SerializeField] Image _locationIcon;
        [SerializeField] Sprite _grayLocationIconSprite;

        private TreasureInfo _treasureInfo;
        public TreasureInfo GetTreasureInfo() => _treasureInfo;

        Sprite _defaultStatusSprite;
        Sprite _defaultExpireIconSprite;
        Sprite _defaultRedeemSprite;
        Sprite _defaultLocationIconSprite;
        Color _defaultRedeemColor = Color.white;
        Color _defaultTreasureColor = Color.white;
        Color _defaultLocationTextColor = Color.white;
        Vector2 _defaultTreasureSize;
        bool _defaultsCached;

        public UnityEvent<TreasureInfo> OnClick_RedeemBtnEvent;

        public void SetUI_TreasureWallet(TreasureInfo treasureInfo)
        {
            _treasureInfo = treasureInfo;

            CacheDefaults();

            if (_treasureNameText != null)
                _treasureNameText.text = treasureInfo.TreasureName;

            if (_treasureDiscountText != null)
                _treasureDiscountText.text = treasureInfo.TreasureDiscount.ToString("F2");

            ApplyTreasureImage(treasureInfo);

            bool hasExpireWindow = TryGetExpiry(treasureInfo, out bool isTimeExpired, out TimeSpan remaining);
            bool isUsable = treasureInfo.TreasureStatus && !isTimeExpired;

            if (_statusImage != null)
                _statusImage.gameObject.SetActive(isUsable);

            if (_inactiveStatusBar != null)
                _inactiveStatusBar.SetActive(!isUsable);

            if (_expireText != null)
            {
                if (isTimeExpired)
                {
                    _expireText.text = "Expired";
                    _expireText.color = new Color(0.85f, 0.22f, 0.22f, 1f);
                }
                else if (hasExpireWindow)
                {
                    _expireText.text = FormatExpiresIn(remaining);
                    _expireText.color = new Color(0.6509804f, 0.6509804f, 0.5647059f, 1f);
                }
            }

            if (_expireIcon != null)
            {
                _expireIcon.sprite = isTimeExpired && _expiredIconSprite != null
                    ? _expiredIconSprite
                    : _defaultExpireIconSprite;
                _expireIcon.color = Color.white;
            }

            if (_redeemImage != null)
            {
                _redeemImage.sprite = !isUsable && _disabledRedeemSprite != null
                    ? _disabledRedeemSprite
                    : _defaultRedeemSprite;
                _redeemImage.color = _defaultRedeemColor;
            }

            if (_treasureImage != null)
                _treasureImage.color = isUsable ? _defaultTreasureColor : new Color(0.38f, 0.38f, 0.38f, 1f);

            ApplyLocation(treasureInfo, isUsable);

            if (_redeemBtn != null)
            {
                _redeemBtn.interactable = isUsable;
                _redeemBtn.onClick.RemoveAllListeners();
                _redeemBtn.onClick.AddListener(() =>
                {
                    if (_treasureInfo == null || !_treasureInfo.TreasureStatus)
                        return;

                    if (TryGetExpiry(_treasureInfo, out bool expiredNow, out _) && expiredNow)
                        return;

                    OnClick_RedeemBtnEvent?.Invoke(_treasureInfo);
                });
            }
        }

        /// <summary>
        /// Same pouch card, used for a scanned historic landmark: name, picture, address, scan date.
        /// No discount and no redeem button.
        /// </summary>
        public void SetUI_Landmark(string landmarkName, string address, Texture2D picture, DateTimeOffset? scannedAt)
        {
            _treasureInfo = null;
            CacheDefaults();

            if (_treasureNameText != null) _treasureNameText.text = landmarkName;
            if (_treasureDiscountText != null) _treasureDiscountText.text = "Historic landmark";

            if (_treasureImage != null)
            {
                _treasureImage.color = _defaultTreasureColor;
                if (picture != null)
                {
                    _treasureImage.preserveAspect = true;
                    _treasureImage.rectTransform.sizeDelta = _defaultTreasureSize;
                    _treasureImage.sprite = Sprite.Create(picture, new Rect(0, 0, picture.width, picture.height),
                        new Vector2(0.5f, 0.5f));
                }
            }

            if (_statusImage != null) _statusImage.gameObject.SetActive(true);
            if (_inactiveStatusBar != null) _inactiveStatusBar.SetActive(false);

            if (_expireText != null)
            {
                _expireText.text = scannedAt.HasValue
                    ? "Scanned " + scannedAt.Value.ToLocalTime().ToString("MMM d, yyyy", CultureInfo.InvariantCulture)
                    : "Scanned";
                _expireText.color = new Color(0.6509804f, 0.6509804f, 0.5647059f, 1f);
            }
            if (_expireIcon != null) { _expireIcon.sprite = _defaultExpireIconSprite; _expireIcon.color = Color.white; }

            if (_locationText != null)
            {
                _locationText.text = address ?? "";
                _locationText.color = _defaultLocationTextColor;
            }
            if (_locationIcon != null) { _locationIcon.sprite = _defaultLocationIconSprite; _locationIcon.color = Color.white; }

            if (_redeemBtn != null)
            {
                _redeemBtn.onClick.RemoveAllListeners();
                _redeemBtn.gameObject.SetActive(false);
            }
        }

        void CacheDefaults()
        {
            if (_defaultsCached) return;

            if (_statusImage != null)
                _defaultStatusSprite = _statusImage.sprite;
            if (_expireIcon != null)
                _defaultExpireIconSprite = _expireIcon.sprite;
            if (_redeemImage != null)
            {
                _defaultRedeemSprite = _redeemImage.sprite;
                _defaultRedeemColor = _redeemImage.color;
            }

            if (_treasureImage != null)
            {
                _defaultTreasureColor = _treasureImage.color;
                _defaultTreasureSize = _treasureImage.rectTransform.sizeDelta;
            }

            if (_locationIcon != null)
                _defaultLocationIconSprite = _locationIcon.sprite;

            if (_locationText != null)
                _defaultLocationTextColor = _locationText.color;

            _defaultsCached = true;
        }

        void ApplyTreasureImage(TreasureInfo treasureInfo)
        {
            if (_treasureImage == null || treasureInfo == null)
                return;

            if (string.IsNullOrEmpty(treasureInfo.TreasureImageIndex))
                return;

            if (!int.TryParse(treasureInfo.TreasureImageIndex, out int index) || index < 0)
                return;

            BusinessIconsSO iconsSO = null;
            if (CitySimulatorManager.Instance != null)
                iconsSO = CitySimulatorManager.Instance.GetBusinessIconsSO();
            else if (TreasureHuntManager.Instance != null)
                iconsSO = TreasureHuntManager.Instance.GetBusinessIconsSO();

            if (iconsSO == null)
                return;

            var icons = iconsSO.GetAllIcons();
            if (icons == null || index >= icons.Length)
                return;

            var sprite = icons[index];
            if (sprite == null)
                return;

            _treasureImage.preserveAspect = true;
            _treasureImage.rectTransform.sizeDelta = _defaultTreasureSize;
            _treasureImage.sprite = sprite;
        }

        void ApplyLocation(TreasureInfo treasureInfo, bool isUsable)
        {
            if (_locationText != null)
            {
                _locationText.text = FormatDistanceAway(treasureInfo);
                _locationText.color = isUsable
                    ? _defaultLocationTextColor
                    : new Color(0.55f, 0.55f, 0.55f, 1f);
            }

            if (_locationIcon != null)
            {
                _locationIcon.sprite = !isUsable && _grayLocationIconSprite != null
                    ? _grayLocationIconSprite
                    : _defaultLocationIconSprite;
                _locationIcon.color = Color.white;
            }
        }

        static string FormatDistanceAway(TreasureInfo info)
        {
            if (info == null)
                return "";

            if (GPSManager.Instance != null)
            {
                double miles = CalculateDistanceMiles(
                    GPSManager.Instance.CurrentLatitude,
                    GPSManager.Instance.CurrentLongitude,
                    info.Latitude,
                    info.Longitude);

                if (!double.IsNaN(miles) && !double.IsInfinity(miles))
                    return $"{miles:F1} mi away";
            }

            return string.IsNullOrEmpty(info.Address) ? "" : info.Address;
        }

        static double CalculateDistanceMiles(double lat1, double lon1, double lat2, double lon2)
        {
            const double R = 3958.8;

            double dLat = Mathf.Deg2Rad * (float)(lat2 - lat1);
            double dLon = Mathf.Deg2Rad * (float)(lon2 - lon1);

            double a =
                Mathf.Sin((float)dLat / 2) * Mathf.Sin((float)dLat / 2) +
                Mathf.Cos((float)(lat1 * Mathf.Deg2Rad)) *
                Mathf.Cos((float)(lat2 * Mathf.Deg2Rad)) *
                Mathf.Sin((float)dLon / 2) *
                Mathf.Sin((float)dLon / 2);

            double c = 2 * Mathf.Atan2(Mathf.Sqrt((float)a), Mathf.Sqrt((float)(1 - a)));
            return R * c;
        }

        static bool TryGetExpiry(TreasureInfo info, out bool isExpired, out TimeSpan remaining)
        {
            isExpired = false;
            remaining = TimeSpan.Zero;
            if (info == null || info.TreasureFrequency <= 0f)
                return false;

            if (!TryParseScanTime(info.LockedDateAndTime, out DateTime scannedAtUtc))
                return false;

            DateTime expireAtUtc = scannedAtUtc.AddHours(info.TreasureFrequency);
            remaining = expireAtUtc - DateTime.UtcNow;
            if (remaining <= TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
                isExpired = true;
            }

            return true;
        }

        static bool TryParseScanTime(string raw, out DateTime scannedAtUtc)
        {
            scannedAtUtc = default;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTimeOffset dto))
            {
                scannedAtUtc = dto.UtcDateTime;
                return true;
            }

            if (DateTime.TryParse(raw, CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out DateTime dt))
            {
                scannedAtUtc = dt.Kind == DateTimeKind.Utc ? dt : dt.ToUniversalTime();
                return true;
            }

            return false;
        }

        static string FormatExpiresIn(TimeSpan remaining)
        {
            int days = (int)remaining.TotalDays;
            int hours = remaining.Hours;
            int minutes = remaining.Minutes;
            return $"Expires in {days}d {hours}h {minutes}m";
        }
    }
}
