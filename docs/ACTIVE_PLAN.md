# Piano Attivo — Refactor Completo della Carriera negli Ordini Cavallereschi

> **Stato del Piano:** Validato e completo (Parte 1 + Parte 2). Pronto per l'esecuzione (`IMPLEMENT`) su conferma dell'utente.

---

## 1. Obiettivo e Architettura Generale

Rifondare la progressione del giocatore negli Ordini Cavallereschi sostituendo la scala a 10 livelli e i residui della valuta `Favor` con una carriera strutturata su:
- **5 ranghi distinti** con hard-cap dei Punti Servizio a ogni soglia;
- **4 Prove d'Investitura** meccanicamente diverse (Territorio → Arena 1v1×3 → Distaccamento Tattico → Schiera Consacrata contro il Gran Campione);
- **3 ricompense fisiche d'investitura** (Arma *Masterwork* al Rango 3, Armatura *Lordly* al Rango 4, Elmo-Reliquia con `+1 Attributo` nel set da battaglia al Rango 5);
- **Separazione netta** tra Incarichi per Esterni (logistica/supporto, 0 punti rango) e Doveri dell'Ordine (marziali/territoriali, riservati ai membri);
- **Uscita volontaria dall'ordine** con **Bando Permanente** irreversibile;
- **Rimozione del vincolo `is_landless`** sulla fondazione dei capitoli (tutti i 14 ordini possono fondare capitoli).

### Tabella Riassuntiva dei 5 Ranghi
| Rango | Titolo EN / IT | Punti Servizio (Cap) | Prova d'Investitura per Raggiungerlo | Sblocchi di Ruolo | Ricompensa Fisica d'Investitura |
|---:|---|---:|---|---|---|
| **0** | Outsider / Esterno | — | — | Incarichi esterni (oro + relazione, **0 punti rango**) | — |
| **1** | Novice / Novizio | `0` | Giuramento d'ingresso | Accesso ai Doveri dell'Ordine (bacheca membri e soccorso pattuglie) | — |
| **2** | Lay Brother / Confratello | `40` | **Prova di Disciplina:** completare almeno 2 Doveri territoriali di tipo diverso | Reclutamento Scudieri (`*_bulwark`), accesso set `squire_*` in Armeria | — |
| **3** | Knight Brother / Cavaliere | `120` | **Giudizio delle Armi (Arena 1→1→1):** battere a piedi in sequenza 1 Scudiero e 2 Cavalieri dell'ordine senza cure intermedie | Reclutamento Cavalieri (`*_knight`), accesso set `knight_*` in Armeria, doveri marziali avanzati | **Arma distintiva** (`ItemQuality.Masterwork`) + eventuale secondario (`secondary_item_id`) |
| **4** | Knight Commander / Cavaliere Comandante | `280` | **Prova di Comando:** ricevere un distaccamento di 12 uomini dell'ordine (`8` Scudieri + `4` Cavalieri), sconfiggere l'incursione ostile e riportarne vivi almeno `6` (`≥ 50%`) | Comando diretto pattuglie dell'ordine, sconto reclutamento truppe | **Armatura distintiva** (`ItemQuality.Masterwork` → *Lordly*) |
| **5** | High Paladin / Alto Paladino | `520` | **La Schiera Consacrata (dal Gran Maestro):** sconfiggere l'Armata del Gran Campione Rivale in battaglia 1v1 (senza lord alleati esterni) schierando nel proprio party almeno `25` truppe dell'ordine | Grado massimo dell'ordine | **Elmo-Reliquia** (`ItemQuality.Common`, **+1 Attributo** attivo nel set da battaglia, anche dopo eventuale uscita) |

---

## 2. File da Creare o Modificare

### 2.1 Nuovi file C#
1. `Bannerlord.KnighthoodOrders/Core/Models/OrderInvestitureReward.cs`
   - Modello dati per `<Reward>` in `<InvestitureRewards>`:
     ```csharp
     public sealed class OrderInvestitureReward
     {
         public int Rank { get; set; }
         public string ItemId { get; set; } = string.Empty;
         public string SecondaryItemId { get; set; } = string.Empty;
         public ItemQuality Quality { get; set; } = ItemQuality.Common;
         public string AttributeId { get; set; } = string.Empty;
     }
     ```
