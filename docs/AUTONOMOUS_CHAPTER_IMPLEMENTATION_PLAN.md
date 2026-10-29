# Piano di implementazione — capitoli e pattuglie autonome

Data: 13/10/2026. Stato: piano documentale, non implementazione autorizzata.
Base esaminata: `main`, commit `718e83d`, con PROJECT_SPEC.md già modificato.
Le modifiche locali preesistenti vanno preservate nella futura implementazione.

Aggiornamento successivo: il codice è avanzato nell'altra chat fino a `8283cbe`.
Questa base iniziale resta una fotografia, non una prova di completamento.
Per fazioni erranti, leader, successione e test consultare il
[piano organizzazioni](ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md): un clan per
ordine con GM istituzionale, party senza capitani e nuove campagne senza
migrazione dei vecchi clan erranti. Le ipotesi precedenti in conflitto sono superate.

Aggiornamento del 14/10/2026: consultare la
[roadmap delle milestone](FEATURE_MILESTONES.md) per il collaudo della base
ora presente nel codice e il [piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md)
per adesione, fondazione a relazione 0, ranghi, Favore e requisizioni. Le nuove
regole personali non cambiano i cap della guarnigione né l'autonomia delle sedi.

## 1. Scopo e autorità

Realizzare il funzionamento autonomo discusso nella chat di game design prima
di estendere le interazioni del giocatore. La creazione di questo piano non
autorizza modifiche a C#, XML distribuiti, gioco o salvataggi.

Riferimenti: [specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md),
[contesto storico](CONTEXT.md), [consolidamento precedente](DEVELOPMENT_PLAN.md).
Questo piano supera le prescrizioni precedenti in conflitto con le decisioni
seguenti, in particolare l'implementazione della conversione e della rivalità
indiscriminata fra tutti i party dell'ordine. Le correzioni quest/Favore restano
un percorso separato, ora definito dal piano interazioni del 14/10; questo piano
di autonomia non viene esteso automaticamente alla progressione personale.

## 2. Decisioni confermate

### Fondazione e sviluppo

- Un capitolo per insediamento; carta a pagamento in denaro e influenza.
- Limite di nuove carte per clan: tier 0–2 = 0; tier 3 = 1; tier 4 = 2;
  tier 5–6 = 3. Stessa regola per giocatore e IA.
- Conteggio dei capitoli attualmente posseduti, inclusi cantieri autorizzati e
  sedi acquisite. Le sedi acquisite possono essere mantenute oltre il limite,
  ma impediscono nuove carte finché il conteggio non scende sotto la soglia.
- Perdita del feudo: la sua sede esce dal conteggio del precedente proprietario.
- Costruzione e upgrade usano esclusivamente il motore nativo: produzione,
  lealtà, coda e assedi. Superare l'avanzamento aggiuntivo di 40–60 punti/giorno.
- Carta IA: progetto tier 1 in testa alla coda, preservando ordine relativo e
  avanzamento degli altri progetti. Non significa completamento garantito.
- Upgrade IA tier 2/3: selezione casuale nativa. La precedente idea di una
  valutazione strategica dedicata agli upgrade è superata.
- Giocatore: priorità della costruzione gestita dal menu nativo.
- Tier 0 senza effetti, produzione o pattuglia; attivazione al completamento.

### Effetti e reclutamento

- Nessun bonus diretto a lealtà o prosperità. Il beneficio economico desiderato
  deriva dalle azioni di protezione; la sua efficacia va misurata in campagna.
- Sicurezza: +0,5 / +1 / +1,5 al giorno ai tier 1/2/3.
- Mantenimento da bilanciare in gioco. Partire dai costi esistenti, registrando
  consumi e penalità effettivi; nessun aumento automatico deciso in questa chat.
- Conversione di truppe native abbandonata. Reclutamento dal capitolo separato
  dalla produzione settimanale nella guarnigione.
