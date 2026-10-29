# Piano di correzione e consolidamento

Stato: proposta del 13/10/2026. Basato sulla validazione del codice, di
PROJECT_SPEC.md, del contesto migrato e dei due allegati Antigravity.
Le caselle delle milestone precedenti non costituiscono prove di completamento.
Questo piano non autorizza automaticamente ulteriori implementazioni.

Aggiornamento del 14/10/2026: la sequenza attuale è nella
[roadmap delle milestone](FEATURE_MILESTONES.md). Per adesione, relazione,
riconciliazione, dieci ranghi, Favore e privilegi consultare il
[piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md).
Le decisioni successive superano le proposte storiche in conflitto; i difetti
qui elencati vanno ricontrollati sul codice corrente prima di implementarli.

Aggiornamento di design del 13/10/2026: consultare il
[piano dei capitoli autonomi](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md).
Le decisioni confermate in quel documento superano le prescrizioni qui in
conflitto: conversione abbandonata, nuova costruzione nativa, limiti clan,
effetti, produzione MCM e rivalità limitata alle compagnie erranti. Le parti
restanti conservano lo stato di proposta, comprese le regole quest/Favore.
Per la rappresentazione delle fazioni erranti e la successione del Gran Maestro
vale inoltre il [piano organizzazioni](ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md):
nuove campagne, un clan per ordine, nessun capitano nei party, senza migrazione
dei precedenti clan erranti.

## Punto di partenza verificato

- Commit `ae35050`: caricamento Rival corretto, `id` canonico, alias `order_id`,
  diagnostica dei riferimenti dopo l'auto-discovery. Vedi [decisione XML](XML_RIVALRIES.md).
- Test del loader: 30/30 Rival con NavalDLC, 26 senza DLC; fixture di errori e alias.
- Build di verifica: BUTR 1.1.0.124, net472, C# 10, 0 errori e 0 warning, senza deploy.
- Campagna, AI, save/load e compatibilità con altre mod non ancora collaudati.

## Sequenza proposta

| Fase | Priorità | Problema e risultato atteso | Criterio di completamento |
| --- | --- | --- | --- |
| 1. Fondazione affidabile | P0 | Il menu permette ordini erranti ma il registro degli edifici li rifiuta. Creare capitolo e edificio come un'unica operazione coerente, senza addebitare risorse se fallisce. | Un errante idoneo passa da carta a tier 1; un errore non consuma risorse né lascia tier 0 orfani; nessun feudo ha due capitoli. |
| 2. Quest e anti-farming | P0 | Cooldown aggirabile, offerte inaccessibili, bacheca condivisa per ordine, premio torneo duplicabile. | Accettazione rifiutata durante cooldown anche per offerte precedenti; almeno un incarico accessibile quando esistono candidati validi; una vittoria non assegna doppio premio dello stesso ordine. |
| 3. Contratto XML | P1 | Attributi distribuiti divergono dal parser; impostazioni e costi dichiarati non sempre hanno consumatori. | Inventario attributo → parser → consumatore; alias documentati e testati; nessun attributo dichiarato operativo è ignorato silenziosamente. |
| 4. Conversione truppe — superata | Fuori perimetro | Conversione abbandonata per compatibilità, decisione D-01 della specifica. | Non implementare il percorso; eventuale pulizia dei residui richiede verifica degli utilizzi e dei salvataggi. |
| 5. Autonomia e rivalità AI | P1, VALIDATE prima di coding | Caricare una rivalità non rende due clan dello stesso regno ostili. | Evidenza delle regole native e prove con coppie nello stesso regno, regni in pace e regni in guerra; scelta esplicita del modello di ostilità prima dell'implementazione. |
| 6. Persistenza e compatibilità | Trasversale, chiusura P1 | Edifici dinamici, ID di ordini, offerte e party attraversano load e modifiche ai moduli. | Matrice new game/save/load e modulo opzionale assente completata; migrazioni idempotenti; nessun premio, spawn o inizializzazione duplicato. |

## Fase 1 — capitoli e risorse

Punti di intervento: `KnighthoodBuildingManager.RegisterBuildingTypeForOrder`,
`AddChapterBuildingToSettlement`, `GrantCharter`, `FoundChapter`,
`InitializeStartingKingdomChapters`, `ProcessChapterUnderConstruction` e
`OnBuildingLevelChanged` in `KnighthoodOrderCampaignBehavior`.

Verificare prima il significato dei flag `IsLandless` e `CanFoundChapter`:
il piano Antigravity dichiara la fondazione degli erranti, ma questa intenzione
non è rispettata dal registro edifici. Applicare una regola comune a menu,
fondazione iniziale e valutazione IA; non rimuovere indiscriminatamente tutti i gate.
Controllare anche l'idempotenza dell'inaugurazione fra evento nativo e avanzamento
manuale, per evitare premi ripetuti. Migrare eventuali capitoli già orfani soltanto
dopo aver definito come distinguere stati recuperabili da ordini rimossi.