2. `Bannerlord.KnighthoodOrders/Patches/OrderRelicAttributePatches.cs`
   - Wrapper `OrderRelicAttributePropertyOwner : IReadOnlyPropertyOwner<CharacterAttribute>` che delega al `IReadOnlyPropertyOwner<CharacterAttribute>` precedente e somma `+1` per l'attributo della reliquia equipaggiata in `hero.BattleEquipment[EquipmentIndex.Head]`.
   - Harmony `Postfix` su `Hero.GetAttributeValue(CharacterAttribute)` (`TaleWorlds.CampaignSystem.Hero:1470`).
   - Harmony `Postfix` sul getter `Hero.CharacterAttributes` (`TaleWorlds.CampaignSystem.Hero:245`).
   - Harmony `Postfix` su `ItemMenuVM.RefreshItemTooltips` e `TooltipRefresherCollection.RefreshItemTooltip` per aggiungere la riga del bonus attributo nel tooltip dell'elmo-reliquia.
3. `Bannerlord.KnighthoodOrders/Missions/OrderArenaTrialMissionController.cs`
   - `MissionLogic` per la Prova d'Armi (Rango 2 → 3) aperta tramite `SandBoxMissions.OpenArenaDuelMission(scene, location)`:
     - Spawna il giocatore a piedi (`NoHorses(true)`) con `Hero.MainHero.BattleEquipment`.
     - Gestisce la coda di 3 avversari sequenziali (`[bulwarkCharacter, knightCharacter, knightCharacter]`), spawnando il successivo a `3s` dalla caduta del precedente **senza** rigenerare la salute del giocatore.
     - Invoca `Action<bool> onTrialCompleted` (`true` se tutti e 3 gli avversari sono stati abbattuti, `false` se il giocatore cade).

