using System;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_MarkTrailItem : MonoBehaviour
    {
        [SerializeField] TMP_Text _distanceText;
        [SerializeField] TMP_Text _timeText;

        public void SetMarkTrailItem(double distanceMeters, DateTimeOffset? scannedAt)
        {
            if (_distanceText != null)
                _distanceText.text = FormatTripDistance(distanceMeters);

            if (_timeText != null)
                _timeText.text = FormatTripTime(scannedAt);
        }

        static string FormatTripDistance(double meters)
        {
            if (meters <= 0)
                return "+ 0.0 km";

            double km = meters / 1000.0;
            return $"+ {km:0.0} km";
        }

        static string FormatTripTime(DateTimeOffset? scannedAt)
        {
            if (!scannedAt.HasValue)
                return "";

            var local = scannedAt.Value.ToLocalTime().DateTime;
            var now = DateTime.Now;

            if (local.Date == now.Date)
                return $"Today, {local.ToString("h:mm tt", CultureInfo.InvariantCulture)}";

            return local.ToString("MMM dd, h:mm tt", CultureInfo.InvariantCulture);
        }
    }
}
