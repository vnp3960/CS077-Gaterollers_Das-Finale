<div align="center">

# 🧩 Pilot Cat — Modular Architecture

**By Luisa Ramirez** · Team Gateroller (`CS077`)

[![Core](https://img.shields.io/badge/Assembly-PilotCat.Core-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/Core/PilotCat.Core.asmdef)
[![Diagrams](https://img.shields.io/badge/Diagrams-Logic%20%26%20User%20Flowcharts-2563eb?labelColor=2a140c)](CS077_LOGIC_FLOWCHART.drawio)

[Programmer Logic Flowchart](CS077_LOGIC_FLOWCHART.drawio) · [User Journey Flowchart](CS077_USER_FLOWCHART.drawio) · [PilotCat.Core](../../Project/PilotCat/Assets/Scripts/Core) · [Assets/Scripts](../../Project/PilotCat/Assets/Scripts)

</div>

---

## 📖 Overview

Pilot Cat follows a modular architecture—documented in [CS077_LOGIC_FLOWCHART.drawio](CS077_LOGIC_FLOWCHART.drawio) and [CS077_USER_FLOWCHART.drawio](CS077_USER_FLOWCHART.drawio)—that separates pure C# game rules inside the `PilotCat.Core` assembly (`CargoHold`, `MissionMachine`, `Health`, `Overheat`, `ScoreRules`, `DifficultyRules`, `Leaderboard`, `SpacingRules`, and `WeaveRules`) from Unity `MonoBehaviour` scripts handling scene objects, input, audio, UI, and cloud services (`PlayerMover`, `ScoreKeeper`, `PilotInventory`, `CargoTierMenuController`, `GunHeat`, `ScoreMultipliers`, `CloudLeaderboardService`, `SaveManager`, `PauseManager`).

> [!NOTE]
> Because subsystems communicate through clean APIs and C# events rather than tight cross-dependencies, new systems were added repeatedly without rewriting unrelated flight, boss, save, or menu code.

---

## 🗺️ Architecture Layers & Diagrams

| Module / Diagram | Responsibility | Location |
| :--- | :--- | :--- |
| **Programmer Logic Flowchart** | 5-swimlane data & event flow (Boot/Init, Per-Frame/Gun Heat/Multipliers, `Tab` Cargo Powerups, Collisions/Boss Fight, Outcomes/UGS Leaderboard/Persistence) | [CS077_LOGIC_FLOWCHART.drawio](CS077_LOGIC_FLOWCHART.drawio) |
| **User Journey Flowchart** | Complete V1.0.0 player flow across Menus, Cargo Powerups, Extraction Beacons, BOSSDOGG, and Cloud Leaderboard | [CS077_USER_FLOWCHART.drawio](CS077_USER_FLOWCHART.drawio) |
| **`PilotCat.Core` Assembly** | Scene-independent C# rules verified by `66 / 66` EditMode unit tests | [PilotCat.Core.asmdef](../../Project/PilotCat/Assets/Scripts/Core/PilotCat.Core.asmdef) |
| **Unity Gameplay & Cloud Layer** | Input, flight, HUD, persistence, and Unity Gaming Services leaderboard integration | [Assets/Scripts](../../Project/PilotCat/Assets/Scripts) |

---

## 🔧 Modular Changes Without Rewriting Unrelated Systems

| Feature Added | How Decoupling Worked | Unrelated Systems Left Untouched |
| :--- | :--- | :--- |
| **Gun Overheat (`d241124`)** | Added [Overheat.cs](../../Project/PilotCat/Assets/Scripts/Core/Overheat.cs), [GunHeat.cs](../../Project/PilotCat/Assets/Scripts/GunHeat.cs), and [OverheatTests.cs](../../Project/PilotCat/Assets/Tests/OverheatTests.cs) (`5 / 5` passing) with a single `GunHeat.TryFire()` check in [PlayerMover.cs](../../Project/PilotCat/Assets/Scripts/PlayerMover.cs#L179). | `ScoreKeeper`, `BossFight`, `SaveManager`, `Spawner`, `CargoTierMenuController` |
| **Invulnerability Speed Boost (`5069e32`)** | Emitted `OnSpeedMultiplierChanged` (`1.5×`) from [CargoTierMenuController.cs](../../Project/PilotCat/Assets/Scripts/CargoTierMenuController.cs) to [PlayerMover.cs](../../Project/PilotCat/Assets/Scripts/PlayerMover.cs#L85-L88). | `PlayerMover` flight clamping, `ScoreKeeper`, `SaveManager`, `MainMenu` |
| **UGS Cloud Leaderboards (`357d6f3`)** | Encapsulated Unity Authentication & Leaderboards inside [CloudLeaderboardService.cs](../../Project/PilotCat/Assets/Scripts/CloudLeaderboardService.cs) for `MenuLeaderboard` and `LeaderboardUI`. | Core scoring, `CargoHold`, `MissionMachine`, flight controls |

---

## 📸 In-Game Screenshots

| `Overheat` + `GunHeat` Cooldown Bar | `DifficultyRules` Settings Module |
| :---: | :---: |
| ![Gun Heat Cooling Bar](CS077_GUN_HEAT_MODULE.png) | ![Difficulty Settings](../R13_External_Playtest_And_Revision/Retest%20Difficulty%20levels%20added.png) |

| `CargoTierMenuController` Event Module | `BossFight` & `Health` HUD Module |
| :---: | :---: |
| ![Cargo Tiers Module](../R05_Inventory_Or_Structured_Collection/CS077_CARGO_TIERS.png) | ![BOSSDOGG Fight & HUD](../R20_HTML_Product_Page/CS077_WEBSITE_BOSSDOG.png) |
