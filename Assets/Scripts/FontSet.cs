using System;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.Text;

namespace Learning
{
    public class FontSet : MonoBehaviour
    {
        public TMP_FontAsset CurrentFontAsset;

        public bool SetFontsAutomatic = false;

        private void Start()
        {
            if (SetFontsAutomatic == false) return;
            SetFont();
        }

        [ContextMenu("Set Font")]
        void SetFont()
        {
            var allFonts = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allFonts == null || allFonts.Length == 0) return;

            foreach (var font in allFonts) font.font = CurrentFontAsset;
        }
    }
}