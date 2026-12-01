public class LeaderboardData
{
    public string Name;
    /// <summary>1-based leaderboard position.</summary>
    public int Rank;
    /// <summary>Coins / treasure claim count (shown with coin icon).</summary>
    public int TotalDiscountsCollected;
    /// <summary>Total distance covered across claims (meters).</summary>
    public double DistanceMeters;
    /// <summary>Optional pre-formatted distance text (e.g. "8.42 mi").</summary>
    public string DistanceDisplay;
    /// <summary>Total meters walked to historic landmarks (own column in the row).</summary>
    public double LandmarkMeters;
    /// <summary>Total walking steps (coins + landmarks).</summary>
    public long Steps;
}

public class LeaderboardDataQ
{
    public string Name;
    /// <summary>Coins / treasure claim count.</summary>
    public int TotalDiscountsCollected;
    /// <summary>Legacy field — also used as rounded meters when needed.</summary>
    public int QRItemCount;
    /// <summary>Total distance covered across claims (meters). Ranking uses this.</summary>
    public double DistanceMeters;
    /// <summary>Total meters walked to historic landmarks.</summary>
    public double LandmarkMeters;
    /// <summary>Total walking steps (coins + landmarks).</summary>
    public long Steps;
}

[System.Serializable]
public class ScanInfo
{
    public string QRName;
    public bool IsActive;
    public string Content;
    public string uuid;
}


[System.Serializable]
public class ScanInfoListWrapper
{
    public List<ScanInfo> items;
}
