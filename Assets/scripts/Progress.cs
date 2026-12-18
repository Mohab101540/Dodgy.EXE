using UnityEngine;

// Which level is being played and which levels are unlocked. Unlocks are saved in PlayerPrefs.
public static class Progress
{
    const string UnlockedKey = "Progress_Unlocked";
    const string ClearedPrefix = "Progress_Cleared_";

    // The level to load; survives the scene reload. Reset each Play because domain reload is off.
    public static int CurrentLevel;
    public static bool InCampaign;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        CurrentLevel = 0;
        InCampaign = false;
    }

    // How many levels can be played (the first is always open).
    public static int Unlocked => Mathf.Max(1, PlayerPrefs.GetInt(UnlockedKey, 1));

    public static bool IsCleared(int level) => PlayerPrefs.GetInt(ClearedPrefix + level, 0) == 1;

    // Marks the level cleared, opens the next one and returns the orbs earned (double the first time).
    public static int CompleteLevel(int level, int reward)
    {
        bool firstClear = !IsCleared(level);

        PlayerPrefs.SetInt(ClearedPrefix + level, 1);
        PlayerPrefs.SetInt(UnlockedKey, Mathf.Max(Unlocked, level + 2));

        int earned = firstClear ? reward * 2 : reward;
        ShopData.AddOrbs(earned);
        PlayerPrefs.Save();
        return earned;
    }
}
