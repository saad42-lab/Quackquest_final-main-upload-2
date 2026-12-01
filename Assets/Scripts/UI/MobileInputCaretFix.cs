using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DashingDuck.UI
{
    /// <summary>
    /// Mobile par TMP_InputField ka caret (blinking cursor) show karwata hai.
    ///
    /// Wajah: TMP_InputField sirf "in-place editing" mode mein caret draw karta hai.
    /// Android/iOS par in-place editing tab hi on hoti hai jab "Hide Mobile Input"
    /// (shouldHideMobileInput) true ho. Yeh script har scene ke saare input fields
    /// par yeh setting khud laga deti hai — kisi GameObject par lagane ki zaroorat nahi.
    /// </summary>
    public class MobileInputCaretFix : MonoBehaviour
    {
        const float RescanInterval = 0.5f;   // baad mein spawn hone wale fields ke liye
        const int MinCaretWidth = 3;

        static MobileInputCaretFix instance;
        readonly HashSet<int> patched = new HashSet<int>();
        float nextScan;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (!Application.isMobilePlatform || instance != null) return;

            var go = new GameObject("[MobileInputCaretFix]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<MobileInputCaretFix>();
        }

        void OnEnable()  => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => PatchAll();

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            patched.Clear();
            PatchAll();
        }

        void Update()
        {
            if (Time.unscaledTime < nextScan) return;
            nextScan = Time.unscaledTime + RescanInterval;
            PatchAll();
        }

        void PatchAll()
        {
            var fields = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var field in fields)
            {
                if (field == null || !patched.Add(field.GetInstanceID())) continue;
                Patch(field);
            }
        }

        public static void Patch(TMP_InputField field)
        {
            // In-place editing on -> caret field ke andar dikhega
            field.shouldHideMobileInput = true;
            field.shouldHideSoftKeyboard = false;

            // Caret clearly visible ho
            if (field.caretWidth < MinCaretWidth) field.caretWidth = MinCaretWidth;
            if (field.caretBlinkRate <= 0f) field.caretBlinkRate = 0.85f;

            // Agar caret color transparent set ho to white kar do (dark green field par visible)
            if (field.customCaretColor && field.caretColor.a < 0.1f)
                field.caretColor = Color.white;
            else if (!field.customCaretColor)
            {
                field.customCaretColor = true;
                field.caretColor = Color.white;
            }
        }
    }
}
