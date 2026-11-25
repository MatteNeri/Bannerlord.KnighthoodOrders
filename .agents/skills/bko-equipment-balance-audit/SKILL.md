---
name: bko-equipment-balance-audit
description: >-
  Audit and balancing runbook for Bannerlord.KnighthoodOrders troop rosters,
  armors, weapons, armories, localizations, and optional Open Source Armory/Saddlery/Weaponry
  XSLT integration. Use when editing spnpccharacters.xml, bko_items.xml,
  knighthood_orders.xml, localization files, or designing equipment add-on modules.
---

# BKO Equipment, Roster & Balance Audit

## 1. Armor Balance Hierarchy (Confirmed by Playtest)
Maintain a clear 3-tier total armor hierarchy (`Head + Body + Arm + Leg`) so foot orders retain a decisive survivability advantage over mounted and ranged orders:
- **Knights:**
  1. Foot heavy infantry (especially shieldless 2H): ~**257–264** (`Body` ~77–80)
  2. Heavy melee cavalry: ~**220–236** (`Body` ~64–71)
  3. Ranged / mounted skirmishers: ~**206–212** (`Body` ~60–62)
- **Squires:**
  1. Foot infantry: ~**218–228**
  2. Mounted cavalry / skirmishers: ~**194–204**
  3. Foot ranged: ~**182–198**
- **Investiture Rewards (Rank 4 `bko_*_armor`, Rank 5 `bko_*_helmet`):** must always be `>=` the equivalent Knight piece of the same order.

## 2. Mandatory Post-Edit XML Audit Checklist
After editing `spnpccharacters.xml`, `bko_items.xml`, or `knighthood_orders.xml`:
1. **Loadout coherence:** Verify every Squire and Knight matches its order description, `default_group`, dominant weapon skills, and equipped weapon types (never swap Knight/Preceptor rosters blindly).
2. **Save-safety:** Never delete existing `id` entries from `bko_items.xml`; keep `value="1"` and `is_merchandise="false"` on personal/armory items.
3. **CraftedItem validity:** Any new `<CraftedItem>` must use pieces already accepted by its `crafting_template` and `bko_weapon_descriptions.xslt` (verify with `scripts/Test-OrderEquipment.ps1` focusing on recipe/piece assertions).
4. **Localization 1:1 & zero duplicates (D-10):** Verify every `{=id}` on items/troops exists in `Languages/IT/bko_orders_troops_items_it.xml` and that no order `<Armory>` contains duplicate EN or IT display names.
5. **Verification build:** Run `dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=` (0 errors, 0 warnings).

## 3. Optional OSA / OSS / OSW Integration Constraints (v2.1.0 Verified)
- Keep `Bannerlord.KnighthoodOrders` free of external asset dependencies; integrate OSA/OSS/OSW only via a separate optional add-on module using native XSLT overrides on existing `bko_*` IDs (100% save-safe, zero extra C#).
- **Verified v2.1.0 asset flags:**
  - `OpenSourceArmory`: 395/407 `BodyArmor` use `UseTeamColor="true"`, **0** use `using_tableau="true"` (fully covered by `OrderBattleVisualPatches`).
  - `OpenSourceWeaponry`: 132/142 shields use `using_tableau="true"`, 0 bows/arrows.
  - `OpenSourceSaddlery`: 0/110 harnesses use `UseTeamColor="true"` (fixed textures).
