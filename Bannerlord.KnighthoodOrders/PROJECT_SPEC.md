# Bannerlord Knighthood Orders (BKO) - Master Project Specification & Design Document

> **Document Status:** Living Master Spec  
> **Ultimo Aggiornamento:** 07/10/2026  
> **Obiettivo:** Definire l'architettura tecnica, le decisioni di design, le specifiche dati (XML), la roadmap e il registro delle decisioni per il modulo *Bannerlord Knighthood Orders*.

---

## 1. Vision & Gameplay Loop

Il progetto si propone di ricreare la profondità e l'atmosfera degli **Ordini Cavallereschi (Knighthood Orders)** resi celebri da *Prophesy of Pendor*, integrandosi organicamente con i sistemi nativi di **Mount & Blade II: Bannerlord** (politica dei clan, gestione economica e sicurezza dei feudi, gerarchie militari e mappa di campagna).

### Core Pillars
1. **Integrazione con la Signoria Feudale:** I capitoli non sono astratti: risiedono nei feudi (città e castelli). Ospitare un capitolo altera l'ecosistema del feudo (aumenta sicurezza ed esperienza della guarnigione a fronte di esenzioni fiscali e consumo di provviste).
2. **Conversione d'Élite (No Spam):** I cavalieri e i veterani dell'ordine non si arruolano nelle taverne. Richiedono l'investitura e l'addestramento di truppe regolari/nobili di alto livello native (Tier 5/6), consumando Denari, Influenza e tempo di addestramento.
3. **Presenza Viva sulla Mappa:** Gli ordini non vivono solo nelle guarnigioni: i capitoli schierano pattuglie d'élite a protezione dei territori del feudo contro banditi e predoni.
4. **Data-Driven & Modularity-First:** Il mod C# deve fungere da **framework universale**. Tutti gli ordini, i requisiti, i modificatori e le truppe sono definiti in XML e caricati a runtime, consentendo a sub-mod e total conversion di aggiungere ordini personalizzati senza toccare una riga di codice.

---

## 2. Architecture Decision Records (ADR)

Questa sezione registra le decisioni architetturali concordate durante il brainstorming, con le relative motivazioni.

### ADR-01: Framework Data-Driven tramite XML Esterno
* **Decisione:** Nessun ordine è cablato staticamente nel codice C#. Tutte le definizioni risiedono in file XML (`knighthood_orders.xml`).
* **Motivazione:** Massima estensibilità per la community. Con `ModuleHelper.GetActiveModules()` il sistema esegue l'auto-discovery di file XML in qualsiasi modulo attivo. Chi crea una sub-mod o una total conversion (es. *Europe 1100*, *Anno Domini*) può creare nuovi ordini semplicemente distribuendo un XML.

### ADR-02: Roster Modulare e Libero (Superamento dei 3 Ruoli Fissi)
* **Contesto:** Inizialmente era stato ipotizzato uno schema rigido a 3 ruoli fissi per ordine (*Schermagliatore*, *Baluardo*, *Campione*).
* **Decisione:** Adottato un modello **Modulare Libero (1..N Truppe per Ordine)** con ruoli concettuali (`role="Knight|Sergeant|Specialist|Bulwark|..."`).
* **Motivazione:** Non tutte le culture o ordini giustificano 3 ruoli rigidi. Un ordine Khuzait può focalizzarsi solo su arcieri a cavallo e lancieri d'élite; un ordine Battano su arcieri d'élite a piedi; un ordine Vlandiano su cavalleria pesante e fanti ausiliari. L'interfaccia utente mostrerà dinamicamente le truppe definite per quell'ordine specifico.

### ADR-03: Disaccoppiamento Statistiche/3D dalla Logica di Gameplay
* **Decisione:** Le definizioni visive ed equipaggiamento delle truppe usano il formato nativo Bannerlord (`NPCCharacters` in file XML come `knighthood_troops.xml`). Il file `knighthood_orders.xml` definisce solo i metadati di ordine, requisiti di conversione (`base_troop`), costi e impatti sul feudo.
* **Motivazione:** Mantiene piena compatibilità con l'engine di gioco, con i generatori di equipaggiamento e con le traduzioni native.

