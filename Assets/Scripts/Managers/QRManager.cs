using UnityEngine;
using UnityEngine.UI; // Needed for RawImage
using ZXing;
using ZXing.QrCode;

namespace DashingDuck
{
    public static class QRManager
    {
        /// <summary>
        /// Generated a QR code with contents in it
        /// </summary>
        /// <param name="data">Make sure the data is in numeric form</param>
        /// <returns>a Texture2D so we can use it back in some raw image</returns>
        public static Texture2D GenerateQrCode(string data, int size = 256)
        {
            if (string.IsNullOrEmpty(data))
            {
                Debug.LogWarning("GenerateQrCode: Data is null or empty");
                return null;
            }

            try
            {
                var writer = new BarcodeWriter
                {
                    Format = BarcodeFormat.QR_CODE,
                    Options = new QrCodeEncodingOptions
                    {
                        Width = size,
                        Height = size,
                        Margin = 1
                    }
                };

                Color32[] pixels = writer.Write(data);

                // RGBA32 is safest for PNG + mobile galleries
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                texture.SetPixels32(pixels);
                texture.Apply();

                return texture;
            }
            catch (System.Exception ex)
            {
                Debug.LogError($"❌ QR generation failed: {ex.Message}");
                return null;
            }
        }
    }
}