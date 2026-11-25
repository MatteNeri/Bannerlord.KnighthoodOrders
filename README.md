# Bannerlord: Knighthood Orders

[![Bannerlord](https://img.shields.io/badge/Bannerlord-v1.5.7-red.svg)](https://www.taleworlds.com/)
[![Framework](https://img.shields.io/badge/.NET%20Framework-4.7.2-blue.svg)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![BUTR](https://img.shields.io/badge/Built%20with-BUTR%20Stack-purple.svg)](https://github.com/BUTR/)

A modular, XML-driven **Knighthood Orders** framework for **Mount & Blade II: Bannerlord**, inspired by *Prophesy of Pendor* and redesigned around Bannerlord's native campaign simulation, fief management, and overhaul compatibility.

Orders exist as autonomous institutions across Calradia—complete with Grandmasters, territorial chapters, armed patrols, inter-order rivalries, heraldic battle liveries, a 5-rank knightly career, investiture trials, and relic rewards.

---

## Key Features

### Autonomous World Simulation
- **14 Built-in Orders:** Two distinct cultural orders for each base faction (*Vlandia*, *Battania*, *Sturgia*, *Empire*, *Aserai*, *Khuzait*) plus two optional *Nord* orders gated via soft-dependency (`NavalDLC`).
- **Institutional Organizations & Succession:** Every order operates as a dedicated organization with its own native heraldic banner, Grandmaster (with automatic succession), and Chapter Preceptors.
- **3-Tier Feudal Chapters:** Establish chapters in towns and castles through Bannerlord's native building queue. Upgrading across 3 tiers improves security, loyalty, prosperity, garrison XP, and weekly garrison replenishment while imposing configurable upkeep. AI lords also found and maintain chapters.
- **Territorial Patrols & Roaming Companies:** Tier 3 chapters deploy armed patrols with a full logistics loop (patrolling, returning for replacements, recovering, and reforming after defeat). Orders without a territorial foothold roam Calradia as errant companies.
- **Inter-Order Rivalries:** XML-defined rival orders clash dynamically on the campaign map. Players can choose which side to support in rival errant engagements, affecting institutional standing.

### 5-Rank Career, Trials & Rewards
- **5-Rank Progression:** Advance from **Outsider** through **Novice (1)**, **Lay Brother (2)**, **Knight Brother (3)**, **Knight Commander (4)**, and **High Paladin (5)** by earning rank points through service rather than spending a currency.
- **Chapter Quest Board:** 9 recurring mission types for outsiders and members—outlaw purges, hideout raids, oathbreaker hunts, village relief, tournament representation, rival honor trials, dispatch deliveries, armory resupplies, and warhorse deliveries—turnable in at any chapter of the same order.
- **Dedicated Investiture Trials:**
  - *Rank 2 → 3:* Custom **Arena Trial** mission against order champions.
  - *Rank 3 → 4:* **Commander Trial** leading a detachment of order troops.
  - *Rank 4 → 5:* **High Paladin Trial** against the rival order's Grand Champion host.
- **Masterwork & Relic Rewards:** Investiture grants exclusive Masterwork weapons (Rank 3), Masterwork armor (Rank 4), and relic helmets with permanent hero attribute bonuses (Rank 5).

### Recruitment, Armory & Battlefield Identity
- **Overhaul-Safe Chapter Recruitment:** Instead of fragile troop-tree conversion queues, chapters provide dedicated Squire (Tier 6) and Knight (Tier 7) recruitment via a custom chapter recruitment screen (with rank unlocks, seasonal quotas, and rank discounts) alongside automatic weekly garrison replenishment.
- **Order Armory:** Rank-gated access to exclusive order weapons, shields, armor, and ammunition via a dedicated armory screen, balanced across heavy foot, melee cavalry, and ranged/skirmisher archetypes.
- **Battlefield Livery & Shield Heraldry:** All non-hero order troops wear their order's primary/secondary banner colors on team-colored armor and horse harnesses and bear the order's sigil on tableau shields, while preserving the army/clan overhead marker and formation standard.

### Modder-First Architecture & Configuration
- **Pure XML Auto-Discovery:** Drop a `ModuleData/knighthood_orders.xml` file into any active module to add new orders, rosters, armories, investiture rewards, banners, and rivalries—with optional `required_module` gating for DLC or sub-mod soft dependencies.
- **MCMv5 Integration:** Configure founding costs, settlement bonuses/drains, weekly garrison recruitment and caps, patrol size and logistics timers, inter-order hostility, and JSONL campaign diagnostics in-game.
- **Localization:** Full **English** and **Italian** localization included.

---

## Included Orders

| Culture | Orders |
| --- | --- |
| **Vlandia** | Order of the Steel Lily, Order of the Iron Rose |
| **Battania** | Order of the Verdant Oak, Order of the Wild Hunt |
| **Sturgia** | Order of the Silver Wolf, Order of the Frost Boar |
| **Empire** | Order of the Solar Eagle, Order of the Golden Guard |
| **Aserai** | Order of the Desert Scorpion, Order of the Dune Wind |
| **Khuzait** | Order of the Steppe Drake, Order of the Crimson Horde |
| **Nord** *(requires `NavalDLC`)* | Order of the Sea Drake, Order of the Storm Raven |

---

## Requirements

This mod targets **Bannerlord `v1.5.7`** and requires the standard BUTR stack:

1. [Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006)
2. [ButterLib](https://www.nexusmods.com/mountandblade2bannerlord/mods/2018)
3. [UIExtenderEx](https://www.nexusmods.com/mountandblade2bannerlord/mods/2102)
4. [MCMv5 (Mod Configuration Menu)](https://www.nexusmods.com/mountandblade2bannerlord/mods/612)

---

## For Modders: Defining Custom Orders

Any sub-mod or total conversion can register custom orders by placing a `knighthood_orders.xml` file in its `ModuleData/` folder. All active modules are discovered automatically at startup.

```xml
<?xml version="1.0" encoding="utf-8"?>
<KnighthoodOrders>
  <KnighthoodOrder id="order_steel_lily"
                   culture="vlandia"
                   grandmaster_settlement_id="town_V3"
                   name="{=ko_steel_lily_name}Order of the Steel Lily"
                   description="{=ko_steel_lily_desc}Vlandian order fielding couched lance charges and defensive pikemen."
                   can_found_chapter="true"
                   is_landless="false"
                   preceptor_id="steel_lily_preceptor"
                   grandmaster_name="{=bko_gm_steel_lily}Grandmaster Geoffroi de Valmont">

    <Banner code="11.12.12.1528.1528.764.764.0.0.0.218.13.13.512.512.764.764.0.0.0" />
    <FoundingRequirements min_clan_tier="3" min_relation="15" gold_cost="30000" influence_cost="25" />

    <ChapterTiers>
      <Tier level="1" cost="0" />
      <Tier level="2" cost="15000" />
      <Tier level="3" cost="30000" />
    </ChapterTiers>

    <SettlementEffects security_bonus="2.5" loyalty_bonus="1.0" prosperity_bonus="1.5"
                       garrison_xp_daily="35" daily_garrison_recovery="1" />
    <PatrolSettings template_id="bko_order_patrol_party" spawn_interval_days="7" patrol_radius="35" />

    <RivalOrders>
      <Rival id="order_silver_wolf" penalty="20" />
    </RivalOrders>

    <Troops>
      <Troop id="steel_lily_bulwark" tier="6" min_chapter_tier="1" daily_cost="4"
             recruit_min_rank="2" recruit_package_size="2" recruit_min_chapter_tier="1"
             recruit_gold_cost="1000" recruit_gold_cost_rank4="850" />
      <Troop id="steel_lily_knight" tier="7" min_chapter_tier="2" daily_cost="7"
             recruit_min_rank="3" recruit_package_size="1" recruit_min_chapter_tier="2"
             recruit_gold_cost="1500" recruit_gold_cost_rank4="1275" />
    </Troops>

    <InvestitureRewards>
      <Reward rank="3" item="bko_steel_lily_lance" quality="Masterwork" />
      <Reward rank="4" item="bko_steel_lily_armor" quality="Masterwork" />
      <Reward rank="5" item="bko_steel_lily_helmet" quality="Common" attribute="Vigor" />
    </InvestitureRewards>

    <Armory>
      <Item id="bko_steel_lily_squire_vlandia_pike_1_t5" min_rank="2" gold_cost="6500" category="weapon" />
      <Item id="bko_steel_lily_knight_vlandia_lance_2_t4" min_rank="3" gold_cost="10000" category="weapon" />
    </Armory>
  </KnighthoodOrder>
</KnighthoodOrders>
```

Optional module gating can be declared on `<KnighthoodOrder>` via `required_module="ModuleId"` (for example, `NavalDLC`).

---

## Building from Source

This project uses the [BUTR Module SDK](https://github.com/BUTR/Bannerlord.BuildResources) (`Bannerlord.BUTRModule.Sdk` `1.1.0.124`) targeting `net472` (C# 10, `x64`).

### Prerequisites
- .NET SDK with the **.NET Framework 4.7.2** targeting pack installed.
- Environment variable `BANNERLORD_GAME_DIR` pointing to your Bannerlord installation (e.g. `C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord`).

### Verification Build (No Deploy)
```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

### Standard Build (Deploys to Game `Modules/`)
```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug
```

---

## License

Distributed under the **MIT License**. See [`LICENSE`](LICENSE) for details.