### ADR-04: Politica Soft-Dependency & Gestione Dipendenze Esterne
* **Decisione:** Mettere temporaneamente in pausa dipendenze da mod esterne (come *War Sails*) e focalizzarsi sulle 6 culture native di Calradia. I riferimenti a culture o truppe nell'XML sono controllati a runtime tramite `MBObjectManager.Instance.GetObject<T>()`.
* **Motivazione:** Se una sub-mod o un ordine fa riferimento a una cultura o a una truppa non installata, il sistema registra un warning nel log e disabilita graziosamente quell'ordine, evitando crash fatali del gioco all'avvio.

### ADR-05: Persistenza e Save Compatibility
* **Decisione:** Utilizzo di `CampaignBehaviorBase.SyncData` e serializzazione pulita basata su identificativi stringa (`string OrderId`, `Dictionary<Settlement, ChapterData>`).
* **Motivazione:** Garantisce che aggiungendo o rimuovendo sub-mod gli indici di salvataggio non si corrompano.

---

## 3. Tech Stack & Environment References

* **Ambiente di Sviluppo:** Visual Studio / VS Code con estensione Antigravity.
* **Template Mod:** BUTR / `blmodfx` (`Bannerlord.Module.Template`), dual-target `net472` e `net6`.
* **Assembly di Riferimento:** `TaleWorlds.CampaignSystem`, `TaleWorlds.Core`, `TaleWorlds.MountAndBlade`, `TaleWorlds.Library`, `TaleWorlds.Localization`.
* **Librerie di Supporto:** Bannerlord.ButterLib, Harmony, MCMv5 (in prospettiva Fase 4).
* **Codice Sorgente Decompilato di Riferimento:**
  * I file decompilati di tutte le DLL di gioco si trovano nella cartella:  
    `C:\code\M&B_Bannerlord_Decompiled` (in particolare la sottocartella `C:\code\M&B_Bannerlord_Decompiled\decompiled` contenente i moduli `CampaignSystem`, `CampaignSystem.ViewModelCollection`, `Core`, `MountAndBlade`, `Engine`, ecc.).
  * Da consultare direttamente come sorgente di verità per ispezionare classi native, firme di metodi, logiche di menu (`SettlementMenuOverlay`, `GameMenu`), `CampaignBehaviorBase`, `GameModel`, salvataggi e lifecycle del gioco.

---

## 4. Specifica Dati XML (`knighthood_orders.xml`)

Tutti i moduli possono definire ordini posizionando il file in `ModuleData/knighthood_orders.xml`.

### Schema di Riferimento

```xml
<?xml version="1.0" encoding="utf-8"?>
<KnighthoodOrders>

  <KnighthoodOrder id="order_steel_lily"
                   culture="Culture.vlandia"
                   name="{=ko_steel_lily_name}Order of the Steel Lily"
                   description="{=ko_steel_lily_desc}An ancient chivalric order devoted to valorous jousting, heavy cavalry charges, and fortified siege defense.">

    <!-- Requisiti per fondare un Capitolo nel Feudo -->
    <FoundingRequirements min_clan_tier="3"
                          min_settlement_security="40"
                          allow_settlement_types="Town,Castle"
                          gold_cost="40000"
                          influence_cost="150" />

    <!-- Modificatori passivi giornalieri applicati al Feudo ospitante -->
    <SettlementEffects security_bonus="1.5"
                       loyalty_bonus="0.5"
                       garrison_xp_bonus="30"
                       food_drain="2.0"
                       tax_penalty_percentage="0.10" />

    <!-- Configurazione delle Pattuglie di Mappa (Fase 3) -->
    <PatrolSettings party_template="order_steel_lily_patrol"
                    spawn_interval_days="7"
                    max_simultaneous_patrols="1" />

    <!-- Roster di Truppe e Regole di Conversione -->
    <Troops>
      <!-- Unità di punta nobiliare (Tier 7) -->
      <Troop id="steel_lily_knight"
             role="Knight"
             tier="7"
             name="{=sl_knight_name}Steel Lily Knight"
             base_troop="vlandian_banner_knight"
             conversion_gold_cost="750"
             conversion_influence_cost="5"
             training_days="3" />

      <!-- Unità di fanteria ausiliaria d'élite (Tier 6) -->
      <Troop id="steel_lily_bulwark"
             role="Bulwark"
             tier="6"
             name="{=sl_bulwark_name}Steel Lily Bulwark"
             base_troop="vlandian_sergeant"
             conversion_gold_cost="350"
             conversion_influence_cost="2"
             training_days="2" />
    </Troops>

  </KnighthoodOrder>

</KnighthoodOrders>
```

