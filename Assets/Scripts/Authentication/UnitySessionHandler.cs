using System.IO;
using UnityEngine;
using Newtonsoft.Json;
using Supabase.Gotrue;
using Supabase.Gotrue.Interfaces;

public class UnitySessionHandler : IGotrueSessionPersistence<Session>
{
    private const string FileName = "supabase_session.json";
    private static string PathOnDisk => Path.Combine(Application.persistentDataPath, FileName);

    public void SaveSession(Session session)
    {
        if (session == null) return;
        try
        {
            var json = JsonConvert.SerializeObject(session);
            File.WriteAllText(PathOnDisk, json);
            Debug.Log($"[SessionHandler] 💾 Saved session to: {PathOnDisk}");
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionHandler] SaveSession error: " + e.Message);
        }
    }

    public Session? LoadSession()
    {
        try
        {
            if (!File.Exists(PathOnDisk))
            {
                Debug.Log("[SessionHandler] No saved session file. Path: " + PathOnDisk);
                return null;
            }

            var json = File.ReadAllText(PathOnDisk);
            if (string.IsNullOrWhiteSpace(json))
            {
                Debug.LogWarning("[SessionHandler] Session file empty.");
                return null;
            }

            var session = JsonConvert.DeserializeObject<Session>(json);
            Debug.Log("[SessionHandler] 📥 Loaded saved session.");
            return session;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionHandler] LoadSession error: " + e.Message);
            return null;
        }
    }

    public void DestroySession()
    {
        DestroyOnDisk();
    }

    public static void DestroyOnDisk()
    {
        try
        {
            if (File.Exists(PathOnDisk))
            {
                File.Delete(PathOnDisk);
                Debug.Log("[SessionHandler] 🗑️ Deleted saved session file.");
            }
            else
            {
                Debug.Log("[SessionHandler] No session file to delete.");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SessionHandler] DestroySession error: " + e.Message);
        }
    }
}
