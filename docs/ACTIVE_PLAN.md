# Piano attivo — Riscrittura testi BKO (batch 2–5)

> Origine: EXPLORE/REFINE/VALIDATE del filone "testi meno macchinosi", batch pilota
> (menu/UI) già implementato e collaudato in gioco. Carta di tono approvata:
> fatti intoccabili; flavour nei dialoghi, fatti in UI; max 1 termine "alto" per
> stringa di dialogo, zero in UI/notifiche; niente esclamazioni in notifiche e
> quest log; niente formule di chiusura; niente tutorial mascherati; plurali
> reali; etichette menu corte; nomi oggetto corti con suffisso minimo solo in
> caso di collisione; "voi" uniforme nei parlanti BKO; prefisso
> `[Ordini Cavallereschi]` / `[Knighthood Orders]` mantenuto.
>
> Vincoli: ID stringa invariati; placeholder `{VAR}` preservati 1:1 per ogni
> stringa; EN e IT dicono gli stessi fatti; nessuna modifica di logica.

## 1. Obiettivo e Perimetro

**Obiettivo:** completare la riscrittura EN+IT dei testi della mod secondo la
carta di tono, coprendo dialoghi/lore, quest, nomi di ordini/truppe/oggetti e
impostazioni MCM, incluse le stringhe mancanti scoperte in VALIDATE.

**Fa:**
- Batch 2 — dialoghi e lore (Precettore, Gran Maestro, pattuglie, investiture).
- Batch 3 — quest (titoli, descrizioni, log diario, notifiche).
- Batch 4 — nomi ordini, truppe, oggetti e parti di forgiatura (nomi corti).
- Batch 5 — impostazioni MCM (47 id attualmente senza traduzione IT).
- Aggiunta delle stringhe mancanti in IT: `bko_gm_generic`,
  `bko_outlaw_quest_name`; normalizzazione dei prefissi EN residui in file IT
  (`bko_msg_battle_helped_order`, `bko_gm_reconcile_msg_success`).

**NON fa:**
- Nessuna modifica di logica C#, XML di gameplay, Harmony, SyncData.
- Nessuna modifica agli id stringa, agli id oggetto/truppa né allo schema XML.
- Non tocca i titoli EN hardcoded nel percorso cheat `ForceStartQuest`
  (`Behaviors/KnighthoodOrderCampaignBehavior.cs:1373–1399`, raggiunto solo da
  `Commands/KnighthoodOrderCheats.cs:563`) — escluso per decisione dell'utente.
