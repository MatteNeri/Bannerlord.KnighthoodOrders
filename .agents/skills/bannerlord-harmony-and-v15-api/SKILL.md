---
name: bannerlord-harmony-and-v15-api
description: >-
  Technical reference and safety checklist for Bannerlord v1.5.7 decompiled APIs,
  Harmony patching, mission visuals (livery colors, shield banners, overhead labels),
  party AI/encounters, menus/dialogs, and quest lifecycle hooks in
  Bannerlord.KnighthoodOrders. Use when writing or auditing Harmony patches,
  mission visuals, party AI, battle/encounter menus, quest events, or searching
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

## 3. Verified v1.5.7 API & Event Gotchas
- **Hideout visibility:** `Hideout.IsSpotted` does not exist in v1.5.7. Reveal a target hideout with `targetHideout.IsVisible = true`, `targetHideout.Party?.SetVisualAsDirty()`, and `AddTrackedObject(targetHideout)` in both `OnStartQuest()` and `InitializeQuestOnGameLoad()`.
- **Tournament failure:** Listen to both `CampaignEvents.PlayerEliminatedFromTournament` and `CampaignEvents.TournamentFinished`, always filtering by `_targetSettlement` so losing a tournament in another town does not fail the quest.
- **Case-sensitive `CharacterAttribute` lookup:** `MBObjectManager.Instance.GetObject<CharacterAttribute>(id)` is case-sensitive and `DefaultCharacterAttributes` registers lowercase IDs (`"vigor"`, `"control"`, `"endurance"`, `"cunning"`, `"social"`, `"intelligence"`), whereas BKO XML (`knighthood_orders.xml`) uses PascalCase (`attribute="Vigor"`). Always call `.ToLowerInvariant()` before lookup.
- **`SetHeroRelation` bypasses events:** `CharacterRelationManager.SetHeroRelation(...)` does **not** fire `CampaignEvents.HeroRelationChanged` (unlike `ChangeRelationAction.ApplyPlayerRelation`). Any helper/cheat calling `SetHeroRelation` directly must invoke dependent side effects explicitly (e.g., `CancelOrderQuestsForNegativeRelations()` when negative).
- **Campaign elapsed days:** `Campaign.Current` has no `CampaignStartTime` property in v1.5.7; use `CampaignTime.Now.ToDays` (guarded by `Campaign.Current != null`).
- **`MbEvent` listeners run LIFO (`AiHourlyTickEvent`):** `MbEvent.AddNonSerializedListener` prepends to the list (`MbEvent.cs:176-196`), so mod `OnAiHourlyTick` runs **before** vanilla `AiVisitSettlementBehavior`. Calling `p.Reset(...)` alone is overwritten by vanilla scores added afterward; for custom-controlled BKO parties, set `p.DoNotChangeBehavior = true` and issue movement/engagement orders directly.
- **Empty `MapEvent.StringId` on field battles:** `FieldBattleEventComponent.CreateFieldBattleEvent` creates `new MapEvent()` without setting `StringId`. Never key field-battle state strictly on `mapEvent.StringId`; fall back to a deterministic leader-party key (`$"{attackerId}|{defenderId}"`) and keep a live leader-party fallback for ongoing clashes.
- **Map-party dialog farewells need `LeaveEncounter`:** Closing an `encounter_meeting` dialog without setting `PlayerEncounter.LeaveEncounter = true` falls through to `PlayerEncounter.StartBattle()` (`EncounterGameMenuBehavior.cs:2249-2258`). Always set `PlayerEncounter.LeaveEncounter = true` in custom map-party leave consequences.
- **Global `MBTextManager` variables in looped menu options:** Dynamic `AddGameMenuOption` loops sharing a single `{VAR}` placeholder overwrite each other and display the last value. Assign a distinct variable per option (e.g., `BKO_FOUND_OPT_{order.Id}`).
- **Missing vanilla text/audio IDs in v1.5.7:** `GameTexts.FindText("str_character_attribute", ...)` does not exist (resolve via `MBObjectManager.Instance.GetObject<CharacterAttribute>(id.ToLowerInvariant())?.Name`); `"event:/ui/notification/levelup"` is silent (use verified paths like `"event:/ui/notification/trait_change"` or `"event:/ui/notification/kingdom_decision"`).
- **Post-conversation popups & menu redirects:** `InformationManager.ShowInquiry` or `GameMenu.SwitchToMenu` triggered inside a dialog consequence can be overridden when the conversation exits to the prior menu. Defer them via flags handled in `CampaignEvents.ConversationEnded`, and guard custom settlement submenus in `OnInit` against invalidated state (e.g., expelled chapter).

## 4. Inspecting Decompiled Sources & Workshop Mods on Windows
- Root: `"C:\code\M&B_Bannerlord_Decompiled\decompiled"` (read-only; always double-quote because of `&`).
- Use `rg -n` (fallback: PowerShell `Select-String` if `rg` is unavailable) to locate symbols, then `read_file` on targeted line ranges.
- Verify installed game version via `$env:BANNERLORD_GAME_DIR\bin\Win64_Shipping_Client\Version.xml` and decompiled commit via `git -C "C:\code\M&B_Bannerlord_Decompiled\decompiled" log -n 5 --oneline`.
- Steam Workshop mods (e.g., OSA/OSS/OSW) live in `steamapps\workshop\content\261550\`, not only in `$env:BANNERLORD_GAME_DIR\Modules\`.

## 5. In-Game Verification Harness (`#if DEBUG`)
- BKO includes a `#if DEBUG`-only verification suite in `Commands/KnighthoodOrderTestHarness.cs` and `Commands/BkoDebugSnapshot.cs`:
  - `bko.test_smoke` (non-destructive: order count/NavalDLC parity, equipment diagnostics, T6/T7 tiers, starting chapters, all R5 relic `+1` attribute checks).
  - `bko.test_logic confirm` (mutating, disposable save only).
  - `bko.snapshot <save|verify> [tag]` (field-by-field `SyncData` diff across Save/Load).
  - `bko.stage <list|outsider|r1_r2|r2_ready|r3_arena|r4_trial|r5_trial|feudal|siege|rivals>` (hybrid setup + manual visual/UI checkpoints).
- Extend this harness instead of introducing external bridge mods or duplicating console setup scripts.
