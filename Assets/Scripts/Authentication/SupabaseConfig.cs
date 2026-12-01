using UnityEngine;

[CreateAssetMenu(fileName = "SupabaseConfig", menuName = "Config/SupabaseConfig")]
public class SupabaseConfig : ScriptableObject
{
    [Header("Supabase Settings")]
    public string projectUrl = "https://YOUR_PROJECT.supabase.co";
    [TextArea] public string anonKey = "YOUR_SUPABASE_ANON_KEY";
}
