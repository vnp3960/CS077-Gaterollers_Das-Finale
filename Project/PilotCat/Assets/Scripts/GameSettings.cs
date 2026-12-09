using UnityEngine;
using PilotCat.Core;

// Player settings, saved in PlayerPrefs so they're still there after the game is closed.
// Kept separate from the save game, so starting a new game doesn't reset them.
public static class GameSettings
{
    const string DifficultyKey = "PilotCat_Difficulty";

    public static Difficulty CurrentDifficulty
    {
        get
        {
            // No setting yet (first launch) = Normal. A damaged value also falls back to Normal.
            int saved = PlayerPrefs.GetInt(DifficultyKey, (int)DifficultyRules.Default);
            return DifficultyRules.FromSaved(saved);
        }
        set
        {
            PlayerPrefs.SetInt(DifficultyKey, (int)value);
            PlayerPrefs.Save();
        }
    }
}