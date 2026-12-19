<div align="center">

# 🧪 Pilot Cat — Automated Regression Tests

**By Roman Calles & Team Gateroller** (`CS077`)

[![EditMode Suite](https://img.shields.io/badge/EditMode%20Tests-66%2F66%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests)
[![Fixtures](https://img.shields.io/badge/Test%20Fixtures-10%20Suites-2563eb?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests)
[![Core](https://img.shields.io/badge/Target-PilotCat.Core-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/Core)

[Test Suite (`Assets/Tests`)](../../Project/PilotCat/Assets/Tests) · [Test Assembly (`Tests.asmdef`)](../../Project/PilotCat/Assets/Tests/Tests.asmdef) · [Tested Rules (`PilotCat.Core`)](../../Project/PilotCat/Assets/Scripts/Core)

</div>

---

## 📖 Overview

Pilot Cat verifies its pure C# gameplay rules (`PilotCat.Core`) with **`66 / 66` passing NUnit EditMode regression tests** across **10 test fixtures** (`0` failed, `0` skipped in Unity `6000.6.8f1`). Each fixture explicitly covers **normal**, **boundary**, and **failure/invalid-input** cases.

```text
Unity 6000.6.8f1 -batchmode -nographics -runTests -testPlatform EditMode
-> Exit Code 0 | Total=66 Passed=66 Failed=0 Skipped=0 Result=Passed
```

---

## 📊 Test Suite Coverage (`66 / 66` Passing Across 10 Fixtures)

| Test Fixture | Tests | Normal, Boundary & Failure Coverage | Source File |
| :--- | :---: | :--- | :--- |
| **`CargoHoldTests`** | `7` | Adding/removing items, 50-bag limit (`50th` passes / `51st` refused), `FishSnack` unlimited hold, negative counts, `2` vs `3` Fish shield | [CargoHoldTests.cs](../../Project/PilotCat/Assets/Tests/CargoHoldTests.cs) |
| **`DifficultyTests`** | `6` | Loading `0/1/2` (`Easy/Normal/Hard`), out-of-range/corrupted fallback to `Normal`, spawn-interval scaling, `rate <= 0` guard, min boss HP `1` | [DifficultyTests.cs](../../Project/PilotCat/Assets/Tests/DifficultyTests.cs) |
| **`HealthTests`** | `6` | Standard heart hits, `BossBar` half-HP ratio, minimum max health `1`, overkill clamping at `0`, fatal/zero/negative damage guards | [HealthTests.cs](../../Project/PilotCat/Assets/Tests/HealthTests.cs) |
| **`LeaderboardTests`** | `7` | Best-first score sorting, top-10 eviction, tie-breaking, zero/negative score refusal, name cleaning/truncation (`DUKE` fallback), save repair | [LeaderBoardTests.cs](../../Project/PilotCat/Assets/Tests/LeaderBoardTests.cs) |
| **`MissionMachineTests`** | `12` | `Briefing → Flying → ExtractionReady → BossFight → Endings`, `49` vs `50` Cat Nip, `2` vs `3` Fish Market gate, `PendingEnding` lock, `ShotDown` lockout | [MissionMachineTests.cs](../../Project/PilotCat/Assets/Tests/MissionMachineTests.cs) |
| **`OverheatTests`** | `5` | `12th`-shot overheat lock, cooling delay, exact lock duration + unlock threshold (`0.4`), difficulty cooling rates, negative/zero config safety | [OverheatTests.cs](../../Project/PilotCat/Assets/Tests/OverheatTests.cs) |
| **`ScoreRulesTests`** | `7` | Screen-third `×1/×2/×3` zones, boundary edges, off-screen/zero-width range fallback, difficulty score multipliers, zero/negative multiplier guard | [ScoreRulesTests.cs](../../Project/PilotCat/Assets/Tests/ScoreRulesTests.cs) |
| **`SpacingRulesTests`** | `6` | Minimum enemy gap enforcement, boundary spacing edges, invalid/zero gap fallbacks | [SpacingRulesTests.cs](../../Project/PilotCat/Assets/Tests/SpacingRulesTests.cs) |
| **`WeaveRulesTests`** | `6` | Sine/wave flight offsets for Watch Dogs, boundary limits, invalid/zero period & amplitude safety | [WeaveRulesTests.cs](../../Project/PilotCat/Assets/Tests/WeaveRulesTests.cs) |
| **`ZoneShiftTests`** | `4` | Front-zone boundary shifts (`-4.67` / `2.67`), zero-shift parity, extreme shifts (`±100`) and broken-range (`Min == Max`) safety | [ZoneShiftTests.cs](../../Project/PilotCat/Assets/Tests/ZoneShiftTests.cs) |

---

## 🐛 Defects Detected & Guarded by the Regression Suite

1. **`CargoHold.TryAdd()` Integer Overflow on Unlimited Capacity (`460cbdd`):**
   - **Defect Caught:** When `FishSnack` changed from a fixed capacity of `3` to `CargoHold.Unlimited` (`int.MaxValue`), the bounds check `counts[item] + amount > capacities[item]` could overflow 32-bit `int` arithmetic and wrap negative.
   - **Fix & Guard:** Rewrote the check around remaining space (`amount > capacities[item] - counts[item]`) in [CargoHold.cs](../../Project/PilotCat/Assets/Scripts/Core/CargoHold.cs) and added `CargoHoldTests.FishSnacks_HaveNoLimit` (`6` → `7` tests) to verify unlimited collection cannot overflow.
2. **`MissionMachine` Boss-Gate & Locked Ending Bypass (`460cbdd` → `7687b40`):**
   - **Defect Caught:** Originally reaching an extraction beacon moved directly to `MarketDelivery` or `OrphanageDrop` without enforcing `BossFight` completion or locking the chosen destination—allowing state-transition assertions to expect immediate endings.
   - **Fix & Guard:** Updated [MissionMachine.cs](../../Project/PilotCat/Assets/Scripts/Core/MissionMachine.cs) to transition into `BossFight` with `PendingEnding` locked and tightened [MissionMachineTests.cs](../../Project/PilotCat/Assets/Tests/MissionMachineTests.cs) (`Delivery_StartsBossFight_WithPendingEnding`, `TryWinBoss_BeforeBossFight_IsRefused`, and `BossFight_CannotSwapEnding`) to reject boss-skipping or mid-fight ending swaps.

---

## 📸 Unity Test Runner Captures (Progressive Expansion)

| Early Milestone (`12 / 12` Passing) | Mid-Development Milestone (`25 / 25` Passing) |
| :---: | :---: |
| ![EditMode Test Runner 12/12](CS077_REGRESSION_TEST_1.png) | ![EditMode Test Runner 25/25](CS077_REGRESSION_TEST_2.png) |

*(Final `v1.0.1` suite verified with Unity `6000.6.8f1` EditMode Test Runner: **`66 / 66` passed across all 10 fixtures**, `0` failed, `0` skipped.)*
