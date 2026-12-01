using UnityEngine;

namespace DashingDuck.UI
{
    public class UI_SocialLogin : MonoBehaviour
    {
        public GameObject[] AndroidLogins;
        public GameObject[] AppleLogins;

        private void OnEnable()
        {
#if UNITY_IOS
            // iOS → show Apple, hide Android
            SetActiveGroup(AppleLogins, true);
            SetActiveGroup(AndroidLogins, false);
#else
            // Android + Editor + others → show Android, hide Apple
            SetActiveGroup(AndroidLogins, true);
            SetActiveGroup(AppleLogins, false);
#endif
        }

        private void SetActiveGroup(GameObject[] group, bool state)
        {
            if (group == null) return;

            foreach (var go in group)
            {
                if (go != null)
                    go.SetActive(state);
            }
        }
    }
}