### Descrizione degli Elementi & Attributi

| Elemento | Attributo | Tipo | Descrizione |
| :--- | :--- | :--- | :--- |
| `KnighthoodOrder` | `id` | string (univoco) | Identificativo univoco dell'ordine. |
| | `culture` | string | ID della cultura richiesta (es. `Culture.vlandia`). |
| | `name` | string / loc | Nome visualizzato nei menu e notifiche. |
| | `description` | string / loc | Descrizione dell'ordine e della sua dottrina marziale. |
| `FoundingRequirements` | `min_clan_tier` | int | Tier minimo del clan del giocatore per fondare. |
| | `min_settlement_security` | float | Sicurezza minima richiesta nel feudo al momento della fondazione. |
| | `allow_settlement_types` | flag list | Tipi feudo ammessi (`Town`, `Castle`, o `Town,Castle`). |
| | `gold_cost` | int | Costo in Denari per fondare il capitolo. |
| | `influence_cost` | int | Costo in Influenza del clan per fondare il capitolo. |
| `SettlementEffects` | `security_bonus` | float | Bonus giornaliero alla sicurezza del feudo. |
| | `loyalty_bonus` | float | Modificatore giornaliero di lealtà. |
| | `garrison_xp_bonus` | int | Punti esperienza giornalieri conferiti alla guarnigione. |
| | `food_drain` | float | Cibo sottratto giornalmente per il mantenimento dell'ordine. |
| | `tax_penalty_percentage` | float (0.0 - 1.0)| Percentuale di tasse trattenuta per esenzioni e decime. |
| `PatrolSettings` | `party_template` | string | ID del party template nativo per le pattuglie. |
| | `spawn_interval_days` | int | Cadenza (in giorni) con cui si genera una nuova pattuglia se distrutta. |
| | `max_simultaneous_patrols`| int | Numero massimo di pattuglie attive per quel feudo. |
| `Troop` | `id` | string | ID del `NPCCharacter` definito nei file truppe. |
| | `role` | string | Ruolo concettuale (`Knight`, `Sergeant`, `Specialist`, `Bulwark`, ecc.). |
| | `tier` | int | Tier della truppa (tipicamente 6 o 7). |
| | `base_troop` | string | ID del `NPCCharacter` nativo consumato per la conversione. |
| | `conversion_gold_cost` | int | Denari richiesti per singolo soldato convertito. |
| | `conversion_influence_cost`| int | Influenza richiesta per singolo soldato convertito. |
| | `training_days` | int | Giorni necessari affinché il soldato completi l'addestramento. |

---

## 5. Ordini Canonici delle Culture Native

1. **Vlandia:** *L'Ordine del Giglio d'Acciaio (Order of the Steel Lily)*
   * **Focus:** Cavalleria pesante da giostra d'urto (`Knight`) e Fanteria d'élite da tenuta con lancia e pavese (`Bulwark`).
   * **Truppe Base:** `vlandian_banner_knight` e `vlandian_sergeant`.
2. **Impero:** *I Tagmata della Fenice (Tagma of the Phoenix)*
   * **Focus:** Cataphratti ibridi arco/lancia (`Knight`) e Balestrieri pesanti d'assedio con pavese (`Specialist`).
   * **Truppe Base:** `imperial_elite_cataphract` e `imperial_crossbowman`.
3. **Sturgia:** *La Confraternita del Gelo (The Frost Sworn)*
   * **Focus:** Fanteria d'élite d'assalto con asce a due mani e Huskarl dal muro di scudi impenetrabile.
   * **Truppe Base:** `sturgian_druzhinnik_champion` e `sturgian_veteran_warrior`.
4. **Battania:** *I Custodi del Bosco Sacro (Wardens of the Sacred Grove)*
   * **Focus:** Maestri d'arco a piedi letali nel corpo a corpo e Falcieri d'imboscata.
   * **Truppe Base:** `battanian_fian_champion` e `battanian_oathsworn`.
5. **Aserai:** *I Custodi della Fiamma del Deserto (Keepers of the Desert Flame)*
   * **Focus:** Cavalleria manovrata velocissima con giavellotti perforanti e Guardie d'élite del sultano.
   * **Truppe Base:** `aserai_vanguard_faris` e `aserai_veteran_infantry`.
