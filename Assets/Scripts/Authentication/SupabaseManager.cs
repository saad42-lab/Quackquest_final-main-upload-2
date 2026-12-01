using UnityEngine;
using Supabase;
using Supabase.Gotrue;
using System.Threading.Tasks;
using DashingDuck.Enums;

public class SupabaseManager : MonoBehaviour
{
    public static SupabaseManager Instance { get; private set; }

    [Header("Supabase Config")]
    [SerializeField] private SupabaseConfig config; // ScriptableObject with projectUrl + anonKey

    public Supabase.Client SupabaseClient { get; private set; }
    public bool IsInitialized;

    [Tooltip("The game supports 3 main types to deal with, 1- user, 2- business and 3- admin, also one account made for one type can't be used for any other type")]
    public GameType SelectedGameType;


    [Header("Debug")]
    public bool verboseLogging = true;

    public bool AutoLoginOnBusinessMainMenu;

    public async void OnSelectGameTypeUser()
    {
        SelectedGameType = GameType.User;
    }
    public async void OnSelectGameTypeBusiness()
    {
        SelectedGameType = GameType.Business;
    }

    private async void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }


        IsInitialized = false;

        Instance = this;
        DontDestroyOnLoad(gameObject);
        DebugLog("SupabaseManager.Awake()");
        await Initialize();
    }

    public async Task Initialize()
    {
        if (IsInitialized) return;

        if (config == null || string.IsNullOrWhiteSpace(config.projectUrl) || string.IsNullOrWhiteSpace(config.anonKey))
        {
            DebugError("❌ SupabaseConfig not set or keys empty. Assign a ScriptableObject with Project URL + Anon Key.");
            return;
        }

        DebugLog("Initializing Supabase client...");
        var options = new SupabaseOptions
        {
            AutoConnectRealtime = false,
            AutoRefreshToken = true,
            SessionHandler = new UnitySessionHandler()
        };

        SupabaseClient = new Supabase.Client(config.projectUrl, config.anonKey, options);
        await SupabaseClient.InitializeAsync();

        // ✅ Proper session restore using SetSessionAsync()
        var handler = new UnitySessionHandler();
        var savedSession = handler.LoadSession();
        if (savedSession != null && !string.IsNullOrEmpty(savedSession.AccessToken))
        {
            try
            {
                DebugLog("📥 Restoring saved session via SetSessionAsync...");
                await SupabaseClient.Auth.SetSession(savedSession.AccessToken, savedSession.RefreshToken);
                DebugLog("✅ Session restored for user: " + SupabaseClient.Auth.CurrentUser?.Email);
            }
            catch (System.Exception ex)
            {
                DebugWarn("⚠️ Failed to restore session: " + ex.Message);
            }
        }
        else
        {
            DebugLog("No valid saved session found.");
        }

        IsInitialized = true;
        DebugLog("✅ Supabase initialized with UnitySessionHandler.");
        DebugLog("Auth.CurrentUser: " + (SupabaseClient.Auth.CurrentUser != null ? SupabaseClient.Auth.CurrentUser.Email : "null"));
    }

    // -----------------------------
    // AUTH
    // -----------------------------
    public async Task<bool> SignUp(string email, string password)
    {
        try
        {
            DebugLog($"[SignUp] email='{email}' passLen={(password?.Length ?? 0)}");
            var session = await SupabaseClient.Auth.SignUp(email, password);
            DebugLog("✅ Signed up: " + session.User.Email);
            return true;
        }
        catch (System.Exception ex)
        {
            DebugWarn("⚠️ SignUp failed: " + ex.Message + "\n" + ex.StackTrace);
            return false;
        }
    }

    public async Task<bool> Login(string email, string password)
    {
        try
        {
            DebugLog($"[Login] email='{email}' passLen={(password?.Length ?? 0)}");
            var session = await SupabaseClient.Auth.SignIn(email, password);
            DebugLog("✅ Logged in: " + session.User.Email);

            // 🔥 Save session after login
            new UnitySessionHandler().SaveSession(session);

            return true;
        }
        catch (System.Exception ex)
        {
            DebugError("❌ Login failed: " + ex.Message + "\n" + ex.StackTrace);
            return false;
        }
    }

    public async Task ForgotPassword(string email)
    {
        try
        {
            DebugLog("[ForgotPassword] email='" + email + "'");
            await SupabaseClient.Auth.ResetPasswordForEmail(email);
            DebugLog("📧 Password reset email sent.");
        }
        catch (System.Exception ex)
        {
            DebugError("Reset password failed: " + ex.Message + "\n" + ex.StackTrace);
        }
    }

    public string GetCurrentUserEmail()
    {
        return SupabaseClient.Auth.CurrentUser?.Email ?? "No user logged in";
    }

    public void Logout()
    {
        DebugLog("Logout()");
        try
        {
            SupabaseClient.Auth.SignOut();
        }
        finally
        {
            UnitySessionHandler.DestroyOnDisk();
        }
        DebugLog("👋 Logged out and cleared saved session.");
    }

    // ---- Debug helpers ----
    private void DebugLog(string msg) { if (verboseLogging) Debug.Log("[Supabase] " + msg); }
    private void DebugWarn(string msg) { if (verboseLogging) Debug.LogWarning("[Supabase] " + msg); }
    private void DebugError(string msg) { Debug.LogError("[Supabase] " + msg); }
}
