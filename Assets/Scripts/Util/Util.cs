using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TeaSort
{
    public static class Util
    {
        // Audios
        public static string MusicVolumeName = "MusicVolume";
        public static string SFXVolumeName = "SFXVolume";
        public static string MasterVolumeName = "MasterVolume";
        public static string SensitivityVolumeName = "SensitivityVolume";

        public static float DefaultVolume = .2f;
        public static string MuteName = "Mute";
        public static string RandomID() => UnityEngine.Random.Range(0, 1000).ToString();

        public static int RandomOrderNumber()
        {
            // Possible even numbers between 2 and 12: 2, 4, 6, 8, 10, 12
            int[] evenNumbers = { 4, 6, 8, 10, 12 };
            int randomIndex = UnityEngine.Random.Range(0, evenNumbers.Length);
            return evenNumbers[randomIndex];
        }

        public static bool ColorsAreEqual(Color a, Color b, float tolerance = 0.01f)
        {
            return Mathf.Abs(a.r - b.r) < tolerance &&
                   Mathf.Abs(a.g - b.g) < tolerance &&
                   Mathf.Abs(a.b - b.b) < tolerance &&
                   Mathf.Abs(a.a - b.a) < tolerance;
        }

        public static string GetDescription(this Enum value)
        {
            var field = value.GetType().GetField(value.ToString());
            var attribute = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
            return attribute == null ? value.ToString() : attribute.Description;
        }

        /// <summary>
        /// Inserts spaces before each capital letter in a CamelCase or PascalCase string.
        /// Example: "GetYourOrder" → "Get Your Order"
        /// </summary>
        public static string SplitCamelCase(string input)
        {
            if (string.IsNullOrEmpty(input))
                return input;

            // Adds a space before each capital letter except the first one
            return Regex.Replace(input, "(?<!^)([A-Z])", " $1");
        }


        /// <summary>
        /// Returns a slightly darker version of the input color.
        /// </summary>
        /// <param name="color">Original color</param>
        /// <param name="darkenAmount">How much to darken (0 to 1, default 0.2)</param>
        /// <returns>Darker color</returns>
        public static Color GetDarkerColor(Color color, float darkenAmount = 0.2f)
        {
            // Convert RGB to HSV
            Color.RGBToHSV(color, out float h, out float s, out float v);
            // Reduce brightness
            v = Mathf.Clamp01(v - darkenAmount);
            // Convert back to RGB
            Color darkerColor = Color.HSVToRGB(h, s, v);
            darkerColor.a = color.a; // preserve alpha
            return darkerColor;
        }

        /// <summary>
        /// Returns a contrasting background color for a given main color.
        /// The background will be slightly darker and less saturated.
        /// </summary>
        /// <param name="mainColor">The main color (sachet color)</param>
        /// <param name="darkenAmount">How much to darken brightness (0 to 1, default 0.2)</param>
        /// <param name="desaturateAmount">How much to reduce saturation (0 to 1, default 0.2)</param>
        /// <returns>Contrasting background color</returns>
        public static Color GetContrastingBackground(Color mainColor, float darkenAmount = 0.2f,
            float desaturateAmount = 0.2f)
        {
            // Convert to HSV
            Color.RGBToHSV(mainColor, out float h, out float s, out float v);

            // Reduce brightness/value
            v = Mathf.Clamp01(v - darkenAmount);

            // Reduce saturation
            s = Mathf.Clamp01(s * (1 - desaturateAmount));

            // Convert back to RGB
            Color bgColor = Color.HSVToRGB(h, s, v);
            bgColor.a = mainColor.a; // preserve alpha
            return bgColor;
        }
        
        public static string CleanInput(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";

            // Remove ALL invisible unicode control characters
            s = Regex.Replace(s, @"\p{C}+", "");

            // Remove double spaces
            s = Regex.Replace(s, @"\s{2,}", " ");

            return s.Trim();
        }

        
        /// <summary>
        /// Splits an address into numeric part and text part.
        /// Example: "123 George Street" → ("123", "George Street")
        /// </summary>
        public static (string numberPart, string textPart) SplitAddress(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
                return ("", "");

            address = address.Trim();

            // Extract leading digits (handles 55A, 902B etc)
            int index = 0;
            while (index < address.Length && 
                   (char.IsDigit(address[index]) || char.IsLetter(address[index])))
            {
                index++;
            }

            // number part (first segment)
            string number = address.Substring(0, index).Trim();

            // remaining text
            string text = address.Substring(index).Trim();

            return (number, text);
        }

        // ✅ Returns true only if the address belongs to St. Augustine / Florida region
        public static bool IsAddressValid(string street, string city, string state)
        {
            Debug.Log($"Validity status 1, street: {street}, city: {city}, state: {state}");

            if (string.IsNullOrWhiteSpace(street) ||
                string.IsNullOrWhiteSpace(city) ||
                string.IsNullOrWhiteSpace(state))
            {
                Debug.LogWarning("❌ Address fields cannot be empty.");
                return false;
            }

            string streetNorm = street.Trim().ToLower();
            string cityNorm = city.Trim().ToLower();
            string stateNorm = state.Trim().ToLower();

            //---------------------------------------------------------------------
            // ✅ Known valid city / neighborhood names
            //---------------------------------------------------------------------
            HashSet<string> validCities = new HashSet<string>
            {
                "st augustine",
                "st. augustine",
                "saint augustine",
                "st augustine beach",
                "st. augustine beach",
                "saint augustine beach",
                "vilano beach",
                "anastasia island",
                "lincolnville",
                "uptown st augustine",
                "davis shores",
                "north city",
                "downtown st augustine"
            };

            //---------------------------------------------------------------------
            // ✅ Valid state names & abbreviations
            //---------------------------------------------------------------------
            HashSet<string> validStates = new HashSet<string>
            {
                "fl",
                "florida",
                "floridia" // common typo
            };

            //---------------------------------------------------------------------
            // ✅ Known major streets (core area of St Augustine)
            //---------------------------------------------------------------------
            HashSet<string> validStreets = new HashSet<string>
            {
                "king street", "san marco avenue", "avila street", "cordova street",
                "riberia street", "mlk avenue", "mlk jr avenue", "ponce de leon boulevard",
                "orange street", "cathedral place", "hypolita street", "george street",
                "cathedral street", "bridge street", "cedar street", "valencia street",
                "marine street", "palencia street", "king st",
                "us 1", "us-1", "route 1", "avenida menendez", "mlk jr blvd",
                "treasury street", "seville street", "saragossa street", "cordova st"
            };

            //---------------------------------------------------------------------
            // ✅ Street name validation — must not be empty (no number required)
            //---------------------------------------------------------------------
            bool streetLooksValid = !string.IsNullOrWhiteSpace(street);

            //---------------------------------------------------------------------
            // ✅ Check matches
            //---------------------------------------------------------------------
            bool cityMatch = validCities.Contains(cityNorm);
            bool stateMatch = validStates.Contains(stateNorm);

            bool streetMatch = false;
            foreach (string validStreet in validStreets)
            {
                if (streetNorm.Contains(validStreet))
                {
                    streetMatch = true;
                    break;
                }
            }

            // Map (Mapbox) se mili streets bhi valid hain
            if (!streetMatch && DashingDuck.UI.MapStreetNames.KnownLower.Contains(streetNorm))
                streetMatch = true;

            Debug.Log(
                $"Validity status 2 streetValid: {streetLooksValid}, cityMatch: {cityMatch}, stateMatch: {stateMatch}, streetMatch: {streetMatch}");

            bool valid = streetLooksValid && cityMatch && stateMatch && streetMatch;

            if (valid)
            {
                Debug.Log($"✅ Address validated: {street}, {city}, {state}");
            }
            else
            {
                Debug.LogWarning($"❌ Address must be within St. Augustine, Florida region.\n" +
                                 $"StreetMatch:{streetMatch}, CityMatch:{cityMatch}, StateMatch:{stateMatch}");
            }

            return valid;
        }
    }

    public static class Gameplay
    {
        public static bool IsGameStillRunning = false;
    }
}


// Serialized classes
[Serializable]
public class LevelComplexityData
{
    [Tooltip("The grid base IDs that are included in thsi list will not be shown in the level")]
    public List<string> GridBasesToExclude = new List<string>();

    [Tooltip("These are going to be the colors required for the customers and teaBags at each level")]
    public List<Color> LevelColors = new List<Color>();

    public int[] PerCustomerTotalOrders = Array.Empty<int>();
    public int[] PerCustomerQuestionMark = Array.Empty<int>();

    public int TotalCustomersAllowed = 2;

    public int MaxTeaBagsPerCluster = 2;
}

/// <summary>
/// Used when the game ends either with win or loss, so we can show some user specific data at the end
/// </summary>
[Serializable]
public class GameEndData
{
    public bool HasWon;
    public int TotalTurns;
    public int TotalCustomersSatisfied;
    public string GameEndReason;
}