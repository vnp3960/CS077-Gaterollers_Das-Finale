using UnityEngine;
using PilotCat.Core;

// Saves the top 10 in PlayerPrefs so it's still there after the game is closed.
// A damaged save is thrown away instead of crashing the game.
public static class LeaderboardStore
{
    const string Key = "PilotCat_Leaderboard";

    public static Leaderboard Load()
    {
        Leaderboard board = null;
        string json = PlayerPrefs.GetString(Key, "");

        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                board = JsonUtility.FromJson<Leaderboard>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("Leaderboard save was damaged, starting a fresh one: " + e.Message);
            }
        }

        if (board == null) board = new Leaderboard();
        board.Repair();   // removes broken entries, sorts, keeps the top 10
        return board;
    }

    public static void Save(Leaderboard board)
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(board));
        PlayerPrefs.Save();
    }

    public static void Clear()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}