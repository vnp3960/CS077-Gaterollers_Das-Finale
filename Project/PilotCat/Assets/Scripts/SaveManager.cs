using System;
using UnityEngine;

[Serializable]
public class PilotCatSaveData
{
    public int catNip;
    public int fishSnacks;
    public int kills;
    public float playerX;
    public float playerY;
    public float playerZ;
    public bool hasShield;
}

public static class SaveManager
{
    const string SaveKey = "PilotCat_SaveData";

    // Set to true by MainMenu.LoadGame() right before loading MainScene
    public static bool PendingLoad { get; set; }

    public static bool HasSave()
    {
        return PlayerPrefs.HasKey(SaveKey) && !string.IsNullOrEmpty(PlayerPrefs.GetString(SaveKey));
    }

    public static void SaveGame(PilotCatSaveData data)
    {
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    public static PilotCatSaveData LoadGame()
    {
        if (!HasSave()) return null;
        string json = PlayerPrefs.GetString(SaveKey);
        return JsonUtility.FromJson<PilotCatSaveData>(json);
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
}