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
        if (data == null) return;
        string json = JsonUtility.ToJson(data);
        PlayerPrefs.SetString(SaveKey, json);
        PlayerPrefs.Save();
    }

    public static PilotCatSaveData LoadGame()
    {
        if (!HasSave()) return null;
        string json = PlayerPrefs.GetString(SaveKey);
        return ParseAndValidate(json);
    }

    public static PilotCatSaveData ParseAndValidate(string json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;

        try
        {
            PilotCatSaveData data = JsonUtility.FromJson<PilotCatSaveData>(json);
            if (data == null) return null;

            data.catNip = Mathf.Max(0, data.catNip);
            data.fishSnacks = Mathf.Max(0, data.fishSnacks);
            data.kills = Mathf.Max(0, data.kills);
            if (float.IsNaN(data.playerX) || float.IsInfinity(data.playerX)) data.playerX = 0f;
            if (float.IsNaN(data.playerY) || float.IsInfinity(data.playerY)) data.playerY = 0f;
            if (float.IsNaN(data.playerZ) || float.IsInfinity(data.playerZ)) data.playerZ = 0f;

            return data;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Corrupted or invalid save data ignored: " + e.Message);
            DeleteSave();
            return null;
        }
    }

    public static void DeleteSave()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
}