<div align="center">

# 📦 Pilot Cat — Inventory & Cargo Collection

**By Luisa Ramirez** · Team Gateroller (`CS077`)

[![Collection](https://img.shields.io/badge/Core-CargoHold%20%2B%20PilotInventory-f4be37?labelColor=2a140c)](../../Project/PilotCat/Assets/Scripts/Core/CargoHold.cs)
[![Tests](https://img.shields.io/badge/CargoHoldTests-7%2F7%20Passed-16a34a?labelColor=2a140c)](../../Project/PilotCat/Assets/Tests/CargoHoldTests.cs)

[CargoHold.cs](../../Project/PilotCat/Assets/Scripts/Core/CargoHold.cs) · [PilotInventory.cs](../../Project/PilotCat/Assets/Scripts/PilotInventory.cs) · [CargoTierMenuController.cs](../../Project/PilotCat/Assets/Scripts/CargoTierMenuController.cs) · [CargoHoldTests.cs](../../Project/PilotCat/Assets/Tests/CargoHoldTests.cs)

</div>

---

## 📖 Overview

Pilot Cat manages collected items through a structured collection split between the pure C# `CargoHold` class ([CargoHold.cs](../../Project/PilotCat/Assets/Scripts/Core/CargoHold.cs)) and the Unity `PilotInventory` component ([PilotInventory.cs](../../Project/PilotCat/Assets/Scripts/PilotInventory.cs)).

- **Typed Capacity & Validation:** `CargoHold` uses `Dictionary<ItemType, int>` maps for `CatNip` (capped at `50`) and `FishSnack` (`CargoHold.Unlimited`) and exposes `TryAdd`, `TryRemove`, `Count`, `Capacity`, `HasLimit`, `IsFull`, and `Clear` so invalid requests—such as non-positive amounts, exceeding the 50-bag Cat Nip limit, or removing more fish than Duke carries—return `false` without mutating state.
- **HUD Sync & `CARGO TIERS` (`Tab`):** During flight, `ScoreKeeper` and `PilotInventory` keep cargo synced and fire `OnItemChanged` events to update the HUD and unlock timed Cargo Powerups in the `Tab` **CARGO TIERS** menu ([CargoTierMenuController.cs](../../Project/PilotCat/Assets/Scripts/CargoTierMenuController.cs)), where players inspect stock (`Have: ...`) and spend Cat Nip or Fish Snacks mid-flight.

---

## 🧪 Cargo Rules & `CARGO TIERS` (`Tab`)

| Item / Tier | Cost / Capacity | Effect |
| :--- | :---: | :--- |
| **Cat Nip (`ItemType.CatNip`)** | Cap: `50` | Filling hold opens extraction beacons; `TryAdd` refuses `51st` or `<= 0` |
| **Fish Snacks (`ItemType.FishSnack`)** | Unlimited | Press `E` to spend `3` for a one-hit shield; `3+` unlocks Catmerica Market (`2×`) |
| **⚡ Cat Nip Boost** (`Tab`) | `3 CN` | `Speed x2 for 3s` |
| **🔥 Cat Nip Barrage** (`Tab`) | `4 CN` | `2-Directional Gun for 3s` (dual-gun spread) |
| **🛡️ Quick Fish Shield** (`Tab`) | `3 FS` | `Shield for 2s` |
| **✨ Fish Invulnerability** (`Tab`) | `6 FS` | `Invulnerable + Speed x1.5 for 6s` |

---

## ✅ Automated Tests & Folder Artifacts

> [!TIP]
> All **`7 / 7`** NUnit tests in [CargoHoldTests.cs](../../Project/PilotCat/Assets/Tests/CargoHoldTests.cs) pass across normal, boundary, and invalid-action cases.

- **Normal:** `AddCatNip_ToEmptyHold_CountIsOne` · `UseShield_WithThreeFish_UsesAllThree` · `FishSnacks_HaveNoLimit`
- **Boundary:** `AddCatNip_AtCapacity_50thAccepted_51stRefused` · `UseShield_WithTwoFish_IsRefused_NothingChanges`
- **Invalid / Failure:** `EatFish_WithNoFish_IsRefused_NothingChanges` · `AddNegativeAmount_IsRefused`
- **Folder & Code Artifacts:** [Inventory.mp4](Inventory.mp4) · [scorekeeper.txt](scorekeeper.txt) · [ScoreKeeper.cs](../../Project/PilotCat/Assets/Scripts/ScoreKeeper.cs) · [CS077_INVENTORY.png](CS077_INVENTORY.png)

---

## 📸 In-Game Screenshots

| `CARGO TIERS` (`Tab` — `18/50` CN & Locked `2` FS) | After Spending `4 CN` (`14/50` & Barrage Active) | Full Cargo Hold (`50 / 50` Cat Nip Cap) |
| :---: | :---: | :---: |
| ![CARGO TIERS Menu](CS077_CARGO_TIERS.png) | ![Barrage Active After 4 CN Spend](CS077_CARGO_BARRAGE_SPEND.png) | ![Full Hold 50/50](../R20_HTML_Product_Page/CS077_WEBSITE_BEACON.png) |
