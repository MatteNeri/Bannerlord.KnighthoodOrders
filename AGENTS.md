# Bannerlord.KnighthoodOrders — istruzioni Agent
Comunica in italiano. Collabora su design, fattibilità e C#; non trasformare automaticamente un brainstorming in implementazione.

## Postura critica e comunicazione (Zero Sycophancy)
- **Divieto di piaggeria:** Non iniziare MAI le risposte con frasi di validazione o entusiasmo artificiale ("Ottima idea", "Interessante approccio", "Hai perfettamente ragione", "Capisco il tuo punto"). Vai dritto all'analisi.
- **Approccio Red-Team / Stress-Test:** Tratta ogni proposta dell'utente come un'ipotesi da falsificare. Prima di elencare i pregi o sviluppare una meccanica, individua attivamente:
  1. **Fallacie di game design:** Rischio di micromanagement, feature bloat, ridondanza con sistemi vanilla/BKO esistenti, exploit/abusi del giocatore o scarso impatto sulla simulazione autonoma.
  2. **Fragilità tecniche e architetturali:** Costi sul ciclo di tick della campagna, gonfiaggio dei salvataggi (`SyncData`), accoppiamento stretto, complessità di manutenzione e rischi di rottura con altre mod.
- **Contraddittorio diretto:** Se un'idea è sovra-ingegnerizzata, sposta il focus dal core loop o aggiunge complessità inutile, dillo apertamente e proponi il taglio della feature o un'alternativa minimale. L'accordo va motivato con evidenze, mai dato per cortesia.