- Produzione e massimali globali, configurabili direttamente in MCM per tier,
  uguali per tutti gli ordini; non introdurre valori per ordine negli XML.
- Conteggio separato delle due truppe in guarnigione; prelievi/perdite liberano
  posti. I massimali limitano la riserva, non il totale posseduto dal clan.

| Tier | Bulwark/settimana | Cavalieri/settimana | Cap Bulwark | Cap cavalieri prodotti |
| --- | ---: | ---: | ---: | ---: |
| 1 | 2 | 0 | 15 | Non applicabile: produzione disabilitata |
| 2 | 2 | 1 | 22 | 15 |
| 3 | 3 | 2 | 30 | 20 |

Questi numeri sono default di partenza confermati per il collaudo, non valori
già validati nel bilanciamento. Il tier 1 non deve iniziare a produrre cavalieri
per effetto di un'impostazione generica.

### Pattuglia territoriale

- Una pattuglia per capitolo di tier 3, con forza configurabile globalmente MCM.
- Protezione del feudo e dei villaggi legati; attacco diretto a razziatori
  affrontabili, aiuto agli alleati contro razziatori più forti se sostenibile.
- Valutare forza effettiva e condizioni, non soltanto numero di soldati.
- Nessun adattamento automatico alle impostazioni Sandbox dei banditi.
- Rientro per viveri, prigionieri e perdite. Scarico nelle segrete della sede.
- Viveri come dotazione astratta del capitolo compresa nel mantenimento, senza
  prelevare scorte del feudo; rifornimento soltanto raggiungendo la sede.
- Recupero delle perdite con capacità propria, senza sottrarre truppe alla
  guarnigione; rimpiazzi solo alla sede, percentuali sulla dimensione nominale.
- Conservare resti frazionari, guarigione nativa dei feriti e composizione
  prevista. I feriti non sono perdite da sostituire con nuovi uomini.
- Pattuglia in recupero ancora conteggiata come unica pattuglia attiva.
- Assedio: niente nuove uscite, rifornimenti o rimpiazzi dalla sede. La pattuglia
  fuori può operare; il rientro non deve forzare l'accesso a una sede assediata.
- Distruzione: attesa prima di ricostituire un nuovo contingente.

| Parametro | Default iniziale da collaudare |
| --- | --- |
| Dimensione | 45: 30 Bulwark + 15 cavalieri |
| Rientro per indebolimento | Forza operativa sotto il 60% del nominale |
| Ripartenza dopo recupero | Forza operativa almeno all'80% del nominale |
| Rimpiazzi | 5% del nominale al giorno, con accumulo delle frazioni |
| Ricostituzione dopo distruzione | 21 giorni |
| Visita ordinaria alla sede | Indicativamente ogni 7 giorni; rientro anticipato per necessità |

Il modello è confermato; dimensione, soglie, intervallo e tempi sono ipotesi
iniziali di bilanciamento modificabili MCM. Con nominale 45, rientro sotto 27
combattenti, ripartenza da 36, 2,25 rimpiazzi medi/giorno.

### Cambio proprietario e perdita della sede

- Capitolo mantenuto al tier 3: stessa pattuglia passa al nuovo proprietario,
  preservando identità, roster, feriti, prigionieri e provviste.
- Distruzione, espulsione o degrado sotto tier 3: trasformare la pattuglia
  sopravvissuta in compagnia errante; non generare una copia completa.
- Nessun passaggio automatico a disertori: l'esito concordato è errante.
- Erranti neutrali verso i regni, ostili a banditi/disertori e alle sole
  compagnie erranti degli ordini rivali. Rivalità errante ↔ errante.
- Erranti trasformati seguono le logiche degli erranti: sostentamento astratto,
  guarigione dei feriti, nessun rimpiazzo delle perdite definitive.
- Il sostentamento attuale degli erranti è fornito dalla mod, non garantito
  automaticamente dal gioco per qualsiasi party personalizzato.