- Non tocca gli id vanilla riusati (es. `{=uJro3Bua}` in `OrderRecruitmentVM`).
- Non riscrive i testi congelati nei salvataggi esistenti: titoli/descrizioni
  delle quest in corso sono stringhe risolte persistite
  (`KnighthoodOrderQuest._customTitle/_customDescription`); la riscrittura non
  è retroattiva (accettato dall'utente).
- Nessun deploy nel gioco: build con `-p:ModuleId=`.

## 2. File coinvolti

### Batch 2 — Dialoghi e lore
- `_Module/ModuleData/Languages/IT/bko_dialogs_and_lore_it.xml` (127 stringhe; riscrittura)
- `Behaviors/KnighthoodOrderCampaignBehavior.cs` (default EN dei 127 id; unici punti di iniezione)

### Batch 3 — Quest
- `_Module/ModuleData/Languages/IT/bko_quests_it.xml` (50 stringhe; riscrittura)
- `Behaviors/KnighthoodOrderCampaignBehavior.cs` (21 default EN)
- `Quests/KnighthoodOrderQuest.cs` (28 default EN)
- `Behaviors/LocalOutlawPartyComponent.cs` (verifica mapping `bko_outlaw_quest_name` vs orfano `bko_outlaw_quest_party`)

### Batch 4 — Nomi ordini, truppe, oggetti
- `_Module/ModuleData/Languages/IT/bko_orders_troops_items_it.xml` (420 stringhe; riscrittura)
- `_Module/ModuleData/knighthood_orders.xml` (42 attributi `name="{=id}..."` EN)
- `_Module/ModuleData/spnpccharacters.xml` (42 attributi EN)
- `_Module/ModuleData/bko_items.xml` (283 attributi EN)
- `_Module/ModuleData/bko_crafting_pieces.xml` (35 attributi EN)
- `Behaviors/KnighthoodOrderCampaignBehavior.cs` (12 default EN residui, es. nomi GM)

### Batch 5 — MCM
- `Settings/KnighthoodOrderSettings.cs` (47 default EN negli attributi `{=mcm_*}`)
- `_Module/ModuleData/Languages/IT/bko_orders_troops_items_it.xml` (sostituzione del blocco MCM: rimozione dei 18 id orfani vecchio naming, aggiunta dei 47 id attuali)

## 3. Dettaglio modifiche per step

Nessuna firma di metodo cambia: si modificano solo argomenti stringa di
`BkoText.S/T(...)`, `new TextObject("{=id}...")`, attributi `SettingProperty*`
e attributi `name="{=id}..."` XML. Nessun SyncData coinvolto.

### Batch 2 — Dialoghi e lore
1. Snapshot placeholder per id dal file IT corrente.
2. Riscrittura IT di `bko_dialogs_and_lore_it.xml`:
   - Investiture (`bko_investiture_speech_*`): ridurre iper-solenza, 1 termine
     alto per stringa, niente doppie esclamazioni; conservare i fatti
     (sblocco armeria al rango 4, pattuglie al rango 8, titolo Alto Paladino al 10).
   - Dialoghi Precettore/GM: tono parlato sobrio; `bko_dialog_tasks_resp` non
     deve elencare meccaniche con trattini (rimandare i numeri a tooltip/UI).
   - Pattuglie/erranti: battute corte da soldato in servizio.
   - Normalizzare prefissi `[Knighthood Orders]` → `[Ordini Cavallereschi]` in
     `bko_msg_battle_helped_order` e `bko_gm_reconcile_msg_success`.
   - Aggiungere `bko_gm_generic` (usato a
     `KnighthoodOrderCampaignBehavior.cs:1170`, oggi fallback EN).
3. Riscrittura dei default EN corrispondenti in
   `KnighthoodOrderCampaignBehavior.cs` (tutti i 127 id sono in questo file).
4. Verifica: XML valido; insiemi placeholder identici prima/dopo; placeholder
   EN ≡ IT per ogni id; build.
5. Collaudo rapido in gioco: udienza Precettore, un dialogo GM, un'investitura.

### Batch 3 — Quest
1. Snapshot placeholder.
2. Riscrittura IT di `bko_quests_it.xml`: titoli asciutti, descrizioni con i
   fatti (ore di marcia, limiti 14 giorni, quantità 6 pezzi / 5 destrieri) senza
   prosa; log diario informativi; notifiche senza esclamazioni.
3. Default EN in `KnighthoodOrderCampaignBehavior.cs` (21) e
   `KnighthoodOrderQuest.cs` (28).
4. Risolvere il mapping `bko_outlaw_quest_party` (orfano IT) vs
   `bko_outlaw_quest_name` (usato in `LocalOutlawPartyComponent.cs:21`):
   aggiungere la traduzione per `bko_outlaw_quest_name`; rimuovere o riallineare
   l'orfano solo dopo verifica di non-uso (attenzione agli id dinamici).
5. Verifica + build come batch 2.

### Batch 4 — Nomi ordini, truppe, oggetti
1. Snapshot placeholder (attesi pochi placeholder; attenzione a quelli reali).
2. Riscrittura IT di `bko_orders_troops_items_it.xml` (parte nomi/descrizioni;
   il blocco MCM resta al batch 5):
   - Descrizioni ordini (`ko_*_desc`): una frase di identità tattica, meno
     aggettivi; i fatti di roster non cambiano.
   - Nomi oggetto: schema `{Tipo breve} {di/del Simbolo}`
     (es. "Picca del Giglio d'Acciaio"); eliminare "da Scudiero/da Cavaliere"
     di default; suffisso minimo solo in caso di collisione fra pezzi dei due
     set (es. "(Scudiero)" / "(Cavaliere)").
3. Riscrittura EN speculare negli attributi `name="{=id}..."` di
   `knighthood_orders.xml`, `spnpccharacters.xml`, `bko_items.xml`,
   `bko_crafting_pieces.xml` (schema "Steel Lily Pike", collisione →
   "Steel Lily Sword (Squire)").
4. Verifica univocità: script che elenca i nomi IT (ed EN) risultanti e
   segnala duplicati fra oggetti distinti; ogni duplicato va risolto con il
   suffisso minimo, non con nomi lunghi.
5. Verifica + build; controllo in gioco di inventario/armeria.

### Batch 5 — MCM
1. Elencare i 47 id `mcm_*` usati in `Settings/KnighthoodOrderSettings.cs`
   (naming `*_name` / `*_hint`, `mcm_group_*`).
2. Sostituire il blocco MCM nel file IT: rimuovere i 18 id orfani
   (`mcm_mod_name`, `mcm_grp_*`, `mcm_founding_mult`, ...) e aggiungere le
   traduzioni dei 47 id attuali.
3. Rivedere i default EN negli attributi di `KnighthoodOrderSettings.cs`
   (descrizioni sobrie, niente maiuscole decorative).
4. Verifica: nessun id `mcm_*` usato senza traduzione IT; zero orfani; build.

## 4. Rischi e Compatibilità

- **Salvataggi:** sicuri. Gli id non cambiano; nessun dato persistito toccato.
  Eccezione nota e accettata: titoli/descrizioni delle quest già attive restano
  nel testo originale fino a completamento (stringhe risolte in
  `_customTitle/_customDescription`).
- **Placeholder:** il rischio principale è perdere/aggiungere un `{VAR}`; la
  verifica automatica per id (prima/dopo e EN≡IT) è obbligatoria a ogni batch.
  Il batch pilota ha già intercettato un caso reale (`bko_village_relief_entry`
  con placeholder non valorizzato nel call site): prima di introdurre un
  placeholder in una stringa che non lo aveva, verificare il call site.
- **Id dinamici:** `bko_turnin_menu_{0..2}` e variabili `MBTextManager`
  (`BKO_*`) sono costruiti a runtime: non segnalarli come orfani, non
  rinominarli.
- **Compatibilità mod:** nulla di strutturale; i file di lingua BKO valgono
  solo per il modulo BKO. Cambiare i default EN inline non influisce su altre
  mod.
- **MCM:** la sostituzione del blocco cambia solo testi mostrati; gli id
  impostazioni (persistenza MCM) restano invariati.
- **Rischio tono:** ogni batch va revisionato dall'utente prima di procedere al
  successivo; la carta di tono si emenda solo su richiesta esplicita.

## 5. Checklist di esecuzione

- [x] **Step 1 — Batch 2 dialoghi/lore:** snapshot → IT → EN
  (`KnighthoodOrderCampaignBehavior.cs`) → verifiche placeholder → build →
  revisione utente.
- [x] **Step 2 — Batch 3 quest:** snapshot → IT → EN (behavior + quest) →
  mapping `bko_outlaw_quest_name` → verifiche → build → revisione utente.
- [x] **Step 3 — Batch 4 nomi:** snapshot → IT → EN nei 4 ModuleData XML →
  verifica univocità nomi → verifiche placeholder → build → revisione utente.
- [x] **Step 4 — Batch 5 MCM:** blocco IT sostituito (47 id) + default EN
  settings → verifica copertura/orfani → build → revisione utente.
- [ ] **Step 5 — Collaudo finale in gioco (IT):** Sala Capitolare, armeria,
  dialogo GM, bacheca quest, MCM; raccolta refusi residui.
- [x] **Step 6 — Registrazione:** aggiornata la sezione decisioni di
  `PROJECT_SPEC.md` con l'esito del filone testi (decisione D-10, sotto-decisioni
  D-Testi-1..5 ed esclusioni note: cheat `ForceStartQuest`, retroattività salvataggi).
