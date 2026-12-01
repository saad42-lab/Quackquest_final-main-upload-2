using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

namespace DashingDuck
{
    public static class Gameplay
    {
        public static List<BroadcastPopupInfo> BroadcastPopupDataList = new List<BroadcastPopupInfo>();
        public static Dictionary<string, Texture2D> BroadcastingTexturesDictionary = new Dictionary<string, Texture2D>();
        public static List<CustomIconInfo> CustomIconInfoDataList = new List<CustomIconInfo>();

        public static Dictionary<string, Texture2D> CustomIconsTexturesDictionary = new Dictionary<string, Texture2D>();
        public static NotificationData CurrentNotificationData;

        // Treasure name
        public static List<TreasureInfo> TreasureInfoList = new List<TreasureInfo>();
        public static Dictionary<string, Texture2D> TreasureTexturesDictionary = new Dictionary<string, Texture2D>();  // contains the treasureID and the actual texture
    }

    public static class Session
    {
        public static bool IsGuest = false;
    }
    public static class JsonHelper
    {
        public static T ToJson<T>(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("JsonHelper.ToJson: JSON string is null or empty.");
                return default;
            }

            return JsonUtility.FromJson<T>(json);
        }

        public static List<T> ToJsonList<T>(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                Debug.LogWarning("JsonHelper.ToJsonList: JSON string is null or empty.");
                return new List<T>();
            }

            Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(json);
            return new List<T>(wrapper.items);
        }

        public static string FromJson<T>(T obj, bool prettyPrint = false)
        {
            if (obj == null)
            {
                Debug.LogWarning("JsonHelper.FromJson: Object is null.");
                return string.Empty;
            }

            return JsonUtility.ToJson(obj, prettyPrint);
        }

        public static string FromJsonList<T>(List<T> list, bool prettyPrint = false)
        {
            if (list == null || list.Count == 0)
            {
                Debug.LogWarning("JsonHelper.FromJsonList: List is null or empty.");
                return "[]";
            }

            Wrapper<T> wrapper = new Wrapper<T> { items = list.ToArray() };
            return JsonUtility.ToJson(wrapper, prettyPrint);
        }

        [Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }

    public static class QRDownloadHelper
    {
        /// <summary>
        /// Saves a Texture2D QR image either:
        /// - to persistentDataPath (Windows/Editor)
        /// - or directly to the Android Gallery using NativeGallery.
        /// </summary>
        public static void SaveQRCode(
         Texture2D qrTexture,
         string qrName,
         Action<bool, string> onComplete)
        {
            if (qrTexture == null)
            {
                Debug.LogError("SaveQRCode: Texture is null");
                onComplete?.Invoke(false, "");
                return;
            }

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string safeName = $"{qrName}_{timestamp}.png";

#if UNITY_ANDROID && !UNITY_EDITOR
   try
{
    NativeGallery.SaveImageToGallery(
        qrTexture,
        "DashingDuck_QRs",
        safeName,
        (success, path) =>
        {
            Debug.Log(success
                ? $"✅ QR saved to gallery: {path}"
                : "❌ Failed to save QR to gallery (permission likely denied)");

            onComplete?.Invoke(success, path ?? "");
        });
}
catch (Exception ex)
{
    Debug.LogError($"❌ Save failed: {ex.Message}");
    onComplete?.Invoke(false, "");
}

#elif UNITY_IOS && !UNITY_EDITOR                           
            try
            {
                NativeGallery.SaveImageToGallery(
                    qrTexture,
                    "DashingDuck_QRs",
                    safeName,
                    (success, path) =>
                    {
                        Debug.Log(success
                            ? $"✅ QR saved to Photos: {path}"
                            : "❌ Failed to save QR");

                        onComplete?.Invoke(success, path ?? "");
                    });
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ iOS save failed: {ex.Message}");
                onComplete?.Invoke(false, "");
            }

#else
            try
            {
                byte[] pngBytes = qrTexture.EncodeToPNG();
                string folderPath = Path.Combine(
                    Application.persistentDataPath,
                    "Downloaded_QRs");

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                string filePath = Path.Combine(folderPath, safeName);
                File.WriteAllBytes(filePath, pngBytes);

                Debug.Log($"✅ QR saved locally: {filePath}");
                onComplete?.Invoke(true, filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Save failed: {ex.Message}");
                onComplete?.Invoke(false, "");
            }
#endif
        }

        /// <summary>
        /// Opens a saved QR file (Editor/Windows only).
        /// </summary>
        public static void OpenSavedQR(string filePath)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (File.Exists(filePath))
            {
                Application.OpenURL($"file://{filePath}");
            }
            else
            {
                Debug.LogWarning($"⚠️ File not found at path: {filePath}");
            }
#else
            Debug.Log("ℹ️ OpenSavedQR() is only used on PC or Editor builds.");
#endif
        }
    }

    /// <summary>
    /// Used to send emails using Native Share plugin
    /// </summary>
    public static class EmailSender
    {
        public static void ShareQRPngViaEmail(string qrDataString, string qrName)
        {
            Debug.Log("=== SHARE STARTED ===");

            Texture2D qrTexture = QRManager.GenerateQrCode(qrDataString);

            if (qrTexture == null)
            {
                Debug.LogError("QR Texture is NULL");
                return;
            }

            string timeStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string safeName = $"{qrName}_{timeStamp}.png";
            string filePath = Path.Combine(Application.temporaryCachePath, safeName);

            try
            {
                byte[] pngBytes = qrTexture.EncodeToPNG();
                File.WriteAllBytes(filePath, pngBytes);

                Debug.Log($"File exists: {File.Exists(filePath)}");
                Debug.Log($"Sharing file: {filePath}");

#if UNITY_ANDROID || UNITY_IOS
                new NativeShare()
                    .AddFile(filePath)
                    .SetSubject($"QR Code - {qrName}")
                    .SetText("Hi, attached is the QR png")
                    .Share();
#else
            Debug.Log($"Saved at: {filePath}");
#endif
            }
            catch (Exception e)
            {
                Debug.LogError($"SHARE FAILED: {e.Message}");
            }
        }
    }


}