## 3. Differenze dal codice osservato

| Area | Situazione attuale da correggere/verificare |
| --- | --- |
| Limite clan | Valutazione IA tenta un limite di una sede usando il clan del Precettore; serve conteggio dal proprietario attuale del feudo e controllo comune alle carte. |
| Costruzione | Carta inserita in coda; `ProcessChapterUnderConstruction` aggiunge progresso fuori dal ciclo nativo. Il cantiere parte con 50 punti assegnati dalla mod. |
| Effetti | Sicurezza XML per ordine e moltiplicatori 1/1,5/2; lealtà e prosperità dirette. |
| Reclutamento | Massimali C# 15/22/30 e 10/15/20; produzione 2 Bulwark e 1 cavaliere dal tier 2, senza incremento al tier 3. |
| Pattuglia | 14 Bulwark + 7 cavalieri; rifornimento automatico a distanza; assenza del ciclo concordato di recupero alla sede. |
| Diplomazia | Erranti e pattuglie ereditano il clan ospitante; rivalità cerca anche pattuglie territoriali. Lo score AI non garantisce ostilità valida. |
| Esilio | `SpawnExiledKnightsCompany` genera 25 soldati nuovi, assegnati al clan del feudo; non converte la pattuglia superstite. |
| MCM/log | Impostazioni di conversione residue; nessun toggle dedicato di debug. `Debug.Print` presente, ma non costituisce un contratto di log facilmente recuperabile. |

## 4. Sequenza di implementazione proposta

### Fase A — Diagnostica prima delle modifiche comportamentali

Introdurre servizio di logging e opzione MCM; registrare stato attuale e motivi
del blocco edilizio senza alterare la costruzione. Punti: Settings,
KnighthoodOrderCampaignBehavior, KnighthoodBuildingManager e SubModule.

Criterio: un test distingue cantiere inizializzato, in attesa in coda, produzione
zero, assedio, progresso normale e contributo aggiuntivo. Nessuna diagnosi
dedotta dalla sola percentuale mostrata.

### Fase B — Carte, limiti e costruzione nativa

- Funzione comune di conteggio/ammissibilità per menu e IA, includendo cantieri.
- Validazione atomica di edificio, capitolo e costi: niente addebiti o orfani
  se la creazione fallisce; ricontrollare requisiti alla transazione.
- Verificare `IsLandless`/`CanFoundChapter`: la scelta di ammettere un ordine
  non deve divergere fra menu, registro edifici e fondazione iniziale.
- Mettere in testa solo il cantiere tier 1 avviato da carta IA.
- Dopo la diagnosi della fase A, eliminare il progresso aggiuntivo; mantenere
  osservazione/sincronizzazione di completamento e inaugurazione idempotente.
- Gli edifici esistenti a inizio campagna e le acquisizioni contano nel limite;
  non espellere automaticamente sedi preesistenti sopra soglia.

Punti: GrantCharter, FoundChapter, InitializeStartingKingdomChapters,
ProcessAiChapterEvaluation, ProcessChapterUnderConstruction,
OnBuildingLevelChanged e KnighthoodBuildingManager.

Criterio: limite corretto per tier e proprietà; coda e progressi preservati;
con lealtà bloccante o assedio il capitolo non avanza; niente premi duplicati.

### Fase C — Effetti e produzione globale MCM

- Effetti di sicurezza espliciti 0,5/1/1,5: i moltiplicatori attuali non
  rappresentano questa progressione. Rimuovere effetti diretti di lealtà e
  prosperità anche dalla registrazione degli edifici già presenti/load.
- Esporre quantità e massimali per tier in MCM; produrre solo posti mancanti.
- Default della tabella; evitare produzione duplicata a save/load o più tick
  dello stesso giorno settimanale. Usare il calendario nativo coerentemente.
