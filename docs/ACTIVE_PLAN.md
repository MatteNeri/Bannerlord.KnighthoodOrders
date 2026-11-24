# Piano Attivo — Livrea e Stemma degli Ordini sul Campo di Battaglia (Step 1)

> **Stato del Piano:** Validato staticamente su codice mod e decompilati v1.5.5. Pronto per `IMPLEMENT` su conferma esplicita dell'utente.
> **Decisioni confermate dall'utente:**
> - Il bollino flottante sopra la testa degli alleati (`MissionAgentLabelView`) resta quello del **clan/esercito** (non sovrascritto con lo stemma dell'ordine).
> - La variazione cromatica casuale nativa per truppe non-eroe (`AgentBuildData.RandomizeColors`) resta invariata.
> - Nessuna modifica a menu UI fuori battaglia o dipendenze OSA/OSS/OSW in questo step (approccio incrementale).

---

## 1. Obiettivo e Perimetro

Rendere riconoscibili sul campo di battaglia tutti i membri non-eroe degli ordini cavallereschi (Scudieri `*_bulwark`, Cavalieri `*_knight` ed eventuali spawn diretti del template Precettore `*_preceptor`), indipendentemente dal party o fazione in cui combattono (party del giocatore, lord, guarnigioni, pattuglie territoriali, compagnie erranti, battaglie navali e Prova d'Arena BKO):

- **Armature, elmi e mantelli** con `<Flags UseTeamColor="true" />` (e relativo LOD a distanza) assumono i colori primario/secondario estratti dal `<Banner code="..." />` dell'ordine.
- **Bardature cavalli** (`HorseHarness`) con `<Flags UseTeamColor="true" />` assumono gli stessi colori dell'ordine.
- **Scudi** (`WeaponItemBeginSlot..Weapon3`) con `using_tableau="true"` mostrano lo **stemma dell'ordine**.
- **Bollino flottante alleato** (`MissionAgentLabelView`) e **stendardo di formazione** (`EquipmentIndex.ExtraWeaponSlot` del portabandiera) conservano il banner originale del **clan/esercito/team**.
- **Fuori perimetro in questo step:** armature/tabarri `BodyArmor` con `using_tableau="true"` (che leggono `agent.Origin.Banner` in `MissionScreen.cs:4435`; oggi `bko_items.xml` ha 0 armature `using_tableau` e 26 scudi `using_tableau`), anteprime UI nei menu (`PartyScreen`, Enciclopedia, Reclutamento) e sub-mod OSA/OSS/OSW.

---

## 2. File da Creare o Modificare

### 2.1 File C# esistenti da modificare

1. `Bannerlord.KnighthoodOrders/Core/Services/KnighthoodOrderManager.cs`
   - Aggiunta cache `O(1)` per lookup truppa → ordine:
     - Campo privato: `private readonly Dictionary<string, KnighthoodOrder> _orderByTroopId = new(StringComparer.OrdinalIgnoreCase);`
     - Metodo pubblico: `public KnighthoodOrder? GetOrderByTroopId(string? troopId)`
     - Helper privato: `private void IndexOrderTroops(KnighthoodOrder order)` richiamato alla registrazione di ogni ordine (indicizza tutti i `Troop.Id` di `order.Troops` e `order.PreceptorId` se non vuoto) e `RebuildTroopOrderIndex()` (oppure pulizia di `_orderByTroopId` in `Clear()` e `LoadAllOrders()` + re-indicizzazione a ogni inserimento in `_orders[order.Id] = order`, rimuovendo eventuali vecchi mapping in caso di override dello stesso `order.Id` da sub-mod).
   - **Nota compatibilità:** usa esclusivamente gli ID registrati nei file `knighthood_orders.xml` attivi (incluse eventuali sub-mod di terzi); zero hardcoding sui 14 ordini base.

2. `Bannerlord.KnighthoodOrders/Core/Services/OrderBannerService.cs`
   - Refactor interno minimo per evitare duplicazione tra `TryCreateBannerCopy` e il lookup visivo di missione:
     - Helper privato: `private static bool TryGetValidatedTemplate(KnighthoodOrder order, out Banner? template, out string reason)` (incapsula validazione struttura/catalogo e caching in `ValidatedTemplates`).
     - Nuovo metodo pubblico:
       ```csharp
       public static bool TryGetBattleVisualIdentity(
           KnighthoodOrder order,
           out uint primaryColor,
           out uint secondaryColor,
           out Banner? banner,
           out string reason)
       ```
     - Estrae `primaryColor = BannerManager.GetColor(template.BannerDataList[0].ColorId)` e `secondaryColor = BannerManager.GetColor(template.BannerDataList[1].ColorId)`, restituendo il template validato in sola lettura (evita allocazioni ripetute di `Banner` per centinaia di agenti e massimizza il riuso della cache texture di `BannerVisual`, come il codice nativo che condivide `Clan.Banner`).
     - `TryCreateBannerCopy` continua a restituire `new Banner(template)` per i possessori mutabili (`Clan`, `PartyBase`).

### 2.2 Nuovo file C# da creare

3. `Bannerlord.KnighthoodOrders/Patches/OrderBattleVisualPatches.cs`
   - Classe statica con due patch Harmony mirate e non distruttive (`void`, nessun `return false`, nessun cambio di `AgentBuildData.AgentBanner`):

   - **Patch 1 — `Mission.SpawnAgent` (`HarmonyPrefix`):**
     - Firma target verificata su v1.5.5 (`TaleWorlds.MountAndBlade.Mission`, `Mission.cs:4176`):
       `SpawnAgent(AgentBuildData agentBuildData, bool spawnFromAgentVisuals = false, Equipment agentSpawnEquipment = null, ItemObject formationBannerItem = null)`
     - Firma Prefix:
       ```csharp
       [HarmonyPrefix]
       [HarmonyPatch(typeof(Mission), nameof(Mission.SpawnAgent),
           new[] { typeof(AgentBuildData), typeof(bool), typeof(Equipment), typeof(ItemObject) })]
       public static void SpawnAgentPrefix(AgentBuildData? agentBuildData)
       ```
     - Comportamento:
       1. Se `agentBuildData?.AgentCharacter` è `null` o `IsHero`, esce subito.
       2. Chiama `KnighthoodOrderManager.Instance.GetOrderByTroopId(character.StringId)`. Se `null`, esce subito (zero impatto su truppe vanilla/altre mod).
       3. Chiama `OrderBannerService.TryGetBattleVisualIdentity(order, out uint primary, out uint secondary, out _, out _)`. Se `false`, esce lasciando intatti i colori originali.
       4. Applica **solo**:
          - `agentBuildData.ClothingColor1(primary);`
          - `agentBuildData.ClothingColor2(secondary);`
       5. **Non modifica `agentBuildData.AgentBanner`** né `RandomizeColors`: in questo modo `Mission.cs:4399` passa il banner originale a `MissionAgentLabelView.OnAgentBuild` (mantenendo il bollino del clan/esercito) e la variazione cromatica nativa resta intatta.
       6. Anche il cavallo (`agent2`) riceve automaticamente `primary/secondary` a `Mission.cs:4380-4381` (colorando le bardature `UseTeamColor="true"` in `MountVisualCreator.cs:209-212`).

   - **Patch 2 — `Agent.InitializeMissionEquipment` (`HarmonyPostfix`):**
     - Firma target verificata su v1.5.5 (`TaleWorlds.MountAndBlade.Agent`, `Agent.cs:3660`):
       `InitializeMissionEquipment(MissionEquipment missionEquipment, Banner banner)`
     - Firma Postfix:
       ```csharp
       [HarmonyPostfix]
       [HarmonyPatch(typeof(Agent), nameof(Agent.InitializeMissionEquipment),
           new[] { typeof(MissionEquipment), typeof(Banner) })]
       public static void InitializeMissionEquipmentPostfix(Agent __instance)
       ```
     - Comportamento:
       1. Se `__instance?.Character` è `null`, `IsHero`, oppure `__instance.Equipment == null`, esce subito.
       2. Risolve l'ordine via `KnighthoodOrderManager.Instance.GetOrderByTroopId(__instance.Character.StringId)` e il banner via `OrderBannerService.TryGetBattleVisualIdentity(...)`.
       3. Itera esclusivamente gli slot arma ordinari da `EquipmentIndex.WeaponItemBeginSlot` (`0`) a `< EquipmentIndex.ExtraWeaponSlot` (`4`, escluso — preservando intatto eventuale stendardo di formazione nel `ExtraWeaponSlot`).
       4. Per ogni slot non vuoto con `weapon.Item != null && weapon.Item.IsUsingTableau`:
          - Sostituisce lo slot con `new MissionWeapon(weapon.Item, weapon.ItemModifier, orderBanner, weapon.Amount)` (preservando modificatore e HP/quantità; `Agent.OnWeaponSlotUpdated` a `Agent.cs:5615` invalida solo `_isBracingCacheValid = false` senza chiamate native).
     - Entrambe le patch sono racchiuse in `try/catch` con `Debug.Print` diagnostico isolato per evitare crash in missione.

---

## 3. Impatti su SaveSystem, Performance e Compatibilità Mod

- **SaveSystem (`SyncData` / `SaveableTypeDefiner`):** **Nessun impatto.** Zero nuovi campi persistenti; 100% compatibile con i salvataggi esistenti (anche aggiungendo/rimuovendo la modifica in corsa).
- **Performance:** Lookup `Dictionary` `O(1)` solo allo spawn dell'agente (mai per tick/frame); zero allocazioni di `Banner` per agente; zero ricreazioni di mesh post-build.
- **Compatibilità Harmony:**
  - Nessun `return false`, nessun Transpiler, nessuna modifica a `MissionAgentLabelView` o `SandBox.View`.
  - Perimetro strettamente limitato ai `CharacterObject` non-eroe presenti in `KnighthoodOrderManager`. Truppe vanilla, eroi e truppe di altre mod conservano integralmente i valori calcolati dal gioco o da altre mod.
  - Eseguito prima di `BuildAgent`, quindi compatibile con `NavalDLC` (battaglie navali), assedi, hideout, battaglie campali e `OrderArenaTrialMissionController`.
  - **Nota sui Precettori/Gran Maestri eroi:** essendo già membri del clan dell'organizzazione dell'ordine (`orderClan` con `Color`, `Color2` e `Banner` applicati da `OrderBannerService.ApplyToOrganization`), nelle scene in cui compaiono come eroi ereditano già l'identità dell'ordine dal loro clan senza bisogno di patch sugli eroi.

---

## 4. Ordine degli Step Compilabili e Criteri di Verifica

1. **Step 1.1 — Indicizzazione truppe e helper visivo (`KnighthoodOrderManager.cs`, `OrderBannerService.cs`):**
   - Aggiungere `GetOrderByTroopId` e `TryGetBattleVisualIdentity`.
   - *Verifica:* `dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=` verde con 0 errori e 0 warning.
2. **Step 1.2 — Patch Harmony di battaglia (`Patches/OrderBattleVisualPatches.cs`):**
   - Creare `OrderBattleVisualPatches.cs` (registrato automaticamente da `harmony.PatchAll()` in `SubModule.cs:19`).
   - *Verifica statica:*
     - Build di verifica `dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=` con 0 errori e 0 warning.
     - Controllo log di avvio `[BKO] Harmony registered:` per `TaleWorlds.MountAndBlade.Mission.SpawnAgent` e `TaleWorlds.MountAndBlade.Agent.InitializeMissionEquipment`.
3. **Step 1.3 — Matrice di collaudo in gioco (su salvataggio di test, dopo eventuale deploy autorizzato):**
   - **Test A (Party del giocatore con colori contrastanti):** reclutare Squire e Knight di 2 ordini diversi (es. Steel Lily blu/argento + Iron Rose argento/rosso) in un clan giocatore con colori distinti (es. giallo/verde). Verificare in battaglia:
     - Armature/elmi/mantelli `UseTeamColor` e bardature `UseTeamColor` nei colori del rispettivo ordine (non giallo/verde).
     - Scudi con lo stemma del rispettivo ordine.
     - Bollino flottante sopra la testa degli alleati **con lo stemma del clan del giocatore**.
     - Se un cavaliere porta lo stendardo di formazione (`ExtraWeaponSlot`), lo stendardo resta quello del clan/esercito.
   - **Test B (Truppe vanilla nello stesso esercito):** verificare che fanti/cavalieri vanilla nello stesso party continuino a mostrare i colori e gli scudi del giocatore senza alterazioni.
   - **Test C (Pattuglia territoriale + Compagnia errante + Prova d'Arena Rango 2→3):** verificare che i 3 avversari dell'arena e le pattuglie dell'ordine mostrino colori e scudi dell'ordine.
   - **Test D (Valutazione cromatica):** verificare visivamente la resa dei colori banner sulle stoffe per individuare eventuali ordini con contrasto scarso o eccessivo.
