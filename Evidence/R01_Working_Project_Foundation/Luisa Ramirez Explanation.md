# Individual Explanation

**Luisa Ramirez** (GitHub: `LuisaR150`) · Team Gateroller (`CS077`)

[![Unity](https://img.shields.io/badge/Unity-6000.6.8f1-2a140c?logo=unity&logoColor=white)](../../Project/PilotCat)
[![Website](https://img.shields.io/badge/Product%20Page-pilot--cat.vercel.app-16a34a?labelColor=2a140c)](https://pilot-cat.vercel.app/)
[![Tests](https://img.shields.io/badge/EditMode%20Tests-66%2F66%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests)

---

**Pilot Cat: Skies of Settaria** is an original 2D side-scrolling arcade flight game built in Unity `6000.6.8f1` by Team Gateroller. Players step into the cockpit of Duke's vintage biplane, the *Golden Claw*, flying across the Catlantic to gather **50 bags of Cat Nip** and **Fish Snacks**, outmaneuver Watch Dogs patrols and the **BOSSDOGG** airship, and reach either the **Catmerica Market** (`2×`) or **Settaria Orphanage** (`1×`) extraction beacon.

---

## 📖 Story & Worldbuilding I Created

- **Original Narrative & Cast:** Authored Duke's backstory (an ace feline aviator trained under **Trigger** out of Catlandia), the **Watch Dogs Order** rivalry, and the twist behind his flights—secretly funding orphanages across Settaria with each delivery.
- **Game Design Document & Flow:** Updated [CS077_PILOT_CAT_GDD.md](../CS077_PILOT_CAT_GDD.md) and integrated the narrative framing across the Mission Briefing, extraction beacon prompts, and ending cards (`Catmerica Market` vs. `Settaria Orphanage`).

---

## 💻 What I Built & Fixed (Unity, Web & Architecture)

| Area | What I Contributed | Key Files / Commits |
| :--- | :--- | :--- |
| **Gameplay & UI** | Added the `1.5×` speed multiplier boost to **Fish Invulnerability** (`OnSpeedMultiplierChanged`), added Cargo Tier audio selection/transformation feedback, and fixed menu arrow-key navigation flow. | [CargoTierMenuController.cs](../../Project/PilotCat/Assets/Scripts/CargoTierMenuController.cs) · [PlayerMover.cs](../../Project/PilotCat/Assets/Scripts/PlayerMover.cs) (`5069e32`, `7d37c21`, `201ff9c`) |
| **Save Validation** | Hardened `SaveManager.ParseAndValidate(json)` (`try/catch` around `JsonUtility.FromJson`, deleting corrupted `PlayerPrefs`, clamping negatives, zeroing `NaN`/`Infinity` coordinates) and `ScoreKeeper.Start()` fallback to `ShowBriefing()`. | [SaveManager.cs](../../Project/PilotCat/Assets/Scripts/SaveManager.cs) · [ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs) (`cc89a2e`, shipped in `v1.0.1 Das Finale`) |
| **Cloud Leaderboard** | Linked Pilot Cat to Unity Gaming Services and built the Vercel serverless `/api/leaderboard` proxy so web scores match live game data (`pilot_cat_high_scores`). | [api/leaderboard.js](../R20_HTML_Product_Page/api/leaderboard.js) (`186430a`, `c999889`) |
| **HTML Product Page** | Designed and shipped [pilot-cat.vercel.app](https://pilot-cat.vercel.app/) with golden-hour styling, animated SVG biplane, live leaderboard, `Tab` Cargo Powerups table, `v1.0.1` downloads, uniform cream buttons, Player Reviews form, lightbox gallery, accessibility, and full team credits. | [index.html](../R20_HTML_Product_Page/index.html) (`f1a2d50`, `d39c03a`, `cb38f5b`) |
| **Flowcharts & Evidence** | Updated both the 5-swimlane **Programmer Logic Flowchart** and **User Journey Flowchart** in draw.io, maintained the `R01`/`R02`/`R05`/`R09`/`R20` evidence `README.md` guides and in-game captures, and organized project credits. | [CS077_LOGIC_FLOWCHART.drawio](../R09_Modular_Architecture/CS077_LOGIC_FLOWCHART.drawio) · [CS077_USER_FLOWCHART.drawio](../R09_Modular_Architecture/CS077_USER_FLOWCHART.drawio) (`b1b49f0`) |

---

## 🧩 How the Code Fits Together

- **Modular Separation:** Core rules live inside the scene-independent `PilotCat.Core` assembly (`CargoHold`, `DifficultyRules`, `Health`, `Leaderboard`, `MissionMachine`, `Overheat`, `ScoreRules`, `SpacingRules`, `WeaveRules`), while `MonoBehaviour` scripts in `Assets/Scripts` handle rendering, input, audio, persistence, and Unity Cloud services through clean methods and C# events.
- **Automated Verification:** All **`66 / 66`** NUnit EditMode tests across **10 test fixtures** (`CargoHoldTests`, `DifficultyTests`, `HealthTests`, `LeaderboardTests`, `MissionMachineTests`, `OverheatTests`, `ScoreRulesTests`, `SpacingRulesTests`, `WeaveRulesTests`, `ZoneShiftTests`) pass with `0` failures and `0` skipped.

---

## 🎓 What I Learned

- **Bridging Creative Design & Engineering:** Writing the story and world first gave every system—Cargo Hold limits, Market vs. Orphanage beacons, `CARGO TIERS` powerups, and the product page—clear player motivation.
- **Defensive Coding & Edge-Case Handling:** Adding corrupted JSON recovery in `SaveManager` and re-testing the full 66-test EditMode suite taught me how small validation bugs affect release stability and led to our `v1.0.1` refinement.
- **Team Git & Full-Stack Integration:** Collaborating across a 6-person Unity repository (branching, rebasing cleanly over teammate commits, keeping scene/script changes clean) and wiring Unity Cloud Leaderboards through a Vercel serverless proxy to a live HTML website.
