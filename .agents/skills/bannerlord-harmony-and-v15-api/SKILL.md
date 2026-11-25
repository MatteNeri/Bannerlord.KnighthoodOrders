---
name: bannerlord-harmony-and-v15-api
description: >-
  Technical reference and safety checklist for Bannerlord v1.5.7 decompiled APIs,
  Harmony patching, mission visuals (livery colors, shield banners, overhead labels),
  and quest lifecycle hooks in Bannerlord.KnighthoodOrders. Use when writing or
  auditing Harmony patches, mission visual behavior, quest events, or searching
  decompiled Bannerlord sources.
---

# Bannerlord v1.5.7 APIs & Harmony Safety

## 1. Harmony Lifecycle & Save Safety
1. **Prefer native hooks first:** `CampaignEvents` → inherited/wrapped `GameModel` → Harmony Prefix/Postfix (never `return false` globally outside explicit BKO entities).
2. **Never run `Harmony.PatchAll()` in `OnSubModuleLoad()`:**
   - Patching `TaleWorlds.MountAndBlade.Agent` (whose `.cctor` initializes `DefaultTauntActions` via `ActionIndexCache`) before the engine loads animations freezes static `ActionIndexCache` fields to `-1`, collapsing human models sideways in Character Creation and Inventory.
   - Always defer patching to `OnBeforeInitialModuleScreenSetAsRoot()` guarded by a boolean `_harmonyPatched` flag.
3. **SyncData / SaveDefiner:** Every persistent field in a `CampaignBehaviorBase` or `QuestBase` must be synced in `SyncData` / `[SaveableField]`; custom serialized types require unique IDs in `KnighthoodOrderSaveDefiner`.

## 2. Mission Visual Rendering Pipeline (Verified on v1.5.7)
- **Armor / Helmet / Cape (`UseTeamColor="true"`) & Distance LOD:** read `agent.ClothingColor1/2` set from `agentBuildData.AgentClothingColor1/2` in `Mission.SpawnAgent`.
- **Horse Harnesses (`MountVisualCreator.cs`):** support **only** `UseTeamColor="true"` (from mount `agent2.ClothingColor1/2`), **not** `using_tableau="true"`.
- **Shields (`using_tableau="true"` in slots `0..3`):** read `MissionWeapon.Banner` created inside `Agent.InitializeMissionEquipment`. Patching slots `WeaponItemBeginSlot..Weapon3` (`< EquipmentIndex.ExtraWeaponSlot`) in a Postfix preserves both allied overhead labels (`MissionAgentLabelView`, fed by `agentBuildData.AgentBanner` via `OnAgentBuild`) and formation standards (`ExtraWeaponSlot`).
- **Armor / Tabards with `using_tableau="true"`:** `MissionScreen.OnEquipItemsFromSpawnEquipment` reads `agent.Origin.Banner` (ignoring `AgentBuildData.AgentBanner`), and `PartyGroupAgentOrigin.SetBanner` throws `NotImplementedException`.

## 3. Verified v1.5.7 Quest API Gotchas
- **Hideout visibility:** `Hideout.IsSpotted` does not exist in v1.5.7. Reveal a target hideout with `targetHideout.IsVisible = true`, `targetHideout.Party?.SetVisualAsDirty()`, and `AddTrackedObject(targetHideout)` in both `OnStartQuest()` and `InitializeQuestOnGameLoad()`.
- **Tournament failure:** Listen to both `CampaignEvents.PlayerEliminatedFromTournament` and `CampaignEvents.TournamentFinished`, always filtering by `_targetSettlement` so losing a tournament in another town does not fail the quest.

## 4. Inspecting Decompiled Sources & Workshop Mods on Windows
- Root: `"C:\code\M&B_Bannerlord_Decompiled\decompiled"` (read-only; always double-quote because of `&`).
- Use `rg -n` (fallback: PowerShell `Select-String` if `rg` is unavailable) to locate symbols, then `read_file` on targeted line ranges.
- Verify installed game version via `$env:BANNERLORD_GAME_DIR\bin\Win64_Shipping_Client\Version.xml` and decompiled commit via `git -C "C:\code\M&B_Bannerlord_Decompiled\decompiled" log -n 5 --oneline`.
- Steam Workshop mods (e.g., OSA/OSS/OSW) live in `steamapps\workshop\content\261550\`, not only in `$env:BANNERLORD_GAME_DIR\Modules\`.
