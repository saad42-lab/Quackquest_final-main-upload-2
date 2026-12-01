using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;
using Supabase.Gotrue;
using Cysharp.Threading.Tasks;

public class AuthUIManager : MonoBehaviour
{
    [Header("Login UI")]
    public GameObject loginPanel;
    public TMP_InputField loginEmailInput;
    public TMP_InputField loginPasswordInput;
    public Button loginButton;
    public Button newUserButton;

    [Header("Signup UI")]
    public GameObject signupPanel;
    public TMP_InputField signupEmailInput;
    public TMP_InputField signupPasswordInput;
    public TMP_InputField signupConfirmPasswordInput;
    public Button signupButton;
    public Button backToLoginButton;

    [Header("Main Game UI / Next Screen")]
    public GameObject mainGamePanel;

    [Header("Feedback")]
    public TextMeshProUGUI feedbackText;

    [Header("Debug")]
    public bool verboseLogging = true;

    private bool _listenersAttached;
    private bool _busy;
    public Action LoginEvent;

    public static AuthUIManager Instance;
    public bool AutoLogin = false;

    void Awake()
    {
        Instance = this;
    }
    private async void Start()
    {
        InitBindings();
        Log("AuthUIManager.Start()");

        if (!ValidateInspectorSetup())
        {
            LogError("❌ Missing UI references on AuthUIManager. Fix fields in Inspector.");
            return;
        }

        await WaitForSupabaseReady();


        //✅ Auto login check
        DoAutoLogin();

        AttachListeners();
    }

    private async void InitBindings()
    {
        await UniTask.WaitUntil(() => SupabaseLocalAuthListener.Instance != null);
        await UniTask.WaitUntil(() => MobileDeepLinkHandler.Instance != null);

        MobileDeepLinkHandler.Instance.GoogleSigninEvent += OnSigninWithGoogle;
        SupabaseLocalAuthListener.Instance.SigninWithGoogleEvent += OnSigninWithGoogle;

    }


    private void OnSigninWithGoogle(User user)
    {
        Debug.Log($"Signin with google callback");

        // now call the auto login function
        DoAutoLogin();
    }

    public void DoAutoLogin()
    {
        if (AutoLogin)
        {
            if (SupabaseManager.Instance != null &&
            SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser != null &&
            !string.IsNullOrEmpty(SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Email))
            {
                Log("✅ Auto-login detected: " + SupabaseManager.Instance.GetCurrentUserEmail());
                ShowMain();
            }
            else
            {
                Log("No existing session. Showing Login.");
                ShowLogin();
            }
        }
        else
        {
            ShowLogin();
        }
    }

    private async Task WaitForSupabaseReady()
    {
        Log("Waiting for SupabaseManager to initialize...");
        while (SupabaseManager.Instance == null || !SupabaseManager.Instance.IsInitialized)
            await Task.Yield();
        Log("Supabase ready.");
    }

    private void AttachListeners()
    {
        if (_listenersAttached) return;

        Log("Attaching button listeners...");
        loginButton.onClick.RemoveAllListeners();
        signupButton.onClick.RemoveAllListeners();
        if (newUserButton) newUserButton.onClick.RemoveAllListeners();
        if (backToLoginButton) backToLoginButton.onClick.RemoveAllListeners();

        loginButton.onClick.AddListener(() => _ = OnLoginClicked());
        signupButton.onClick.AddListener(() => _ = OnSignupClicked());
        //if (newUserButton) newUserButton.onClick.AddListener(ShowSignup);
        if (backToLoginButton) backToLoginButton.onClick.AddListener(ShowLogin);

        _listenersAttached = true;
    }

    // ---------- LOGIN ----------
    private async Task OnLoginClicked()
    {
        if (_busy) return;
        _busy = true;

        try
        {
            string email = loginEmailInput.text.Trim();
            string pass = loginPasswordInput.text.Trim();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass))
            {
                SetFeedback("⚠️ Enter email and password.");
                return;
            }

            SetFeedback("🔄 Logging in...");
            bool success = await SupabaseManager.Instance.Login(email, pass);