6. **Khuzait:** *I Cento Artigli di Urkhun (The Claws of Urkhun)*
   * **Focus:** Arcieri a cavallo corazzati pesanti e Lancieri da carica della steppa.
   * **Truppe Base:** `khuzait_khan_guard` e `khuzait_heavy_lancer`.

---

## 6. Meccaniche di Gameplay nel Dettaglio

### A. Fondazione del Capitolo
* Nel menu principale del feudo (città o castello posseduto dal clan del giocatore) compare l'opzione:  
  `"Knighthood Order: Establish a Chapter"`.
* Il menu verifica requisiti (Cultura compatibile, Clan Tier, Denars, Influenza, Security).
* È consentito **un solo capitolo per feudo**.
* Una volta fondato, il menu del feudo commuta su `"Knighthood Order: [Nome Capitolo]"`, offrendo le opzioni di gestione.

### B. Conversione Truppe & Addestramento (Anti-Spam)
* Il giocatore può consegnare al Capitolo un contingente di truppe base (fino a un limite configurabile).
* Vengono scalati oro e influenza.
* Le truppe entrano in uno stato di **Addestramento** (`TrainingQueue` associata al feudo).
* Ogni giorno (`DailyTickTown`), il feudo avanza l'addestramento. Completato il tempo (`training_days`), le unità diventano cavalieri/veterani dell'ordine e vengono trasferite nella **Guarnigione del feudo**, con apposita notifica di campagna al giocatore.

### C. Pattuglie dell'Ordine (Fase 3)
* I capitoli con sufficiente prosperità e sicurezza rilasciano periodicamente una pattuglia (`MobileParty`) guidata da un cavaliere veterano.
* Le pattuglie usano una specifica AI (`KnighthoodPatrolPartyComponent`) che orbita attorno al feudo e ai villaggi legati, ingaggiando banditi e predoni ostili.

---

## 7. Idee Future & Backlog di Espansione

* **Sub-Mod War Sails:** Ripristinare la cultura *Nord* e l'ordine marittimo *I Predatori delle Maree (Raiders of the Salt Tide)* tramite file XML opzionale distribuibile a parte.
* **Ordine Personalizzato del Giocatore (CKO alla Pendor):** A clan tier 5/6 e possedendo un regno o capitale, possibilità di fondare un ordine su misura e forgiare/scegliere gli equipaggiamenti dei cavalieri.
* **Reliquie & Donazioni:** Possibilità di donare armi leggendarie o stendardi al capitolo per conferire bonus di morale all'esercito.
* **Rivalità tra Ordini & Missioni:** Conflitti d'onore e missioni di prestigio (cacciare un'armata rivale, proteggere una carovana sacra).
* **Integrazione MCMv5:** Menu impostazioni di gioco per calibrare costi, bonus e frequenza di spawn delle pattuglie a discrezione del giocatore.

---

## 8. Roadmap di Sviluppo

```
[Fase 1: Fondamenta XML & Menu Feudo]  <== OBIETTIVO ATTUALE
   ├── Parsing dati knighthood_orders.xml (KnighthoodOrderManager)
   ├── Modello dati C# (KnighthoodOrder, OrderTroop, ChapterData)
   ├── Salvataggio stato feudi (SyncData in KnighthoodOrderCampaignBehavior)
   ├── Menu feudo (Verifica requisiti, costo fondazione, stato capitolo)
   └── Definizione primo ordine XML & truppe native (Steel Lily - Vlandia)

[Fase 2: Conversione & Coda di Addestramento]
   ├── Menu di donazione truppe base dal party del giocatore
   ├── Calcolo costi (oro + influenza) e validazione
   ├── Avanzamento giornaliero addestramento (DailyTickTown)
   └── Consegna truppe finite nella guarnigione con log/notifica

[Fase 3: Pattuglie dell'Ordine su Mappa]
   ├── PartyTemplate XML per le pattuglie
   ├── Spawn dinamico gestito dal capitolo
   └── Logica AI difensiva attorno al feudo e villaggi

[Fase 4: Completamento Culture & MCM]
   ├── Roster XML completi per tutte le 6 fazioni native
   ├── Pannello MCM per configurazione globale
   └── Rifinitura bilanciamento economico e militare
```