### 2.2 File C# esistenti da modificare
1. `Bannerlord.KnighthoodOrders/Core/Models/OrderEnums.cs`
   - Aggiornamento `OrderRank` a 5 gradi (`Outsider = 0, Novice = 1, LayBrother = 2, KnightBrother = 3, KnightCommander = 4, HighPaladin = 5`).
   - Aggiunta in `OrderQuestType` di:
     - `CommanderTrial = 10` (Prova di Comando 3 → 4 con distaccamento di 12 unità dell'ordine).
     - `HighPaladinTrial = 11` (Grande Prova 4 → 5 contro l'Armata del Gran Campione Rivale).
2. `Bannerlord.KnighthoodOrders/Core/Models/OrderProgressionDefinition.cs`
   - Rimozione di `FavorCap`, `WeeklyFavor` e `FavorAwardResult`.
3. `Bannerlord.KnighthoodOrders/Core/Models/OrderArmoryItem.cs`
   - Rimozione di `FavorCost`.
4. `Bannerlord.KnighthoodOrders/Core/Models/OrderTroopDefinition.cs`
   - Rimozione di `RecruitFavorCost`; default `RecruitMinRank` impostati a `2` (scudieri) e `3` (cavalieri).
5. `Bannerlord.KnighthoodOrders/Core/Models/KnighthoodOrder.cs`
   - Aggiunta di `public Dictionary<int, OrderInvestitureReward> InvestitureRewards { get; set; } = new();`.
6. `Bannerlord.KnighthoodOrders/Core/Services/KnighthoodBuildingManager.cs`
   - `CanOrderHaveChapter(KnighthoodOrder? order)`: rimozione di `!order.IsLandless` (verifica solo `order != null && order.CanFoundChapter`).
7. `Bannerlord.KnighthoodOrders/Core/Services/KnighthoodOrderManager.cs`
   - `ParseProgression`: validazione di **5 livelli** (`1..5`), senza attributi `favor_cap` / `weekly_favor`.
   - `ParseOrderElement`: parsing di `<InvestitureRewards>` e popolamento del dizionario statico `RelicHelmetAttributeByItemId` (`IReadOnlyDictionary<string, string>`).
   - `ParseArmory` / `ParseArmoryRank`: rimozione dell'obbligo `favor_cost`; scala `min_rank` `1..5` (con fallback di compatibilità per `1..10`).
8. `Bannerlord.KnighthoodOrders/Quests/KnighthoodOrderQuest.cs`
   - Rimozione del campo/proprietà `_rewardFavor` (mantenuto solo indice `[SaveableField(5)]` deprecato per non alterare gli indici del SaveDefiner, ma inutilizzato).
   - Gestione di `OrderQuestType.CommanderTrial`:
     - All'avvio: aggiunge `8` Scudieri (`*_bulwark`) e `4` Cavalieri (`*_knight`) a `MobileParty.MainParty.MemberRoster` e genera il party ostile d'incursione.
     - Alla consegna/termine: calcola quante delle 12 unità dell'ordine sono presenti nel `MemberRoster` del giocatore, le ritira dal party e verifica la soglia `>= 6` (`50%`) per il successo della prova.
   - Gestione di `OrderQuestType.HighPaladinTrial`:
     - All'avvio: genera l'Armata del Gran Campione Rivale (`90–110` truppe d'élite Tier 6–7 dell'Ordine Rivale).
     - In `OnMapEventStarted` / `OnMapEventEnded`: verifica che il lato del giocatore non contenga lord/party esterni (solo `MainParty` ed eventuali pattuglie dello stesso ordine) e che `MainParty.MemberRoster` schieri almeno `25` unità dell'ordine (`*_bulwark` + `*_knight`). Se il bersaglio viene sconfitto violando queste condizioni, la prova fallisce con messaggio esplicito e può essere ritentata.
9. `Bannerlord.KnighthoodOrders/Behaviors/KnighthoodOrderCampaignBehavior.cs`
   - **Gestione Rango Investito e Hard-Cap Punti:**
     - `GetPlayerProgressionRank(string orderId)` restituisce il rango effettivamente investito (`_celebratedRanks[orderId]`, inizializzato a `1` in `TryJoinOrder`), non il rango grezzo dei punti.
     - `GetNextRankPointsCap(string orderId)` restituisce `RankPointsRequired` per `currentRank + 1`.
     - `AddRankPoints(string orderId, int amount)` blocca l'accumulo a `GetNextRankPointsCap(orderId)` finché il giocatore non supera la prova e riceve l'investitura per `currentRank + 1`, mostrando un avviso quando la soglia per la Prova d'Investitura è raggiunta.
   - **Separazione Bacheca Incarichi (Esterni vs Membri):**
     - `RefreshChapterQuestBoard`:
       - Se `!IsMember(order.Id)`: estrae solo da `{ DeliverMessage, ArmoryDelivery, WarhorseDelivery, VillageRelief, PurgeOutlawHost }` con `rewardRankPoints = 0`.
       - Se `IsMember(order.Id)`: estrae solo da:
         - Rango `>= 1`: `PurgeOutlawHost` (`20` pt), `ClearHideout` (`20` pt), `VillageRelief` (`20` pt);
         - Rango `>= 2`: `TournamentChampion` (`25` pt), `HuntOathbreaker` (`30` pt);
         - Rango `>= 3`: `RivalTrialOfHonor` (`35` pt, solo se `order.RivalOrderIds` ha un ordine attivo).
   - **Tracciamento Doveri, Prove d'Investitura e Consegna Ricompense:**
     - `_completedMemberDutyTypesByOrder` (`Dictionary<string, List<int>>` in `SyncData`): registra i tipi di dovere completati dal membro per la Prova 1 → 2 (`>= 2` tipi distinti).
     - `StartArenaKnightTrial(Settlement settlement, KnighthoodOrder order)`: avvia la missione d'arena 1→1→1 e, al successo, promuove a Rango 3 e consegna il `Reward` di Rango 3 (`ItemQuality.Masterwork`).
     - `StartCommanderTrialQuest(Settlement settlement, KnighthoodOrder order)`: avvia `OrderQuestType.CommanderTrial`; al completamento promuove a Rango 4 e consegna il `Reward` di Rango 4 (`ItemQuality.Masterwork` / *Lordly*).
     - `StartHighPaladinTrialQuest(Settlement settlement, KnighthoodOrder order)`: avviata dal dialogo col Gran Maestro a `520` pt; al completamento promuove a Rango 5 e consegna l'Elmo-Reliquia di Rango 5.
     - `DeliverInvestitureReward(KnighthoodOrder order, int newRank)`: risolve `ItemObject` + `ItemModifier` tramite `ItemModifierGroup.GetModifiersBasedOnQuality(reward.Quality)` e aggiunge gli oggetti a `MobileParty.MainParty.ItemRoster`.
   - **Uscita Volontaria e Bando Permanente:**
     - `_bannedOrderIds` (`List<string>` in `SyncData`) + `IsBannedFromOrder(string orderId)`.
     - Dialogo a doppia conferma con Precettore / Gran Maestro → `LeaveOrderWithPermanentBan(KnighthoodOrder order)`:
       - Aggiunge `order.Id` a `_bannedOrderIds`;
       - Azzera `_activePlayerOrderId`, `_orderRankPoints[order.Id]`, `_celebratedRanks[order.Id]`;
       - Annulla eventuali quest attive dell'ordine;
       - Applica `-50` relazione col Gran Maestro e `-50` Renown al clan del giocatore;
       - Blocca permanentemente `TryJoinOrder`, `CanAccessChapterServices` e il dialogo di espiazione/riconciliazione col Gran Maestro per quell'ordine.
10. `Bannerlord.KnighthoodOrders/Core/Services/OrderUiStateProvider.cs`, `Core/ViewModels/OrderRecruitmentVM.cs`, `Commands/KnighthoodOrderCheats.cs`
    - Rimozione residui `Favor`; aggiornamento soglie di rango a `1..5` (reclutamento scudieri al rango `2`, cavalieri al rango `3`, sconto al rango `4`).

### 2.3 File XML da modificare
1. `Bannerlord.KnighthoodOrders/_Module/ModuleData/knighthood_orders.xml`
   - `<Progression>`: 5 livelli (`1: 0`, `2: 40`, `3: 120`, `4: 280`, `5: 520`), rimossi `favor_cap` e `weekly_favor`.
   - Attributo `is_landless="false"` su tutti i 14 ordini.
   - `<Troops>`: rimossi `favor_cost`, `recruit_favor_cost`, `donation_recruit_cost`; `recruit_min_rank="2"` per `*_bulwark` e `recruit_min_rank="3"` per `*_knight`.
   - `<InvestitureRewards>`: aggiunto per ciascuno dei 14 ordini (Ranghi 3, 4 e 5 con relativo `attribute` sull'elmo di Rango 5).
   - `<Armory>`: rimossi `favor_cost` e i 3 pezzi d'investitura; `min_rank="2"` per `squire_*` e `min_rank="3"` per `knight_*` e munizioni d'ordine.
2. `Bannerlord.KnighthoodOrders/_Module/ModuleData/bko_items.xml`
   - Rimozione di `value="1"` dai 46 oggetti distintivi d'ordine.
   - `bko_dune_wind_helmet`: `head_armor="48"` (da `36`).
   - `bko_solar_eagle_armor` e `bko_gilded_lance_armor`: `body_armor="59"` (da `65`).
3. `Bannerlord.KnighthoodOrders/_Module/ModuleData/spnpccharacters.xml`
   - Scambio dei 3 pezzi d'investitura tra `*_knight` (che usa il set `bko_<order>_knight_*`) e `*_preceptor` (che indossa `bko_<order>_<weapon>`, `bko_<order>_armor`, `bko_<order>_helmet`).
4. File di localizzazione IT (`bko_menus_and_ui_it.xml`, `bko_dialogs_and_lore_it.xml`, `bko_quests_it.xml`)
   - Titoli dei 5 ranghi, dialoghi per le 4 Prove d'Investitura, doppia conferma di uscita/bando e tooltip dell'Elmo-Reliquia.

---

## 3. Impatti su SaveSystem e Harmony

- **SaveSystem (`KnighthoodOrderSaveDefiner.cs` e `SyncData`):**
  - Nessun nuovo tipo custom da registrare in `KnighthoodOrderSaveDefiner` (`Dictionary<string, List<int>>` e `List<string>` sono già supportati dai container registrati).
  - In `KnighthoodOrderCampaignBehavior.SyncData`:
    - Aggiunta sincronizzazione di `_bannedOrderIds` (`List<string>`) e `_completedMemberDutyTypesByOrder` (`Dictionary<string, List<int>>`) con fallback a collezioni vuote se `null` su salvataggi precedenti.
    - Incremento `_playerProgressionSchemaVersion` a `2`: converte eventuali ranghi `1..10` in `1..5` (`(oldRank + 1) / 2`) e allinea `_orderRankPoints` alla soglia corrispondente.
- **Harmony (`OrderRelicAttributePatches.cs`):**
  - `Hero.GetAttributeValue(CharacterAttribute)` (`Postfix`): `O(1)` lookup su `KnighthoodOrderManager.Instance.RelicHelmetAttributeByItemId` per l'elmo in `BattleEquipment[EquipmentIndex.Head]`.
  - `Hero.CharacterAttributes` getter (`Postfix`): avvolge il `IReadOnlyPropertyOwner<CharacterAttribute>` già restituito solo se l'eroe indossa un elmo-reliquia BKO nel set da battaglia.
  - `ItemMenuVM.RefreshItemTooltips` e `TooltipRefresherCollection.RefreshItemTooltip` (`Postfix`): aggiunge la proprietà localizzata del `+1 Attributo` solo agli elmi-reliquia BKO.

---

## 4. Ordine degli Step Compilabili e Criteri di Verifica

1. **Step 1 — Modelli Dati, Rimozione Favor, Scala 5 Ranghi e XML (`knighthood_orders.xml`, `bko_items.xml`, `spnpccharacters.xml`):**
   - Creazione `OrderInvestitureReward.cs`, aggiornamento `OrderEnums.cs`, `OrderProgressionDefinition.cs`, `OrderArmoryItem.cs`, `OrderTroopDefinition.cs`, `KnighthoodOrder.cs`, `KnighthoodOrderManager.cs`, `KnighthoodBuildingManager.cs` e dei 3 file XML dati.
   - *Verifica:* build di verifica (`dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=`) e validazione sintattica XML.
2. **Step 2 — Patch Harmony Elmi-Reliquia (`+1 Attributo` e Tooltip) e Consegna Ricompense d'Investitura:**
   - Creazione `OrderRelicAttributePatches.cs` e metodo `DeliverInvestitureReward` in `KnighthoodOrderCampaignBehavior.cs`.
   - *Verifica:* build con 0 errori e 0 warning.
3. **Step 3 — Separazione Doveri/Esterni, Hard-Cap Punti, 4 Prove d'Investitura (`OrderArenaTrialMissionController.cs` + `KnighthoodOrderQuest.cs`) e Bando Permanente:**
   - Implementazione di `OrderArenaTrialMissionController.cs`, estensione di `KnighthoodOrderQuest.cs` per `CommanderTrial` e `HighPaladinTrial`, dialoghi di prova e uscita/bando in `KnighthoodOrderCampaignBehavior.cs`, pulizia UI/Cheats e localizzazione IT/EN.
   - *Verifica:* build finale `dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=` con 0 errori e 0 warning, validazione XML 100%.

---

## 5. Stato Esecuzione: COMPLETATO
Tutti gli step sono stati completati con successo:
- Scala a 5 ranghi attiva (`0: Estraneo`, `1: Novizio`, `2: Confratello Laico`, `3: Cavaliere Confratello`, `4: Cavaliere Comandante`, `5: Alto Paladino`).
- Rimozione integrale della valuta `Favor` e del tributo settimanale; mantenuti i tributi in cavalli e prigionieri.
- Sblocco fondazione capitoli (`is_landless="false"`) per tutti i 14 ordini.
- Ricompense d'investitura e patch Harmony `+1 Attributo` attiva per l'elmo di rango 5 equipaggiato nello slot testa da battaglia.
- 4 prove d'investitura implementate (doveri territoriali per Rango 2, arena gauntlet a piedi 1v1x3 per Rango 3, distaccamento comando per Rango 4, Schiera Consacrata per Rango 5).
- Separazione logica incarichi esterni (0 pt) e doveri confratelli con hard-cap al punteggio del rango successivo.
- Uscita volontaria con doppia conferma e bando permanente.
- Migrazione schema v2 in `SyncData` per salvataggi preesistenti.
- Build di verifica: 0 avvisi, 0 errori. Validazione XML: superata al 100%.
