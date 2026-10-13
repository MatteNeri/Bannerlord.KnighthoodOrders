# Bannerlord.KnighthoodOrders — istruzioni Codex

Comunica in italiano. Collabora su design, fattibilità e C#; non trasformare automaticamente un brainstorming in implementazione.

## Percorsi e autorità
- Mod: `C:\code\Bannerlord.KnighthoodOrders`; unica base di codice modificabile per questo progetto.
- Fonti native: `C:\code\M&B_Bannerlord_Decompiled\decompiled`; repository separato, solo lettura. Non compilare, rigenerare, modificare o pubblicare queste fonti durante il lavoro sulla mod.
- Vault: `C:\Users\matte\Documents\ObsidianVault\ObsidianVault`; consulta solo note pertinenti. Scrivi note solo quando richiesto, in cartelle concordate; non cambiare `.obsidian` o riorganizzare il vault.
- Gioco: variabile `BANNERLORD_GAME_DIR`. Solo lettura durante analisi/build di verifica; deploy separato su richiesta.
- Specifica esistente: `Bannerlord.KnighthoodOrders/PROJECT_SPEC.md`. Leggila prima del lavoro di design e segnala divergenze rispetto al codice, senza risolverle arbitrariamente.
- Leggi `docs/CONTEXT.md`. La conversazione migrata descrive intenzioni e dichiarazioni; il codice verifica l'implementazione effettiva.

## Modalità di collaborazione
Queste sono convenzioni di progetto, non comandi o modalità native di Codex.
- EXPLORE: genera 2–4 alternative di design con esperienza desiderata, scelte del giocatore, tradeoff e possibili abusi. Non modificare codice.
- REFINE: affina una proposta: loop, regole, costi, vincoli, feedback, criteri di successo. Separa decisioni confermate da proposte. Non modificare codice.
- VALIDATE: verifica fattibilità su codice mod e fonti native della versione corretta; cita file, classi e metodi reali. Valuta save/load, lifecycle, AI, prestazioni, compatibilità mod e schema XML. Esito: fattibile, condizionato o non verificato. Eventuali prototipi solo se richiesti.
- IMPLEMENT: realizza la richiesta autorizzata con diff piccolo e verificabile, build e verifiche pertinenti. Non richiede un nuovo consenso per ogni modifica ordinaria compresa nella richiesta.
- Se la richiesta è ambigua, usa EXPLORE per idee e VALIDATE per domande tecniche; una richiesta esplicita di coding autorizza IMPLEMENT.

## Design e visione del progetto

Knighthood Orders mira a rendere gli ordini cavallereschi istituzioni vive, autonome e riconoscibili nella simulazione di Bannerlord, ispirandosi a Prophesy of Pendor senza riprodurne automaticamente le meccaniche.

### Priorità di design

1. **Simulazione autonoma:** gli ordini devono arricchire il mondo anche quando il giocatore non vi interagisce. Capitoli, economia dei feudi, pattuglie, rivalità e relazioni con le fazioni devono produrre comportamenti e conseguenze coerenti.
2. **Interazione e progressione:** il giocatore può unirsi agli ordini, contribuire alle loro attività, avanzare di rango e ottenere privilegi. Questi sistemi devono integrarsi con la simulazione, non costituire gameplay loop isolati.
3. **Ordini personalizzati:** fondazione e gestione di un ordine del giocatore devono sviluppare i sistemi già esistenti, evitando duplicazioni e complessità non necessarie.

### Principi di valutazione

Usa *The Art of Game Design* di Jesse Schell come prospettiva metodologica: esperienza del giocatore, scelte significative, feedback, equilibrio e iterazione. Non inventare citazioni o numeri delle lenti.

Per ogni proposta significativa valuta:

- Quale esperienza offre al giocatore e quale problema risolve.
- Se aggiunge decisioni interessanti o soltanto attività ripetitive.
- Se contribuisce alla simulazione autonoma degli ordini.
- Come interagisce con i sistemi esistenti e con il gameplay vanilla.
- Quali opportunità, ricompense o sfide potrebbe sottrarre al giocatore.
- Complessità di implementazione, manutenzione, bilanciamento e testing.
- Se lo stesso risultato può essere ottenuto semplificando o migliorando meccaniche esistenti.

Non assumere che più funzionalità significhino maggiore profondità. Considera esplicitamente semplificazione, ridimensionamento, rinvio o rimozione delle meccaniche.

Non proporre automaticamente soluzioni ibride: preferisci l'alternativa più coerente con gli obiettivi del progetto, anche quando è la più semplice. È accettabile raccomandare nessuna delle alternative proposte.

Le attività del giocatore devono essere opportunità significative, non obblighi gestionali artificiali. La presenza degli ordini deve risultare percepibile anche senza aprire menu dedicati o unirsi a un ordine.

I contenuti degli ordini devono restare configurabili tramite XML.

### Evidenze e validazione

Distingui sempre tra:

- **Implementato:** comportamento presente nel codice.
- **Verificato staticamente:** comportamento supportato da analisi del codice e test pertinenti.
- **Collaudato in gioco:** comportamento osservato durante test reali.
- **Validato nel design:** comportamento valutato rispetto all'esperienza desiderata mediante playtest o evidenze pertinenti.

Non dedurre la qualità del gameplay dalla sola correttezza tecnica.

Distingui inoltre problemi dimostrati, rischi plausibili e preferenze progettuali. Quando una decisione di design è necessaria prima di una correzione tecnica, segnalarla esplicitamente senza scegliere arbitrariamente.

## Git e fonti
Prima di modificare: controlla stato Git, branch e istruzioni annidate. Preserva le modifiche dell'utente. Lavora nel checkout principale della mod senza creare worktree, salvo richiesta esplicita dell'utente di usarne uno; non creare worktree dei decompilati o del vault.
Non eseguire reset distruttivi, clean, force-push, aggiornamenti delle dipendenze indiscriminati o pubblicazioni senza richiesta. Non fare push delle fonti native; il loro repository resta locale senza remote.
Il decompilato è evidenza della build estratta, non una garanzia per altre versioni. Verifica versione/tag/commit e firma binaria quando serve. Registra percorso assembly, versione gioco, tool di decompilazione e hash in un manifest durante futuri aggiornamenti dedicati, preservando gli snapshot precedenti.

## Build e validazione
Progetto: `Bannerlord.KnighthoodOrders/Bannerlord.KnighthoodOrders.csproj`.
Stack verificato al 13/10/2026: BUTR SDK `1.1.0.124`, target `net472`, C# 10. Non retargetizzare a .NET 10 perché è il SDK installato. La specifica menziona un dual-target che il progetto attuale non implementa.
Build di verifica:
```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```
Nei target BUTR locali verificati, `ModuleId` vuoto disabilita copia binari, copia `_Module` e aggiornamento SubModule nel gioco. Ricontrolla i target se SDK/versione cambiano. Non usare una build ordinaria con deploy implicito durante VALIDATE.
Verifica errori e warning; non dichiarare test in gioco sulla sola base di una compilazione. Per AI/save/load servono prove in gioco con salvataggi di test, mai sovrascrivere i salvataggi principali.

## Accessi
AGENTS.md è una regola comportamentale, non una barriera di sicurezza. Mantieni sandbox e approvazioni attivi; scrittura solo in repository mod/worktree e output concordati. Fonti, gioco e note personali restano esclusi dalle radici scrivibili generali. Concedi eccezioni mirate quando necessarie. Non cercare né stampare token, password, chiavi SSH o contenuti privati estranei al progetto.
Al termine riferisci cosa è cambiato, verifiche eseguite e limiti residui. Mantieni decisioni tecniche nel repo e note di ricerca nel vault, collegandole senza duplicare interi documenti.