- Riduzione MCM del cap non elimina soldati già presenti: ferma nuove aggiunte.
- Rendere esplicito quando i cambi di impostazioni diventano effettivi. Per i
  BuildingType già registrati verificare aggiornamento sicuro o richiesta di
  reload/restart; non promettere applicazione immediata senza un consumatore.
- Parametri di reclutamento/pattuglia globali MCM; identità/roster restano XML.
- Impostazioni di conversione: non collegarle a nuove funzioni; pulizia mirata
  solo dopo verifica utilizzi, conservando definizioni save necessarie.

Punti: Settings, RegisterBuildingTypeForOrder,
ProcessPassiveGarrisonReplenishment, GetMaxKnightsForTier/GetMaxBulwarksForTier.

Criterio: effetti mostrati e applicati coerenti; nessun doppio addebito/effetto;
test quantità, categorie indipendenti, prelievi e impostazioni cambiate.

### Fase D — Stati persistenti e logistica della pattuglia

Progettare stati di servizio, soccorso, rientro, recupero e attesa ricostituzione.
Preservare ID, sede, rientri, resti frazionari e timer attraverso save/load;
aggiungere campi save senza riutilizzare identificativi esistenti.

Sostituire refill remoto delle pattuglie territoriali con rifornimento alla sede;
trasferire prigionieri, gestire guarigione e rimpiazzi solo quando consentiti.
Impedire nuovo spawn con pattuglia esistente in rientro/recupero. Cap a dimensione
nominale, niente duplicati di feriti, recupero proporzionale e nessun prelievo
guarnigione. Non distruggere uomini se si riduce la dimensione MCM a campagna avviata.

Punti: SettlementChapterData, KnighthoodOrderSaveDefiner, SyncData,
SpawnChapterPatrol, CheckAndSpawnChapterPatrol, OnHourlyTickParty,
OnDailyTickSettlement, OnMobilePartyDestroyed.

Criterio: ciclo completo osservabile nei log e in gioco; rimpiazzi da zero durante
assedio/fuori sede; distruzione comporta cooldown distinto; reload conserva tempi.

### Fase E — Soccorso e scelta degli scontri

VALIDATE prima del coding: modelli nativi di forza, raggiungibilità, raid,
ingresso in battaglia e priorità AI. Confrontare capacità effettiva dei due lati,
alleati coinvolti, feriti e situazione della pattuglia. Soglia di rischio,
isteresi e frequenza di rivalutazione sono dettagli tecnici da fissare con prove.

Preferire API e comportamenti nativi; impedire che un nuovo score di pattuglia
annulli sistematicamente soccorso/rientro. Gestire bersaglio sparito, raid finito,
alleato sconfitto e impossibilità di raggiungere lo scontro. Conservare le
interazioni esistenti; precedenza rispetto alla scorta ordinata dal giocatore
richiede chiarimento se emerge un conflitto concreto.

Criterio: attacco a incursione minore, sostegno a lord alleato, rinuncia a scontro
sfavorevole; nessun adattamento automatico a grandi bande Sandbox.

### Fase F — Conquista, trasformazione ed erranti neutrali

VALIDATE prima di scegliere la rappresentazione diplomatica: ActualClan,
MapFaction, stances, leader/owner, regole native di ingaggio e incontro.
Neutralità non ottenibile dichiarando soltanto il nome o la destinazione del party.
Nessuna guerra fra regni generata per rendere operativa una rivalità cavalleresca.
Se il modello nativo impone compromessi, presentarli prima di cambiare il design.

- Passaggio di proprietà della pattuglia mantenuta con roster invariato.
- Degrado/distruzione/espulsione: scollegare dalla sede e registrare lo stesso
  party come errante; evitare duplicazione con lo spawn degli esiliati attuale.
- Rivalità solo fra erranti; territoriale segue la politica del patrono.
- Erranti neutrali con sostentamento, ma senza rimpiazzi né reclutamento
  automatico di prigionieri come recupero implicito.