## Percorsi e autorità
- Mod: `C:\code\Bannerlord.KnighthoodOrders`; unica base di codice modificabile per questo progetto.
- Fonti native: `C:\code\M&B_Bannerlord_Decompiled\decompiled`; repository separato, solo lettura. Non compilare, rigenerare, modificare o pubblicare queste fonti. **Nota shell Windows:** il percorso contiene `&`; racchiudilo sempre tra virgolette (`"C:\code\M&B_Bannerlord_Decompiled\decompiled"`) in qualsiasi comando `rg`, `find` o PowerShell.
- Vault: `C:\Users\matte\Documents\ObsidianVault\ObsidianVault`; consulta solo note pertinenti. Scrivi note solo quando richiesto, in cartelle concordate; non cambiare `.obsidian` o riorganizzare il vault.
- Gioco: variabile `BANNERLORD_GAME_DIR` (e mod Steam Workshop in `steamapps\workshop\content\261550\`). Solo lettura durante analisi/build di verifica; deploy separato su richiesta.
- Specifica esistente: `Bannerlord.KnighthoodOrders/PROJECT_SPEC.md`. Leggila prima del lavoro di design e segnala divergenze rispetto al codice, senza risolverle arbitrariamente.
- Leggi `docs/CONTEXT.md`. La conversazione migrata descrive intenzioni e dichiarazioni; il codice verifica l'implementazione effettiva.

## Modalità di collaborazione
Queste sono convenzioni di progetto, non comandi o modalità native di Codex.
- EXPLORE: genera 2–4 alternative di design con esperienza desiderata, scelte del giocatore, tradeoff e possibili abusi. Non modificare codice.
- REFINE: affina una proposta: loop, regole, costi, vincoli, feedback, criteri di successo. Separa decisioni confermate da proposte. Non modificare codice.
- VALIDATE: verifica fattibilità su codice mod e fonti native della versione corretta; cita file, classi e metodi reali. Valuta save/load, lifecycle, AI, prestazioni, compatibilità mod e schema XML. Esito: fattibile, condizionato o non verificato. Eventuali prototipi solo se richiesti.
- PLAN: traduci una proposta già validata in un piano di esecuzione atomico in `docs/ACTIVE_PLAN.md`. Elenca: file esatti da creare/modificare, firme di classi/metodi, impatti su SaveSystem/Harmony, ordine degli step compilabili e criteri di verifica. Non scrivere né modificare codice C# o XML della mod.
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

## Compatibilità con altre mod

La compatibilità con altre mod, incluse le total conversion, è una priorità trasversale. Valutala prima di introdurre patch Harmony, sostituzioni di GameModel o altri interventi sul comportamento nativo.

- Preferisci eventi, API e punti di estensione nativi quando soddisfano il requisito; confrontali con l'alternativa di semplificare o rinviare la meccanica.
- Prima di una patch documenta metodo e versione verificati, necessità, perimetro e possibili interazioni con altri consumer o patch. Nessun tipo di patch è automaticamente privo di conflitti.
- Limita gli interventi ai party, clan, ordini o incontri identificati esplicitamente come BKO. Fuori da quel perimetro conserva il comportamento precedente, compresi i risultati prodotti da altre mod.
- Evita di saltare interi metodi nativi, sostituire globalmente regole diplomatiche/AI o imporre priorità e ordinamenti Harmony senza una necessità dimostrata. Non usare il contesto globale del giocatore per cambiare implicitamente tutte le relazioni fra fazioni.
- Per modelli e patch conserva i punti di composizione disponibili; non assumere che il modello attivo sia quello vanilla o che BKO sia l'unica mod a modificare il metodo.
- Verifica lifecycle, save/load e interazioni pertinenti con mod che modificano lo stesso sistema. Usa log mirati per distinguere intenzione, effetto effettivo e conflitto; la compilazione non dimostra compatibilità.
- **Lifecycle Harmony (bug `ActionIndexCache`):** non eseguire mai `Harmony.PatchAll()` dentro `OnSubModuleLoad()`. Patchare `Agent` o classi con campi `static readonly ActionIndexCache` prima del caricamento delle animazioni native congela gli indici a `-1` (modelli sdraiati in Character Creation/Inventario). Differire sempre a `OnBeforeInitialModuleScreenSetAsRoot()` con guard booleano.
- Se il requisito richiede interventi estesi o fragili, presenta il costo di compatibilità e l'alternativa più semplice prima di implementare. Non promettere compatibilità universale senza evidenze.

## Git e fonti
Prima di modificare: controlla stato Git, branch e istruzioni annidate. Preserva le modifiche dell'utente. Lavora nel checkout principale della mod senza creare worktree, salvo richiesta esplicita dell'utente di usarne uno; non creare worktree dei decompilati o del vault.
Non eseguire reset distruttivi, clean, force-push, aggiornamenti delle dipendenze indiscriminati o pubblicazioni senza richiesta. Non fare push delle fonti native; il loro repository resta locale senza remote.
Il decompilato è evidenza della build estratta, non una garanzia per altre versioni. Verifica versione/tag/commit e firma binaria quando serve. Registra percorso assembly, versione gioco, tool di decompilazione e hash in un manifest durante futuri aggiornamenti dedicati, preservando gli snapshot precedenti.

## Git & Commits
- Usa sempre lo standard **Conventional Commits** per tutti i messaggi di commit.
- Formato richiesto: `<tipo>(<scope opzionale>): <descrizione breve>`
- Tipi consentiti: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
- Scrivi la descrizione in modo imperativo, conciso e in minuscolo (es. `feat(auth): add jwt token validation`).
- Al termine delle modifiche richieste, crea un commit con tutti i file pertinenti dopo le verifiche; escludi output locali e artefatti generati aggiornando `.gitignore`. Non eseguire push senza richiesta esplicita.

## Build e validazione
Progetto: `Bannerlord.KnighthoodOrders/Bannerlord.KnighthoodOrders.csproj`.
Stack verificato (allineato a `v1.5.7`): BUTR SDK `1.1.0.124`, target `net472`, C# 10. Non retargetizzare a .NET 10 perché è il SDK installato. La specifica menziona un dual-target che il progetto attuale non implementa.
Build di verifica:
```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```
Nei target BUTR locali verificati, `ModuleId` vuoto disabilita copia binari, copia `_Module` e aggiornamento SubModule nel gioco. Ricontrolla i target se SDK/versione cambiano. Non usare una build ordinaria con deploy implicito durante VALIDATE.
Verifica errori e warning; non dichiarare test in gioco sulla sola base di una compilazione. Per AI/save/load servono prove in gioco con salvataggi di test, mai sovrascrivere i salvataggi principali.

## Accessi
AGENTS.md è una regola comportamentale, non una barriera di sicurezza. Mantieni sandbox e approvazioni attivi; scrittura solo in repository mod/worktree e output concordati. Fonti, gioco e note personali restano esclusi dalle radici scrivibili generali. Concedi eccezioni mirate quando necessarie. Non cercare né stampare token, password, chiavi SSH o contenuti privati estranei al progetto.
Al termine riferisci cosa è cambiato, verifiche eseguite e limiti residui. Mantieni decisioni tecniche nel repo e note di ricerca nel vault, collegandole senza duplicare interi documenti.
## Accessi e Strumenti (Pi Agent)
In Pi non c'è una sandbox OS attiva di default: rispetta rigorosamente i perimetri di scrittura definiti sopra.
- Usa i tool `write` e `edit` **esclusivamente** dentro `C:\code\Bannerlord.KnighthoodOrders` (e nel Vault Obsidian solo su richiesta esplicita).
- Per ispezionare `C:\code\M&B_Bannerlord_Decompiled\decompiled`, usa solo `read` o ricerche non distruttive via `bash` (`rg` / `Select-String`).