- [x] **Bugfix Bacheca Incarichi (Accettazione Quest):**
  - Causa 1: `AcceptBoardQuest` restituiva `false` ed eliminava l'offerta se `offer.RewardRankPoints <= 0` (accadeva sempre per offerte serializzate prima dell'aggiunta dei punti rango o con 0 punti). Risolto: self-healing in lettura bacheca e accettazione con `GetDefaultRankPointsForType(offer.QuestType)`.
  - Causa 2: `AcceptBoardQuest` falliva silenziosamente se `offer.SettlementId != settlement.StringId` (le offerte sono memorizzate per ordine, condivise tra capitoli dello stesso ordine). Risolto: sincronizzazione trasparente dell'ID insediamento al momento dell'accettazione.
  - Causa 3: Pre-check e target invalidati (es. covo distrutto o villaggio mancante) causavano return silente invece di autorigenerare un bersaglio valido. Risolto: fallback dinamico su bersagli validi regionali.
  - Causa 4: Disconnessione dialogica tra la linea giocatore `bko_inspect_accept` e la risposta del Precettore: la conseguenza ignorava il ritorno booleano e passava incondizionatamente a `bko_preceptor_accepted_resp` ("Bene. Tornate a riferire..."). Risolto: branching dialogico con spiegazione esplicita del rifiuto (`bko_preceptor_accept_failed_resp`), notifica a schermo con motivo esatto, blocco preventivo dell'opzione (`clickableDelegate`) in caso di cooldown, e logging diagnostico `quest_accept_failed` e `quest_accepted`.

Ogni step termina con la build `dotnet build
.\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug
-p:ModuleId=` verde; le modifiche sono solo testuali, quindi la compilabilità è
preservata a ogni step purché le stringhe C# restino letterali validi.
