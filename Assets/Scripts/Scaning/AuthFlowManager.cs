using UnityEngine;

public class AuthFlowManager : MonoBehaviour
{
    public static AuthFlowManager Instance;

    [Header("Panels")]
    public GameObject splashPanel;
    public GameObject loginPanel;
    public GameObject newUserPanel;
    public GameObject signupPanel;
    public GameObject countdownPanel;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        ShowSplash();
    }

    // -------------------------
    // SPLASH
    // -------------------------
    public void OnSplashStart()
    {
        var user = SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser;
        if (user != null)
        {
            Debug.Log("✅ User already logged in → Countdown");
            ShowCountdown();
        }
        else
        {
            Debug.Log("⚠ No session found → Login");
            ShowLogin();
        }
    }

    public void ShowSplash()
    {
        splashPanel.SetActive(true);
        loginPanel.SetActive(false);
        newUserPanel.SetActive(false);
        signupPanel.SetActive(false);
        countdownPanel.SetActive(false);
    }

    // -------------------------
    // LOGIN
    // -------------------------
    public void ShowLogin()
    {
        splashPanel.SetActive(false);
        loginPanel.SetActive(true);
        newUserPanel.SetActive(false);
        signupPanel.SetActive(false);
        countdownPanel.SetActive(false);
    }

    // -------------------------
    // NEW USER
    // -------------------------
    public void ShowNewUser()
    {
        splashPanel.SetActive(false);
        loginPanel.SetActive(false);
        newUserPanel.SetActive(true);
        signupPanel.SetActive(false);
        countdownPanel.SetActive(false);
    }

    // -------------------------
    // SIGNUP
    // -------------------------
    public void ShowSignup()
    {
        splashPanel.SetActive(false);
        loginPanel.SetActive(false);
        newUserPanel.SetActive(false);
        signupPanel.SetActive(true);
        countdownPanel.SetActive(false);
    }

    // -------------------------
    // COUNTDOWN
    // -------------------------
    public void ShowCountdown()
    {
        splashPanel.SetActive(false);
        loginPanel.SetActive(false);
        newUserPanel.SetActive(false);
        signupPanel.SetActive(false);
        countdownPanel.SetActive(true);
    }
}
