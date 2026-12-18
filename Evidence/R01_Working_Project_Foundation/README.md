<div align="center">

# ✈️ Pilot Cat — Working Project Foundation

**By Team Gateroller** (`CS077`)

[![Unity](https://img.shields.io/badge/Unity-6000.6.8f1-2a140c?logo=unity&logoColor=white)](../../Project/PilotCat)
[![Release](https://img.shields.io/badge/Release-v1.0.1%20Das%20Finale-f4be37?labelColor=2a140c)](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined)
[![Tests](https://img.shields.io/badge/EditMode%20Tests-66%2F66%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests)

[Source Code](../../Project/PilotCat) · [GitHub Release](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined) · [Play on itch.io](https://gateroller.itch.io/pilot-cat-skies-of-settaria) · [Evidence Map](../DIRECTORY.md)

</div>

---

## 📖 Overview

Our team's Unity `6000.6.8f1` project in [Project/PilotCat](../../Project/PilotCat) implements the complete 2D arcade flight shooter where Duke flies across the Catlantic, gathers **Cat Nip** and **Fish Snacks**, fights off Watch Dogs patrols and the **BOSSDOGG** airship, and finishes at either the **Catmerica Market** (`2×`) or **Settaria Orphanage** (`1×`) beacon.

> [!NOTE]
> All authored game rules are split cleanly between scene-independent C# classes inside the `PilotCat.Core` assembly (`CargoHold`, `MissionMachine`, `Health`, `Overheat`, `ScoreRules`, `DifficultyRules`, `Leaderboard`, `SpacingRules`, and `WeaveRules`) and Unity scripts in `Assets/Scripts` handling flight, UI, audio, save data, and Unity Gaming Services cloud leaderboards—backed by **`66 / 66`** passing NUnit EditMode tests across 10 fixtures in `Assets/Tests`.

---

## 🎮 Quick Run Guide

| How to Run | Details |
| :--- | :--- |
| **Play Release Build** | Download `Pilot.Cat.v1.0.1.exe` (installer) or `Pilot.Cat.v1.0.1.zip` from [GitHub Releases (`1.0.1_Finale_Refined`)](https://github.com/vnp3960/CS077-Gaterollers_Das-Finale/releases/tag/1.0.1_Finale_Refined), or play online via [itch.io](https://gateroller.itch.io/pilot-cat-skies-of-settaria). |
| **Open in Unity** | Open [Project/PilotCat](../../Project/PilotCat) in Unity `6000.6.8f1`, load `MainMenu` or `MainScene`, and press **Play**. |

### ⌨️ Controls

| Key | Action |
| :---: | :--- |
| `WASD` / `Arrow Keys` | Steer biplane across the Catlantic |
| `Space` | Fire projectiles *(watch 12-shot gun heat)* |
| `E` | Quick Fish Shield *(spends 3 Fish Snacks)* |
| `Tab` + `Enter` | Open **`CARGO TIERS`** menu & activate Cargo Powerups |
| `L` | Open **Cloud Leaderboard** *(on Main Menu)* |
| `Esc` / `P` | Pause / Save / Settings menu |

---

## 📁 Project Files & Evidence

- **Core Logic (`PilotCat.Core`):** [Assets/Scripts/Core](../../Project/PilotCat/Assets/Scripts/Core)
- **Unity Scripts:** [Assets/Scripts](../../Project/PilotCat/Assets/Scripts)
- **Automated Tests (`66 / 66` Passing):** [Assets/Tests](../../Project/PilotCat/Assets/Tests) (`CargoHoldTests`, `DifficultyTests`, `HealthTests`, `LeaderboardTests`, `MissionMachineTests`, `OverheatTests`, `ScoreRulesTests`, `SpacingRulesTests`, `WeaveRulesTests`, `ZoneShiftTests`)
- **Evidence Directory Map:** [Evidence/DIRECTORY.md](../DIRECTORY.md)
- **Individual Explanations:** [Luisa Ramirez Explanation.md](Luisa%20Ramirez%20Explanation.md) · [Roman Calles Explanation.md](Roman%20Calles%20Explanation.md) · [CS077_PASCUAL_R_EXPLANATION.md](CS077_PASCUAL_R_EXPLANATION.md) · [VKNP explanation.md](VKNP%20explanation.md) · [KevinF explanation](KevinF%20explanation) · [Paulina Ramirez Explanation](Paulina%20Ramirez%20Explanation)

---

## 📸 In-Game Screenshots

| Main Menu (`v1.0.1`) | Mission Briefing |
| :---: | :---: |
| ![Main Menu](../R20_HTML_Product_Page/CS077_WEBSITE_MENU.png) | ![Mission Briefing](../R13_External_Playtest_And_Revision/Retest%20Menu%20Issue%20Fixed.png) |

| Active Flight & Extraction Beacon | BOSSDOGG Boss Fight |
| :---: | :---: |
| ![Active Flight & Beacon](../R20_HTML_Product_Page/CS077_WEBSITE_BEACON.png) | ![BOSSDOGG Encounter](../R20_HTML_Product_Page/CS077_WEBSITE_BOSSDOG.png) |
