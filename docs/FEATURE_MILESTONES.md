# Milestone delle funzionalità — Knighthood Orders

Data: 14/10/2026. Base esaminata: `main`, commit `683a1d4`.
Stato: roadmap documentale richiesta dall'utente; non autorizza coding o deploy.

Aggiornamento del 14/10/2026: M5 viene anticipata per facilitare i test di
riconoscibilità degli ordini. Scelti colori e simbolo per ordine; disponibile
il [piano stendardi](ORDER_BANNERS_IMPLEMENTATION_PLAN.md), con contratto XML,
palette proposta e verifica del rendering senza capitani. Il codice è avanzato
fino a `9380d5b` durante questa verifica: le righe M2/M3 sotto restano la
fotografia iniziale di `683a1d4`, non un resoconto aggiornato delle implementazioni
eseguite nell'altra chat. Ricontrollarle prima di assegnare altro lavoro.

Aggiornamento del 15/10/2026, base `6033199`: disponibile il
[piano roster, equipaggiamento e armerie](ORDER_ROSTER_EQUIPMENT_IMPLEMENTATION_PLAN.md).
La nuova M6-R raccoglie il prossimo intervento sui contenuti dopo gli stendardi;
non sostituisce il collaudo della base autonoma. A questa base progressione
numerica e stendardi sono presenti, mentre le armerie usano ancora soglie legacy:
non riaprire automaticamente il lavoro storico di M2/M3/M5 dalle righe sottostanti.

Aggiornamento del 16/10/2026: D-07 registra i riscontri dei primi playtest e la
direzione della revisione. Il [piano dedicato](PLAYTEST_FOLLOWUP_IMPLEMENTATION_PLAN.md)
copre fix di Favore/menu, banda culturale proporzionata, dotazioni speciali
complete e schermate BKO separate per reclutamento/armeria. Base: checkout
`6033199` con modifiche locali estese, non soltanto quel commit. Il piano supera
i vecchi percorsi UI e i pezzi secondari nativi di D-06, preservando progressione,
regole di accesso e autonomia. Riferimento operativo per questo seguito:
P0 fattibilità → P1 difetti/feedback → P2 banda / P3 contenuti → P4 transazioni
→ P5 reclutamento → P6 armeria → P7 collaudo. Collega M1, M3-P, M6-R e M7;
le righe storiche sotto non attestano lo stato corrente del checkout.
Nessun coding o deploy autorizzato dalla sola creazione del piano.

Chiusura delle decisioni D-07 il 16/10/2026: pacchetto della sezione 9 del piano
confermato, con cavalli e bardature attuali conservati senza varianti BKO.
Fissati i default di test per scala e territorio della banda, cataloghi,
reclutamento e acquisti; restano verifica tecnica e collaudo, non scelte di
gameplay residue per questo intervento.

## 1. Uso della roadmap

Prima di realizzare una feature: affinare le decisioni mancanti, verificare il
codice corrente, preparare il suo piano di implementazione, quindi implementare
su richiesta e collaudare. Un piano può coprire più feature collegate, purché
abbia fasi e criteri di uscita separati. Non preparare ora piani dettagliati per
funzionalità il cui design non è ancora deciso.

Autorità: decisioni esplicite della conversazione e
[specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md). I piani precedenti
sono fotografie delle rispettive basi, non checklist di funzionalità ancora
tutte mancanti. La roadmap aggiorna la sequenza del
[consolidamento precedente](DEVELOPMENT_PLAN.md), senza cancellarne le evidenze.

Distinguere implementato, verificato staticamente, collaudato in gioco e
validato nel design. Nessuna milestone è completata dalla sola presenza di
metodi, da un commit o da una build riuscita.

## 2. Sequenza e dipendenze

