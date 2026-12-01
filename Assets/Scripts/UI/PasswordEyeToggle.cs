using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DashingDuck.UI
{
    /// <summary>
    /// Password fields ke "View Pass" (eye) button par click karne se password show,
    /// dobara click karne se hide hota hai.
    ///
    /// Login wale Password field ka "View Pass" button template hai. Login_Panel ke andar
    /// jin password fields (Sign Up ka Password / Confirm Password) mein eye nahi hai,
    /// unmein yeh script usi ki copy khud laga deti hai. Scene mein kuch lagane ki zaroorat nahi.
    /// </summary>
    public class PasswordEyeToggle : MonoBehaviour
    {
        const string EyeName = "View Pass";
        const string PanelName = "Login_Panel";

        static PasswordEyeToggle instance;
        readonly HashSet<int> wired = new HashSet<int>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (instance != null) return;
            var go = new GameObject("[PasswordEyeToggle]");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<PasswordEyeToggle>();
        }

        void OnEnable()  => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => Setup();

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            wired.Clear();
            Setup();
        }

        void Setup()
        {
            // 1) Pehle se bane eye buttons dhundo
            Button template = null;
            var buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var b in buttons)
            {
                if (b == null || b.name != EyeName) continue;
                var field = b.transform.parent ? b.transform.parent.GetComponent<TMP_InputField>() : null;
                if (field == null) continue;

                if (template == null) template = b;
                Wire(b, field);
            }

            if (template == null) return;

            // 2) Login_Panel ke jin password fields mein eye nahi, unmein copy lagao
            var fields = FindObjectsByType<TMP_InputField>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var field in fields)
            {
                if (field == null || field.contentType != TMP_InputField.ContentType.Password) continue;
                if (!HasAncestor(field.transform, PanelName)) continue;
                if (field.transform.Find(EyeName) != null) continue;

                var eye = Instantiate(template, field.transform, false);
                eye.name = EyeName;
                eye.transform.SetAsLastSibling(); // text ke upar rahe taa ke click lage
                Wire(eye, field);
            }
        }

        void Wire(Button eye, TMP_InputField field)
        {
            if (!wired.Add(eye.GetInstanceID())) return;

            eye.onClick.AddListener(() =>
            {
                bool hidden = field.contentType == TMP_InputField.ContentType.Password;
                field.contentType = hidden
                    ? TMP_InputField.ContentType.Standard   // show
                    : TMP_InputField.ContentType.Password;  // hide
                field.ForceLabelUpdate();
            });
        }

        static bool HasAncestor(Transform t, string name)
        {
            for (var p = t; p != null; p = p.parent)
                if (p.name == name) return true;
            return false;
        }
    }
}
