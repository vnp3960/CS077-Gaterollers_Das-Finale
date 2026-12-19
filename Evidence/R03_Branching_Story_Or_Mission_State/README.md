<div align="center">

# 🔀 Pilot Cat — Branching Story & Mission State

**By Vinh Khang Nguyen Pham, Roman Calles & Team Gateroller** (`CS077`)

[![State Machine](https://img.shields.io/badge/Core-MissionMachine-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/Core/MissionMachine.cs)
[![Tests](https://img.shields.io/badge/MissionMachineTests-12%2F12%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests/MissionMachineTests.cs)
[![Demo](https://img.shields.io/badge/Demo-BranchingStory.mp4-2563eb?labelColor=2a140c)](BranchingStory.mp4)

[MissionMachine.cs](../../Project/PilotCat/Assets/Scripts/Core/MissionMachine.cs) · [ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs) · [MissionMachineTests.cs](../../Project/PilotCat/Assets/Tests/MissionMachineTests.cs) · [Watch BranchingStory.mp4](BranchingStory.mp4)

</div>

---

## 📖 Overview

Pilot Cat drives its branching mission progression through a strict finite state machine in `MissionMachine` ([MissionMachine.cs](../../Project/PilotCat/Assets/Scripts/Core/MissionMachine.cs)), connected to gameplay and beacon triggers in [ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs) and demonstrated in [BranchingStory.mp4](BranchingStory.mp4).

Allowed states follow:
`Briefing` → `Flying` → `ExtractionReady` *(50/50 Cat Nip)* → `BossFight` *(beacon chosen & remembered as `PendingEnding`)* → **`MarketDelivery`** (`2×` score), **`OrphanageDrop`** (`1×` score), or **`ShotDown`** *(on fatal hit at any active combat phase)*.

---

## 🧭 Meaningful Outcomes & Conditions

| Ending / Outcome | Reachable Conditions | Score & Story Result |
| :--- | :--- | :--- |
| **`MarketDelivery`** (`2×`) | Collect `50 / 50` Cat Nip → carry **`3+` Fish Snacks** (`CanEnterMarket(fish)`) → fly into the **Catmerica Market** beacon → defeat **BOSSDOGG**. | Doubles base delivery score (`catNip × kills × 2`, scaled by difficulty); Duke cashes out at the black market. |
| **`OrphanageDrop`** (`1×`) | Collect `50 / 50` Cat Nip → any Fish count (`0+`) → fly into the **Settaria Orphanage** beacon → defeat **BOSSDOGG**. | Pays standard `1×` score (`catNip × kills`); Duke delivers Cat Nip medicine straight to Settaria Orphanage. |
| **`ShotDown`** (Loss) | Triggered via fatal collision during `Flying`, `ExtractionReady`, or losing all hearts in `BossFight`. | `MissionMachine.IsOver` becomes `true`; `TryDeliver()` and `TryWinBoss()` are refused until restart (`R`). |

---

## ✅ State-Transition Guard Rules & Tests (`12 / 12` Passing)

All **`12 / 12`** NUnit tests in [MissionMachineTests.cs](../../Project/PilotCat/Assets/Tests/MissionMachineTests.cs) verify valid paths, boundary gates, and rejected transitions (`IsAllowed()` and `PendingEnding` lock):

- **Normal Transitions:** `NewMission_StartsInBriefing_ThenFlies` · `Delivery_StartsBossFight_WithPendingEnding` · `Orphanage_NeedsNoFish` · `WinningBossFight_GivesPendingEnding` · `ShotDownInBossFight_EndsRun` · `FinalScore_MarketDoubles_OrphanageDoesNot`
- **Boundary Conditions:** `CheckHold_49StaysFlying_50OpensExtraction` *(49 stays `Flying`, 50 unlocks beacons)* · `Market_2FishRefused_3FishAccepted` *(Market requires 3 Fish)*
- **Blocked / Invalid Transitions:** `FlyingToMarket_IsRefused_StateUnchanged` *(no skipping `ExtractionReady`/`BossFight`)* · `AfterShotDown_DeliveryIsRefused` · `TryWinBoss_BeforeBossFight_IsRefused` · `BossFight_CannotSwapEnding` *(cannot switch beacon ending mid-boss-fight)*

---

## 📸 State & Outcome Captures

| Mission Briefing (`Briefing` State) | Extraction Ready (`50/50` Cat Nip) | Market Victory (`2×` Outcome) |
| :---: | :---: | :---: |
| ![Mission Briefing](../R13_External_Playtest_And_Revision/Retest%20Menu%20Issue%20Fixed.png) | ![Extraction Beacons](../R20_HTML_Product_Page/CS077_WEBSITE_BEACON.png) | ![Victory Outcome](../R20_HTML_Product_Page/CS077_WEBSITE_VICTORY.png) |