- Coordinare eventi proprietario/esito assedio, anche in ordine diverso.
- Trasformazioni non eliminano compagnie se superano il normale limite di
  spawn erranti: bloccare nuove generazioni senza cancellare superstiti.
- Una compagnia trasformata distrutta non deve essere ricreata come copia
  identica per eredità del vecchio registro; distinguere lo spawn ordinario
  degli erranti dalla ricostituzione delle pattuglie territoriali.

Criterio: stessi uomini dopo trasformazione, registri disgiunti e idempotenti;
neutralità provata in pace/guerra; ostilità verso banditi e rivali erranti,
assenza di attacchi per rivalità a pattuglie territoriali dello stesso regno.

## 5. Debug MCM e file di log leggibile

Richiesta confermata: opzione per attivare debug e log leggibili da Codex.
Proposta tecnica: `EnableDebugLogging`, default false, modificabile senza restart.

### Destinazione e formato

- File dedicato BKO per sessione in una cartella dati utente scrivibile, risolta
  a runtime. Percorso assoluto visibile in MCM e comunicato una volta all'attivazione.
- Non affidarsi soltanto a `Debug.Print`: verificare il sink disponibile o usare
  un writer dedicato. Non dipendere da compilazione Debug per abilitare i log.
- Formato proposto JSONL UTF-8, una riga per evento, schema versionato; lettura
  testuale e aggregazione semplice. Esempi del documento non sono log reali.
- Rotazione/limiti, scritture bufferizzate con flush regolare e a fine sessione;
  un errore del logger non deve interrompere il gioco. Nessuna scansione globale
  aggiuntiva a ogni tick soltanto per logging.
- Errori e warning essenziali non devono essere soppressi dal toggle diagnostico.
- Codex legge il percorso indicato durante un successivo audit dei test, con
  gli accessi consentiti; nessun caricamento remoto o monitoraggio automatico.

### Contenuto minimo

Intestazione: session ID, UTC, versione mod/build, versione gioco, eventuale
commit disponibile, snapshot impostazioni MCM rilevanti. Per gli eventi: tempo
campagna, categoria, nome evento, ID ordine/feudo/clan/party, stato precedente
e successivo, ragione e numeri pertinenti. Nessun contenuto di salvataggi o
informazione privata estranea al progetto.

| Categoria | Eventi e dati necessari |
| --- | --- |
| Carte | Conteggio/soglia clan, esito validazione, costi, successo o rollback. |
| Costruzione | Posizione in coda, livello/progresso/costo prima-dopo, produzione, lealtà, assedio, motivo del mancato avanzamento, inaugurazione. |
| Effetti | Valori registrati e modifiche applicate al load; riepilogo dei costi osservabili. |
| Guarnigione | Quantità prima-dopo per ruolo, cap, incremento previsto/effettivo, motivo stop. |
| Pattuglia | Spawn, stato, forza sana/ferita/nominale, rientro e ragione, prigionieri scaricati, viveri, rimpiazzi/resto, cooldown. |
| AI | Bersaglio, forza dei lati, decisione attacco/sostegno/rinuncia e ragione, esito effettivo distinto dall'intenzione. |
| Politica | Owner/fazione prima-dopo, perdita sede, conversione errante e origine, ostilità valutata. |
| Persistenza | Migrazione/versione, registri riconciliati, duplicati evitati, timer restaurati. |

Registrare transizioni e cambi di motivo, non ripetere la stessa rinuncia ogni
ora. Riepilogo giornaliero per cantieri/pattuglie monitorati quando il debug è
attivo; budget di log per campagne grandi. L'intenzione AI non prova una battaglia
effettiva: registrare separatamente ingresso nello scontro e relativo esito.

Esempio di contenuto diagnostico, non dato reale:

```json
{"event":"construction_stalled","campaign_day":120,"settlement_id":"example_town","chapter_tier":0,"queue_position":0,"construction":0,"loyalty":22,"under_siege":false,"reason":"native_construction_zero"}
```

