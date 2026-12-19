<div align="center">

# ⚙️ Pilot Cat — Settings That Persist

**By Roman Calles & Team Gateroller** (`CS077`)

[![Settings](https://img.shields.io/badge/Settings-GameSettings%20%2B%20PlayerPrefs-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/GameSettings.cs)
[![Tests](https://img.shields.io/badge/DifficultyTests-6%2F6%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests/DifficultyTests.cs)
[![Demo](https://img.shields.io/badge/Demo-Settings.mp4-2563eb?labelColor=2a140c)](Settings.mp4)

[GameSettings.cs](../../Project/PilotCat/Assets/Scripts/GameSettings.cs) · [Difficulty.cs](../../Project/PilotCat/Assets/Scripts/Core/Difficulty.cs) · [SettingsMenu.cs](../../Project/PilotCat/Assets/Scripts/SettingsMenu.cs) · [DifficultyApplier.cs](../../Project/PilotCat/Assets/Scripts/DifficultyApplier.cs) · [DifficultyTests.cs](../../Project/PilotCat/Assets/Tests/DifficultyTests.cs) · [Watch Settings.mp4](Settings.mp4)

</div>

---

## 📖 Overview

Pilot Cat persists player settings **independently from mission save progress** so choosing a difficulty level survives closing and reopening the game—and is never wiped when a new run begins or when flight progress (`PilotCat_SaveData`) is saved or deleted.

- **Separate Persistent Key:** [GameSettings.cs](../../Project/PilotCat/Assets/Scripts/GameSettings.cs) stores `Difficulty` (`Easy = 0`, `Normal = 1`, `Hard = 2`) under the dedicated `PlayerPrefs` key `PilotCat_Difficulty`, completely separate from [SaveManager.cs](../../Project/PilotCat/Assets/Scripts/SaveManager.cs) (`PilotCat_SaveData`).
- **Immediate Save & Gameplay Tuning:** Clicking a difficulty button in [SettingsMenu.cs](../../Project/PilotCat/Assets/Scripts/SettingsMenu.cs) (`SetEasy`, `SetNormal`, `SetHard`) writes `GameSettings.CurrentDifficulty` immediately, highlights the active button, and updates the live settings panel (`Score x1 / x1.5 / x2` and enemy/heart descriptions). When `MainScene` loads, [DifficultyApplier.cs](../../Project/PilotCat/Assets/Scripts/DifficultyApplier.cs) reads `GameSettings.CurrentDifficulty` to scale Watch Dog spawn rates/speed, BossDogg health/fire rate/bullets, and player hearts (`5` Easy / `3` Normal / `2` Hard).
- **Restoration Demo:** Verified across close and reopen in [Settings.mp4](Settings.mp4).

---

## 🛡️ Setting Validation & Fallback Rules

| Setting / Method | Valid Behavior | Invalid / Damaged Input Handling |
| :--- | :--- | :--- |
| **`DifficultyRules.FromSaved(int)`** | Maps `0 → Easy`, `1 → Normal`, `2 → Hard`. | Any out-of-range or corrupted value (`-1`, `3`, `999`, `int.MinValue`) safely defaults to `Difficulty.Normal`. |
| **`DifficultyRules.ScaleInterval(interval, rate)`** | Scales spawn intervals (`interval / rate`). | Rejects zero or negative rates (`rate <= 0f`) and returns `interval` unchanged so timers cannot divide by zero. |
| **`DifficultyRules.ScaleHealth(health, mult)`** | Rounds scaled BOSSDOGG HP accurately (`25 × 1.4 = 35`). | Clamps result to at least `1` (`scaled < 1 ? 1 : scaled`) so tiny/negative multipliers never spawn an already-dead boss. |
| **`GameSettings.CurrentDifficulty`** | Reads/writes `PilotCat_Difficulty` via `PlayerPrefs`. | First launch (no key) defaults to `Normal`; invalid stored ints sanitize through `DifficultyRules.FromSaved()`. |

---

## ✅ Automated Settings & Validation Tests (`6 / 6` Passing)

All **`6 / 6`** NUnit tests in [DifficultyTests.cs](../../Project/PilotCat/Assets/Tests/DifficultyTests.cs) pass across normal, boundary, and failure cases:

- **Normal:** `SavedNumbers_LoadTheRightDifficulty` · `HigherSpawnRate_ShortensTheWait`
- **Boundary:** `JustOutsideTheRange_FallsBackToNormal` · `BossHealth_ScalesAndNeverDropsBelowOne`
- **Invalid / Failure:** `DamagedSaveValue_FallsBackToNormal` · `ZeroOrNegativeRate_LeavesTheTimerAlone`

---

## 📸 Settings UI Capture

<div align="center">

![Difficulty Settings Panel](../R13_External_Playtest_And_Revision/Retest%20Difficulty%20levels%20added.png)

</div>