            if (success)
            {
                SetFeedback("✅ Login successful!");
                Debug.Log($"User auth ID is : {SupabaseManager.Instance.SupabaseClient.Auth.CurrentUser.Id}");
                await Task.Delay(300);
                LoginEvent?.Invoke();
                ShowMain();
            }
            else
                SetFeedback("❌ Login failed. Check email/password.");
        }
        catch (System.Exception ex)
        {
            SetFeedback("❌ Login error. Check Console.");
            LogError("[LOGIN] Exception: " + ex);
        }
        finally { _busy = false; }
    }

    // ---------- SIGNUP ----------
    private async Task OnSignupClicked()
    {
        if (_busy) return;
        _busy = true;

        try
        {
            string email = signupEmailInput.text.Trim();
            string pass = signupPasswordInput.text.Trim();
            string pass2 = signupConfirmPasswordInput.text.Trim();

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(pass2))
            {
                SetFeedback("⚠️ Fill all fields.");
                return;
            }
            if (pass != pass2)
            {
                SetFeedback("⚠️ Passwords do not match!");
                return;
            }

            SetFeedback("🔄 Creating account...");
            bool success = await SupabaseManager.Instance.SignUp(email, pass);

            if (success)
            {
                SetFeedback("✅ Account created! Logging you in...");
                await Task.Delay(400);

                // 🔥 Auto-login immediately after signup
                bool autoLogin = await SupabaseManager.Instance.Login(email, pass);
                if (autoLogin)
                {
                    SetFeedback("🎉 Welcome! Logged in successfully.");
                    await Task.Delay(300);
                    ShowMain();
                }
                else
                {
                    SetFeedback("⚠️ Account created but auto-login failed. Please log in manually.");
                    ShowLogin();
                }
            }
            else
                SetFeedback("❌ Signup failed. Try again.");
        }
        catch (System.Exception ex)
        {
            SetFeedback("❌ Signup error. Check Console.");
            LogError("[SIGNUP] Exception: " + ex);
        }
        finally { _busy = false; }
    }

    // ---------- UI STATES ----------
    public void ShowLogin()
    {
        if (loginPanel) loginPanel.SetActive(true);
        if (signupPanel) signupPanel.SetActive(false);
        if (mainGamePanel) mainGamePanel.SetActive(false);
        SetFeedback("");
    }

    public void ShowSignup()
    {
        if (loginPanel) loginPanel.SetActive(false);
        if (signupPanel) signupPanel.SetActive(true);
        if (mainGamePanel) mainGamePanel.SetActive(false);
        SetFeedback("");
    }

    public void ShowMain()
    {
        if (loginPanel) loginPanel.SetActive(false);
        if (signupPanel) signupPanel.SetActive(false);
        // Keep CountDown / mainGamePanel OFF after sign-in.
        // UserBusinessOption is shown by UserUIManager.DoAfterSigning instead.
        if (mainGamePanel) mainGamePanel.SetActive(false);
        SetFeedback("");
    }

    // ---------- Helpers ----------
    private bool ValidateInspectorSetup()
    {
        bool ok = true;
        if (!loginPanel) { LogError("Missing: loginPanel"); ok = false; }
        if (!signupPanel) { LogError("Missing: signupPanel"); ok = false; }
        if (!loginEmailInput) { LogError("Missing: loginEmailInput"); ok = false; }
        if (!loginPasswordInput) { LogError("Missing: loginPasswordInput"); ok = false; }
        if (!loginButton) { LogError("Missing: loginButton"); ok = false; }
        if (!signupEmailInput) { LogError("Missing: signupEmailInput"); ok = false; }
        if (!signupPasswordInput) { LogError("Missing: signupPasswordInput"); ok = false; }
        if (!signupConfirmPasswordInput) { LogError("Missing: signupConfirmPasswordInput"); ok = false; }
        if (!signupButton) { LogError("Missing: signupButton"); ok = false; }
        return ok;
    }

    private void SetFeedback(string msg)
    {
        if (feedbackText) feedbackText.text = msg;
        Log("[FEEDBACK] " + msg);
    }

    private void Log(string msg) { if (verboseLogging) Debug.Log("[AuthUI] " + msg); }
    private void LogError(string msg) { Debug.LogError("[AuthUI] " + msg); }

    void OnDisable()
    {
        UnSubscribe();
    }

    void OnDestroy()
    {
        UnSubscribe();
    }

    void UnSubscribe()
    {
        if (!SupabaseLocalAuthListener.Instance) SupabaseLocalAuthListener.Instance.SigninWithGoogleEvent -= OnSigninWithGoogle;
        if (!MobileDeepLinkHandler.Instance) MobileDeepLinkHandler.Instance.GoogleSigninEvent -= OnSigninWithGoogle;
    }
}