Il riepilogo di un test deve permettere di rispondere: quanto tempo in cantiere,
quali blocchi, quanti soldati generati, quanti soccorsi tentati/riusciti, quante
perdite e giornate senza protezione. Annotare anche osservazioni del giocatore:
i log dimostrano eventi e numeri, non qualità del gameplay.

## 6. Decisioni residue circoscritte

- Soglia di rientro per viveri/prigionieri, durata minima di sosta e precedenza
  fra emergenza, rifornimento e recupero: dettagli da definire nelle fasi D/E.
- Trattamento di una pattuglia sotto tier 3 per degrado non legato alla conquista:
  applicare la stessa regola è una proposta da confermare se il caso esiste.
- Momento del cambio schieramento durante l'attesa dell'udienza del giocatore:
  non introdurre implicitamente una sospensione indefinita o una nuova politica.
- Affiliazione tecnica degli erranti, rango/ruolo dei leader e conseguenze
  compatibilità dipendono dalla validazione nativa della fase F.
- Mantenimento effettivo e default definitivi dopo playtest; garrison XP non
  discusso, quindi non modificarlo incidentalmente insieme agli altri effetti.
- Vecchi batch e impostazioni conversione: eventuale migrazione/pulizia non
  autorizza a cancellare dati senza una strategia save compatibile.

## 7. Verifiche e consegna

Per ogni fase: diff contenuto nel checkout principale della mod secondo AGENTS.md
attuale, preservando la documentazione e le modifiche locali. Worktree solo su
richiesta esplicita. Fonti native/vault solo lettura. Nessun aggiornamento SDK,
retarget, push o deploy implicito.

Build di verifica sul progetto net472, dopo ricontrollo dei target BUTR:

```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Test mirati alle regole modificate: conteggi e prelievi, coda preservata,
percentuali/frazioni e cap, transizioni idempotenti. Build senza errori/warning
non equivale a prove AI/save/load. Deploy separatamente richiesto e test soltanto
su salvataggi dedicati; registrare impostazioni e build per ogni sessione.

| Scenario in gioco | Evidenza richiesta |
| --- | --- |
| Carta IA con coda occupata | Capitolo primo, progressi degli altri progetti conservati; nessun avanzamento parallelo. |
| Lealtà bassa / assedio | Blocco nativo osservato, reason nel log, ripresa quando cessano le condizioni. |
| Clan tier 3/4/5/6 e conquista sopra limite | Carte bloccate correttamente, sedi conquistate conservate, conteggio aggiorna al cambio owner. |
| Capitoli tier 1/2/3 | Effetti concordati, quantità/cap MCM, produzione dopo prelievo, nessuna duplicazione settimanale. |
| Pattuglia con feriti e perdite | Rientro, guarigione, rimpiazzi percentuali alla sede, ripartenza, nessun prelievo guarnigione. |
| Distruzione / assedio della sede | Cooldown persistente, niente doppio spawn, rifornimenti/rimpiazzi sospesi. |
| Raid minore / lord alleato / avversario forte | Attacco/sostegno/rinuncia coerenti, distinguendo decisione ed evento riuscito. |
| Conquista, degrado, espulsione | Cambio owner o stessa compagnia errante, nessun contingente nuovo duplicato. |
| Erranti con regni in pace e guerra | Neutralità reale, rivalità solo errante ↔ errante, viveri senza rimpiazzi. |
| Save/load in ogni stato / modulo opzionale assente | ID e timer stabili, migrazioni idempotenti, fallback documentati. |
| Sandbox normale / grandi bande | Nessun autoscaling; perdite, soccorsi e opportunità vanilla confrontati. |
| Debug acceso/spento e campagna popolata | File reperibile, rotazione, nessuno spam, costo misurato del logging. |

Primo intervento consigliato: fase A, per rendere osservabile il blocco edilizio
prima di eliminare il rimedio. Nessuna fase è completata dalla stesura del piano.