## Fase 2 — quest

Punti di intervento: `RefreshChapterQuestBoard`, `GenerateReplacementQuestSlot`,
`AcceptBoardQuest`, `CreateQuestDataForType`, entrambi gli handler
`OnTournamentFinished` e `KnighthoodOrderQuest.CompleteOrderQuestSuccess`.

1. Controllare cooldown, scadenza e validità del bersaglio all'accettazione.
2. Evitare che i fallback reintroducano tipi in cooldown; consentire meno offerte
   se non esistono candidati validi. Verificare la politica sui tipi già attivi.
3. Selezionare tornei escludendo tutti i capitoli dello stesso ordine e impedire
   il cumulo esplicitamente, considerando l'ordine di dispatch degli eventi.
4. Gestire covi non più infestati, tornei cessati e bersagli rimossi senza creare
   incarichi impossibili. Nessuna penalità al giocatore per offerte già invalide.
5. Allineare la ricompensa mostrata a quella effettivamente ottenibile.

Decisioni ancora proposte: bacheca locale per capitolo o condivisa per ordine;
rimpiazzo immediato o rinnovo settimanale; 2 oppure 3 offerte ai ranghi bassi;
cooldown torneo di 7 oppure 14 giorni; riduzione del Favore per tutti gli incarichi
di rango inferiore o soltanto quelli Outsider. I due allegati divergono: scegliere
esplicitamente e registrare le regole prima di modificare persistenza o bilanciamento.

Le cinque nuove famiglie di quest proposte ma assenti restano backlog: prima
consolidare le sette esistenti.

## Fase 3 — dati e configurazione

Controllare almeno `garrison_xp_daily`/`garrison_xp_bonus`,
`template_id`/`party_template`, `ChapterTiers/Tier cost`/`gold_cost`,
`upgrade_time_days`/`training_days` e gli attributi delle truppe non consumati.
Separare parametri gestiti dall'edificio nativo da parametri della mod: non
aggiungere un secondo addebito di costi o effetti già gestiti dal gioco.

Valutare i moltiplicatori MCM di conversione ed effetti, attualmente senza uso:
collegarli al percorso corretto oppure dichiararli non operativi, senza alterare
il bilanciamento incidentalmente. Validare culture, NPC e item nel lifecycle
corretto; segnalare soft dependency assenti. Definire collisioni di ID tra sub-mod.

Progressione verso roster 1..N: sostituire gradualmente le assunzioni
`Troops[0]`/`Troops[1]` con ruoli o capacità documentati. Rendere configurabili
dimensioni/composizione pattuglia e abilità speciali soltanto dopo aver definito
il contratto dati; evitare un refactor unico di tutto il framework.

## Fase 4 — addestramento

Fase superata dalla decisione D-01: la conversione di truppe è stata abbandonata.
Non implementare menu o avvio dei batch. Il reclutamento previsto passa dal
capitolo e dalla produzione settimanale in guarnigione, secondo il nuovo piano.
Prima di rimuovere resolver, impostazioni o classi persistenti, verificare
utilizzi residui e compatibilità save; nessuna cancellazione automatica dei dati.

## Fase 5 — rivalità e penalità

Consultare in sola lettura `CustomPartyComponent`, `MobilePartyAi`,
`AiEngagePartyBehavior` e le regole di incontro della versione verificata.
Provare separatamente ingaggio banditi, nemici del regno e ordini rivali.
Un warning o uno score AI non è una prova di battaglia effettiva.

`penalty` resta senza effetti. Proposta dell'utente: perdita di Favore/reputazione
per azioni contro l'ordine. Da decidere: ordine destinatario, Favore o relazione,
evento scatenante, valore e cumulo con le penalità già esistenti. Non provocare
guerre fra regni come conseguenza implicita di una rivalità cavalleresca.

## Verifiche e consegna per ogni fase

- Diff piccolo nel checkout principale della mod basato sullo stato corrente;
  worktree solo su richiesta esplicita. Nessuna modifica
  ai decompilati, aggiornamento indiscriminato dipendenze o retarget della mod.
- Test mirati alle regole modificate e build con `-p:ModuleId=`.
- Per lifecycle/AI/save-load: deploy separatamente autorizzato, campagna di test,
  salvataggi dedicati, mai sovrascrivere quelli principali.
- Misurare scansioni orarie/giornaliere su campagne con molti capitoli prima di
  ottimizzare; il resolver BFS ha già una cache.
- Aggiornare specifica, decisioni e note pertinenti distinguendo implementato,
  verificato staticamente e collaudato in gioco. Non dichiarare compatibilità
  universale sulla base delle sole patch Harmony.

Raccomandazione storica del 13/10/2026: fase 1, fondazione affidabile degli erranti
e protezione delle risorse. Per il prossimo intervento attuale usare la roadmap
del 14/10 e lo stato effettivo del codice; questa raccomandazione non attesta
che tutti i difetti iniziali siano ancora presenti.
