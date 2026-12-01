// #if UNITY_EDITOR
// using UnityEngine;

// public class DeepLinkSimulator : MonoBehaviour
// {
//     [Header("Paste your Supabase reset URL here (from the email)")]
//     [TextArea(3, 6)]
//     public string TestURL;

//     [ContextMenu("▶ Simulate Deep Link")]
//     public async void SimulateDeepLink()
//     {
//         if (string.IsNullOrEmpty(TestURL))
//         {
//             Debug.LogWarning("⚠️ Please paste your Supabase reset URL first!");
//             return;
//         }

//         Debug.Log($"🧩 Simulating deep link activation in Editor:\n{TestURL}");

//         if (MobileDeepLinkHandler.Instance != null)
//         {
//             await MobileDeepLinkHandler.Instance.OnDeepLinkActivated(TestURL);
//             Debug.Log("✅ Deep link simulation complete!");
//         }
//         else
//         {
//             Debug.LogError("❌ MobileDeepLinkHandler.Instance not found in scene!");
//         }
//     }
// }
// #endif
