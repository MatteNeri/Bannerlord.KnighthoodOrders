# Bannerlord: Knighthood Orders

[![Bannerlord](https://img.shields.io/badge/Bannerlord-v1.4.8+-red.svg)](https://www.taleworlds.com/)
[![Framework](https://img.shields.io/badge/.NET-Framework%204.7.2%20%7C%206.0-blue.svg)](https://dotnet.microsoft.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)
[![BUTR](https://img.shields.io/badge/Built%20with-BUTR%20Stack-purple.svg)](https://github.com/BUTR)

A lore-friendly, modular **Knighthood Orders** framework for **Mount & Blade II: Bannerlord**, inspired by the beloved chivalric orders of *Prophesy of Pendor*.

Establish chapters within your fiefs, convert seasoned soldiers into elite order champions, field roaming knightly patrols across Calradia, and expand the realm with community-created sub-mods.

---

## ✨ Key Features

- **🏰 Feudal Chapters & Upgrades:** Found an Order Chapter inside your towns and castles. Upgrade chapters across 3 progression tiers (Commandery &rarr; Chapterhouse &rarr; Grand Chapter) to unlock higher echelon units, fortify garrison security, and train veteran guards.
- **⚔️ Dynamic & Overhaul-Compatible Troop Conversion:** Convert elite soldiers into Order knights and sergeants by spending gold, clan influence, and training time. Base troops are resolved dynamically by unit formation (`Infantry`, `Cavalry`, `Ranged`) and tree type (`Regular` vs `Noble`), making the mod seamlessly compatible with major overhauls (*Europe 1100*, *Calradia Expanded*, *De Re Militari*, *RBM*).
- **🛡️ Roaming Orders & Inter-Order Rivalries:** Experience active knightly bands roaming the campaign map. Rival orders clash dynamically in battle, hunt down outlaws, and offer recruitment or chapter founding to lords who earn high renown with them.
- **📜 Modder-First Architecture (Pure XML):** Zero hardcoded C# logic for orders. Create new knighthood orders, custom conversion rates, and unique settlements simply by dropping an XML file into any active module's `ModuleData/` folder.
- **⚙️ Full MCM Integration:** Fine-tune troop conversion speed, costs, patrol spawn intervals, and culture resolution directly from the in-game Mod Configuration Menu.

---

## 📦 Requirements

This mod relies on the standard BUTR community stack:
1. [Harmony](https://www.nexusmods.com/mountandblade2bannerlord/mods/2006)
2. [ButterLib](https://www.nexusmods.com/mountandblade2bannerlord/mods/2018)
3. [UIExtenderEx](https://www.nexusmods.com/mountandblade2bannerlord/mods/2102)
4. [MCMv5 (Mod Configuration Menu)](https://www.nexusmods.com/mountandblade2bannerlord/mods/612)

---

## 🛠️ For Modders: Creating Custom Orders

Any sub-mod or total conversion can define its own knighthood orders by creating `ModuleData/knighthood_orders.xml`:

```xml
<?xml version="1.0" encoding="utf-8"?>
<KnighthoodOrders>
  <KnighthoodOrder id="order_steel_lily"
                   culture="Culture.vlandia"
                   name="{=ko_steel_lily_name}Order of the Steel Lily"
                   description="{=ko_steel_lily_desc}An ancient chivalric order of heavy lancers and pavise sergeants.">

    <FoundingRequirements min_clan_tier="3" gold_cost="40000" influence_cost="150" />
    <SettlementEffects security_bonus="1.5" garrison_xp_bonus="30" food_drain="2.0" />

    <Troops>
      <!-- Sergeant / Bulwark -->
      <Troop id="steel_lily_bulwark"
             role="Bulwark"
             tier="6"
             min_chapter_tier="1"
             base_tree="Regular"
             base_formation="Infantry"
             conversion_gold_cost="350"
             conversion_influence_cost="2"
             training_days="2" />

      <!-- High Knight -->
      <Troop id="steel_lily_knight"
             role="Knight"
             tier="7"
             min_chapter_tier="2"
             base_tree="Noble"
             base_formation="Cavalry"
             conversion_gold_cost="750"
             conversion_influence_cost="5"
             training_days="3" />
    </Troops>
  </KnighthoodOrder>
</KnighthoodOrders>
```

---

## 🏗️ Building from Source

This project uses the official [BUTR Module SDK](https://github.com/BUTR/Bannerlord.BUTRModule.Sdk) and supports dual-targeting (`net472` and `net6.0`).

### Prerequisites
- [.NET 6 SDK](https://dotnet.microsoft.com/download/dotnet/6.0) and .NET Framework 4.7.2 targeting pack.
- Set the environment variable `BANNERLORD_GAME_DIR` to your game directory (e.g. `C:\Program Files (x86)\Steam\steamapps\common\Mount & Blade II Bannerlord`).

### Build Command
```bash
dotnet build -c Debug
```

---

## 📄 License

Distributed under the **MIT License**. See [`LICENSE`](LICENSE) for details.
