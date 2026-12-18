<div align="center">

# 💾 Pilot Cat — Save and Restore Progress

**By Luisa Ramirez** · Team Gateroller (`CS077`)

[![Storage](https://img.shields.io/badge/Storage-PlayerPrefs%20%2B%20JSON-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/SaveManager.cs)
[![Demo](https://img.shields.io/badge/Demo-Save.mp4-2563eb?labelColor=2a140c)](Save.mp4)

[SaveManager.cs](../../Project/PilotCat/Assets/Scripts/SaveManager.cs) · [ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs) · [PauseManager.cs](../../Project/PilotCat/Assets/Scripts/PauseManager.cs) · [MainMenu.cs](../../Project/PilotCat/Assets/Scripts/MainMenu.cs) · [Watch Save.mp4](Save.mp4)

</div>

---

## 📖 Overview

Pilot Cat saves and restores active flight progress across `SaveManager` ([SaveManager.cs](../../Project/PilotCat/Assets/Scripts/SaveManager.cs)), `PauseManager` ([PauseManager.cs](../../Project/PilotCat/Assets/Scripts/PauseManager.cs)), `ScoreKeeper` ([ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs)), `PlayerMover`, and `MainMenu` ([MainMenu.cs](../../Project/PilotCat/Assets/Scripts/MainMenu.cs)).

- **Saving Progress:** When the player pauses mid-flight and selects **Save** (`PauseManager.SaveGame()`, blocked during the BOSSDOGG boss fight, briefing, or ended runs), `ScoreKeeper.SaveCurrentProgress()` packages meaningful state into `PilotCatSaveData`—**Cat Nip** count, **Fish Snacks** count, enemy **kills**, the plane's **X/Y/Z** coordinates, and active **shield** state—serializes it via `JsonUtility.ToJson`, and persists it in `PlayerPrefs` under the `PilotCat_SaveData` key.
- **Restoring Progress:** As shown in [Save.mp4](Save.mp4), returning to the Main Menu (or reopening the game) enables the **Load** button whenever `SaveManager.HasSave()` is true. Clicking **Load** sets `SaveManager.PendingLoad = true` and opens `MainScene`, where `ScoreKeeper.ApplyLoadedSave()` restores cargo into `CargoHold` and `PilotInventory`, restores kills, calls `PlayerMover.RestoreState()` to reposition Duke and reactivate any saved shield, refreshes the HUD (`14 / 50` Cat Nip, `2` Fish, `18 ×2` Kills), and resumes flight with `"Progress Loaded!"`.

> [!IMPORTANT]
> **Invalid & Corrupted Save Protection:** `SaveManager.LoadGame()` routes raw JSON through `SaveManager.ParseAndValidate()`, which guards empty strings, wraps deserialization in `try/catch` to clear malformed JSON via `DeleteSave()` and return `null` so `ScoreKeeper.Start()` falls back cleanly to `ShowBriefing()` (`"Invalid or corrupted save ignored."`), and clamps negative counts or non-finite `NaN`/`Infinity` coordinates before applying state.

---

## 🔄 Save, Restore & Recovery Flow

| Scenario | Game Behavior | Key Methods & Files |
| :--- | :--- | :--- |
| **Save Mid-Flight** | Serializes `catNip`, `fishSnacks`, `kills`, `playerX/Y/Z`, and `hasShield` to `PilotCat_SaveData` and displays `"Game Saved!"`. | `PauseManager.SaveGame()` · `ScoreKeeper.SaveCurrentProgress()` |
| **Quit & Reload** | Enables **Load** when `HasSave()` is true; restores exact cargo, kills, position, and shield with `"Progress Loaded!"`. | `MainMenu.LoadGame()` · `ScoreKeeper.ApplyLoadedSave()` · [Save.mp4](Save.mp4) |
| **Missing Save** | Disables **Load** on Main Menu; `LoadGame()` displays `"No saved game found!"`. | `SaveManager.HasSave()` · [MainMenu.cs](../../Project/PilotCat/Assets/Scripts/MainMenu.cs) |
| **Corrupted / Invalid JSON** | `ParseAndValidate()` catches `JsonUtility` exceptions, deletes the corrupted key (`DeleteSave()`), clamps negative/`NaN` values, and falls back to `ShowBriefing()`. | `SaveManager.ParseAndValidate()` · `ScoreKeeper.Start()` |

---

## 📸 In-Game Screenshots

| 1. Pause & Save (`14 / 50`, `"Game Saved!"`) | 2. Main Menu (`Load` Enabled) | 3. Restored Flight (`"Progress Loaded!"`) |
| :---: | :---: | :---: |
| ![Pause & Save Mid-Flight](CS077_SAVE_PAUSE.png) | ![Main Menu Load Button Enabled](CS077_SAVE_MAINMENU_LOAD.png) | ![Restored Flight State](CS077_SAVE_LOADED.png) |