| ID | Milestone / feature | Stato riscontrato | Piano | Dipendenze e criterio di uscita |
| --- | --- | --- | --- | --- |
| M0 | Collaudo della base autonoma | Capitoli, logistica delle pattuglie, organizzazioni e successione presenti nel codice; collaudo complessivo non attestato. | [Capitoli autonomi](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md), [organizzazioni](ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md) già disponibili. | Priorità alla stabilità. Nuova campagna, costruzione IA, rifornimenti, soccorso, conquista, trasformazione in errante e successione funzionano attraverso save/load, senza duplicati. |
| M1 | Integrità delle quest esistenti | Sette famiglie; l'accettazione della bacheca non ricontrolla cooldown/scadenza/bersaglio. Le ricompense sono da riallineare. | Piano dedicato da preparare; [piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), fase P3, copre i controlli minimi necessari alla nuova economia. | I fix tecnici indipendenti possono precedere M0/M2. Nessun incarico invalido o premio duplicato; decisioni su bacheca, rinnovo e penalità esplicitate prima di cambiarli. |
| M2 | Accesso agli ordini, adesione e fondazione | GM e relazione esistono; mancano appartenenza esplicita, requisiti di adesione XML e nuovo accesso sociale. Fondazione usa ancora relazione e gate storici. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P1–P2. | Richiede organizzazioni affidabili. Adesione tier 2 / relazione 10, fondazione relazione 0, limiti dei capitoli invariati; servizi bloccati con relazione negativa. |
| M2-R | Udienza e riconciliazione | GM collocato in un insediamento culturale; manca il percorso dedicato di recupero. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P2-R. | Costo e gestione della guerra richiedono una decisione. Nessun blocco permanente del rapporto con l'ordine; nessuna pace estesa al regno del giocatore senza scelta esplicita. |
| M3 | Dieci ranghi, punti rango e Favore | Il rango deriva ancora dal saldo di Favore; manca accumulo passivo con massimale per rango. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P1/P3/P4. | M2 e integrità delle ricompense. Spendere non retrocede; limite condiviso tra guadagni attivi/passivi; settimana persistente e senza premi duplicati. |
| M3-P | Privilegi: reclutamento e armeria | Presenti acquisti con rango, oro, Favore e quote; requisizioni dalle pattuglie seguono un percorso diverso. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P5. | M3. Bulwark dal rango 2; cavalieri rango 4 come default di test, capitolo tier 2+. Primo collaudo senza quote stagionali, mantenendo produzione/cap della guarnigione. Acquisti coerenti e atomici. |
| M4-A | Relazioni per interventi tra erranti rivali | L'handler premia/penalizza ogni party dell'ordine presente, senza verificare l'origine; assegna anche Favore. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P6-A. | Ricompensa indipendente dalle quest; origine registrata, +3/-3 una volta per ordine, nessun Favore. Esclusi scontri originati da nobili/banditi e semplici rinforzi. |
| M4-S | Scelta esplicita dello schieramento | Il percorso nativo usa le guerre tra fazioni; neutralità impedisce alcuni ingressi. | [Piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P6-B: verifica condizionata prima del coding. | Non blocca M2/M3. Verificare scelta di entrambi i lati, incontri, AI e diplomazia. Se servono interventi troppo invasivi, rinviare come consentito dall'utente; il recupero della relazione resta prioritario. |
| M5 | Identità visiva: colori e stendardi — anticipata | Colori e simbolo per ordine confermati; ancora copiati dal clan ospitante nel codice letto. CustomBanner supportato; bandiera fisica delle compagnie senza capitano condizionata. | [Piano stendardi](ORDER_BANNERS_IMPLEMENTATION_PLAN.md), B0–B5. | Supporta il collaudo M0/M4. Palette proposta per 15 ordini; associare simboli agli ID e verificare targhette/portabandiera, conquista, trasformazione e save/load. Nessun nuovo asset o Hero nel roster. |
| M6 | Contratto XML e compatibilità dei contenuti | Loader modulare presente; attributi ignorati, assunzioni sul roster e dati storici restano da verificare. | [Consolidamento](DEVELOPMENT_PLAN.md), fase 3, da aggiornare con un piano dedicato. | I campi necessari a M2/M3 si realizzano prima, nel relativo piano. Chiusura: contratto attributo/parser/consumatore, errori leggibili e modulo opzionale assente; nessuna conversione truppe reintrodotta. |
| M6-R | Roster, equipaggiamento e armerie degli ordini | Design definito per 14 ordini; a `6033199` restano 15 ordini, vecchi roster e requisiti armeria legacy. | [Piano dedicato](ORDER_ROSTER_EQUIPMENT_IMPLEMENTATION_PLAN.md), P0–P6. | Collegata a M3-P/M5/M6 e verificata in M7. Squire/Knight distinti, oggetti BKO con asset nativi, armeria per rango in ogni capitolo completato, transazioni coerenti; prezzi bassi di rivendita e fusione vanilla. Confermati catalogo distribuito con soli esclusivi e rimozione dell'assegnazione speciale della deflessione a Verdant Oak; collaudo di AI, economia, save/load e contenuti opzionali. |
| M7 | Validazione dell'esperienza e bilanciamento | Valori iniziali discussi; mancano evidenze di campagna sufficienti. | Matrici nei piani esistenti e [piano interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md), P7. | Iterativa a ogni milestone, chiusura dopo M3/M4 disponibili. Ordini percepibili senza adesione, sostegno utile senza sostituire la campagna vanilla, incarichi non obbligatori per usare i privilegi. |
| M8 | Ordine personalizzato | Obiettivo della visione, senza percorso completo riscontrato. | Design e piano dedicato futuri. | Dopo consolidamento e playtest dei sistemi comuni. Definire esperienza, costi e limiti prima di implementare; riutilizzare capitoli/progressione, evitando sistemi duplicati. |

Priorità aggiornata: preparazione M5 → collaudo M0/M4 più leggibile; rendering
fisico condizionato non impedisce i fix tecnici indipendenti. Il percorso
funzionale originario resta M0 → M2 → M3 → M3-P → M7. M1 entra prima dell'economia;
M2-R e M4-S possono restare condizionati senza bloccare parti indipendenti.
M4-A può essere sviluppato separatamente dalla scelta libera del lato.
M5/M6 non richiedono di anticipare M8. M7 comincia dal primo collaudo, non solo
alla fine della roadmap. Le etichette non sono scadenze o stime temporali.

## 3. Decisioni prima dei rispettivi interventi

| Decisione aperta | Blocca | Non blocca |
| --- | --- | --- |
| Costo della riconciliazione e condizioni; pace del clan indipendente o del regno. | Rilascio di M2-R nella forma completa. | XML adesione/fondazione, punti rango, separazione della ricompensa quest. |
| Uscita, espulsione, rientro e conservazione dei progressi; successione del personaggio giocante. | Nuove interazioni di cambio ordine e politiche disciplinari. | Un solo ordine attivo, adesione iniziale e acquisti senza retrocessione. |
| Effetto della relazione negativa sull'assegnazione passiva. | Comportamento del Favore durante il blocco dei servizi. | Implementazione dell'accumulatore e cap in condizioni normali. |
| Sicurezza minima della fondazione, flag IsLandless/CanFoundChapter e gate storici non riconfermati. | Rimozione o mantenimento definitivo di quei gate. | Relazione minima 0 e limiti territoriali già confermati. |
| Requisizioni e comandi alle pattuglie. | Nuova politica di quelle interazioni. | Reclutamento dal capitolo e guarnigione. Non eliminare o ampliare automaticamente. |
| Penalità per attacco diretto, quest rivale reale, cumulo con aggressione nativa. | Riscrittura delle conseguenze dell'aggressione / affiliazione del bersaglio quest. | Regola +3/-3 per il solo intervento nello scontro autonomo eleggibile. |
| ID delle figure e rendering del portabandiera senza capitano; eventuali donazioni logistiche e contenuti nuovi. | Chiusura visiva M5 e le rispettive feature future. | Contratto XML/palette proposta e progressione già definita. |

## 4. Correzioni tecniche indipendenti

Possono avere piccoli interventi separati, senza scegliere nuove regole di design:

- Ricontrollare cooldown, scadenza e bersaglio all'accettazione; impedire una
  seconda riscossione della stessa quest e allineare testo/premio effettivo.
- Verificare risorse prima di una transazione e preservarle se il risultato
  non può essere creato; inizializzazioni idempotenti e caricamento senza duplicati.
- Diagnostica di riferimenti XML assenti e letture diagnostiche senza creazione
  di GM/clan; non sostituire silenziosamente contenuti mancanti con un altro ordine.
- Correzioni di crash/lifecycle dimostrati e miglioramento dei log esistenti.

Non sono fix indipendenti: nuovi bersagli affiliati degli incarichi rivali,
guerre personali, rimozione dei gate IsLandless o rebalance indiscriminato.
Ogni fix va rivalutato sul codice corrente: gli elenchi storici non dimostrano
che il difetto sia ancora presente o autorizzano un refactor generale.

## 5. Cosa resta fuori dal percorso attuale

- Conversione/addestramento di truppe native: direzione abbandonata.
- Aggressione personalizzata degli erranti al solo giocatore con relazione -1:
  desiderio di design rinviabile, non patch diplomatica globale già approvata.
- Donazioni di armi/cavalli che alimentano la capacità di rimpiazzo: idea futura.
- Nuove famiglie di quest, economia locale delle donazioni, nuovi contatori di
  reputazione, comandi gestionali obbligatori: nessuna aggiunta automatica.
- Migrazione dei vecchi clan erranti: esclusa dall'utente per i test su nuove
  campagne; non equivale a escludere save/load dei sistemi nuovi.

## 6. Regola di chiusura per ogni milestone

Consegnare un diff limitato, build senza deploy, verifiche pertinenti e test
runtime dedicati. Debug MCM/JSONL e comandi devono permettere di ricostruire le
cause del comportamento. Registrare commit verificato, configurazione,
campagna e risultato; lasciare lo stato «da collaudare» dove mancano prove.
Per patch native: metodo/versione, necessità, ambito BKO e conflitti possibili,
secondo [AGENTS.md](../AGENTS.md). Nessuna compatibilità universale presunta.

Le fonti native e le note del vault restano in sola lettura. Il futuro lavoro
di implementazione avviene nel checkout principale della mod, senza worktree
salvo richiesta esplicita. Questa roadmap non esegue nessuna delle milestone.
