using UnityEngine;

public class SplashScreenManager : MonoBehaviour
{
    public GameObject splashPanel;
    public AuthUIManager authUIManager;

    public void OnLetsGetStartedClicked()
    {
        if (SupabaseManager.Instance != null &&
            SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser != null &&
            !string.IsNullOrEmpty(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email))
        {
            authUIManager.ShowMain();
        }
        else
        {
            authUIManager.ShowLogin();
        }

        if (splashPanel) splashPanel.SetActive(false);
    }
}
