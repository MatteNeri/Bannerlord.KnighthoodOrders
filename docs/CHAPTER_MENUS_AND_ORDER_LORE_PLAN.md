# Piano di design — menu dei capitoli e identità degli ordini

**Stato:** piano di design con una decisione confermata sulla sede di consegna; struttura del menu e testi restano proposte. Nessuna modifica al comportamento della mod è autorizzata da questo documento. Analisi statica del checkout del 16/10/2026. Le osservazioni del giocatore sulle quest e sugli equipaggiamenti sono collaudi in gioco distinti dall'analisi del codice.

## Obiettivo

Chi arriva in un capitolo deve capire subito che cosa può fare, quali incarichi può consegnare e quale premio riceverà. Il Precettore deve parlare dell'ordine che rappresenta, non di una cavalleria generica. Il capitolo deve restare riconoscibile anche per chi non è membro: ordine, ruolo militare, presidio e attività sul territorio devono risultare leggibili senza richiedere una carriera personale.

Il riferimento di design è `PROJECT_SPEC.md`, in particolare D-02, D-04 e D-06: capitoli autonomi e costruzione vanilla; relazione distinta da Favore e punti rango; 14 ordini con ruoli/equipaggiamento configurabili. Non usiamo un nuovo menu per introdurre premi o regole non decisi.

**Decisione confermata (16/10/2026):** un incarico completato si può consegnare presso **qualsiasi capitolo dello stesso ordine**. La sede in cui è stato accettato resta un riferimento utile e spesso il tragitto più semplice, ma non è un requisito di consegna. Un capitolo di un altro ordine non può ricevere l'incarico.

## Situazione verificata nel codice

| Area | Comportamento attuale | Conseguenza per il giocatore |
| --- | --- | --- |
| Entrata | `AddSettlementMenuOptions` apre `bko_chapterhouse_menu`; `AddChapterhouseSubmenu` mostra Precettore, tier, Favore e guarnigione e apre il dialogo. | Anche l'esterno legge un saldo di Favore che non è la sua progressione; l'introduzione parla di cavalieri in armatura completa in ogni capitolo. |
| Consegna | Da `bko_preceptor_options` si sceglie «I seek a chivalric quest». Solo nel nodo `bko_preceptor_quest_evaluate` la linea `bko_quest_ready_complete` intercetta la prima quest pronta e offre il claim. | Il giocatore deve usare un'opzione che sembra chiedere un nuovo incarico per consegnarne uno concluso. Manca una voce esplicita «Ho completato…». Il rilievo coincide con il test in gioco riferito dall'utente. |
| Bacheca | Dialogo → hub quest → bacheca → slot → dettagli → accetta. La bacheca e i dettagli promettono sempre Favore. | Troppe schermate per leggere o accettare un incarico; la promessa è falsa per un esterno. |
| Premio | `AcceptBoardQuest` salva l'appartenenza al momento dell'accettazione; `CompleteOrderQuestSuccess` dà Favore e punti rango solo se era membro, più relazione e oro secondo le regole attuali. | Il testo dell'offerta non descrive il premio effettivo. Se l'appartenenza cambia nel frattempo, il premio rimane quello registrato. |
| Identità | `KnighthoodOrderManager` carica `description` dall'XML, ma `bko_preceptor_doctrine_resp` è una frase unica su lance e scudieri «siegewalls». | Gli ordini con arcieri, balestrieri, fanti con glaive o asce raccontano tutti la stessa dottrina. |
| Testi storici | `bko_preceptor_tasks_resp` promette Favore per nascondigli e tornei e usa vecchi titoli; `bko_patrol_order_locked_ans` parla di «Knight Commander (300+ Favor)»; il saluto aggiunge «The Order of the» a nomi XML che già iniziano con «Order of the». | Il menu confonde relazione, Favore e rango, e alcuni nomi/ranghi sono obsoleti. |

Le offerte della «bacheca del capitolo» sono oggi salvate con chiavi `order.Id + slot` e aggiornamento per ordine, non per insediamento (`GetOrCreateChapterQuestBoard`). Le quest attive sono cercate per ordine; la consegna prende la prima completata dello stesso ordine senza controllare il capitolo di partenza. Diversi log della quest chiedono invece di tornare al capitolo che l'ha assegnata: questi testi contraddicono la decisione confermata e vanno corretti. Il salvataggio include offerte e tempi della bacheca; una conversione a bacheche per sede richiederebbe migrazione e non fa parte di questa revisione.

## Tre strutture possibili

| Alternativa | Esperienza e scelte | Costo e rischi |
| --- | --- | --- |
| **A. Solo dialogo riordinato** | Nel primo livello del Precettore: «Consegna incarico completato» se disponibile, «Consulta incarichi», «Parlami dell'ordine». Le offerte restano nel dialogo ma si elimina l'hub intermedio quando possibile. | Piccolo intervento e massima continuità con i salvataggi. Rimane il passaggio obbligato dalla sala all'udienza per ogni consegna; il testo lungo della bacheca resta scomodo. |
| **B. Sala capitolare come hub contestuale — raccomandata** | Nel menu della sala compaiono solo le azioni pertinenti: incarichi pronti con titolo e numero, nuovi incarichi, Precettore, armeria e gestione del capitolo. Il dialogo ha comunque una voce esplicita di consegna e conserva carattere, lore, adesione e investiture. | Costo medio: visibilità e premio devono usare la stessa selezione/revalidazione. Con più incarichi pronti serve scelta chiara; un hub troppo pieno diventerebbe un'altra bacheca tecnica. Si può mantenere la bacheca esistente come fallback finché il nuovo percorso è collaudato. |
| **C. Interfaccia Gauntlet dedicata** | Un pannello può mostrare insieme capitolo, pattuglia, stato personale e schede degli incarichi, con consegna e premio chiaramente separati. | Tecnicamente plausibile nello snapshot nativo locale (`GauntletLayer.LoadMovie`, `MapScreen.AddMapView`), ma richiede prefab XML, ViewModel, input/focus, navigazione gamepad, localizzazione, lifecycle della schermata e maggior superficie di compatibilità. Non c'è una UI custom già usata dalla mod. Non giustificata finché non emerge un bisogno che i menu nativi non coprono. |

**Scelta proposta: B.** Risolve l'azione più frequente nel punto in cui il giocatore già si trova, senza trasformare i capitoli in un pannello gestionale obbligatorio. Le informazioni strategiche restano visibili, ma la simulazione prosegue anche senza aprire la sala. L'alternativa C va rivalutata dopo un playtest del percorso B, se la presentazione di incarichi multipli e stato del capitolo rimane poco leggibile.

## Flusso proposto per B

1. **Insediamento → Sala capitolare.** Riga breve con ordine e un segnale di attenzione solo se esiste un incarico pronto o una decisione feudale pendente. Nessuna notifica continua per eventi ordinari della simulazione.
2. **Sala capitolare.** Prima le azioni: «Consegna: [titolo]» per una quest pronta (fino al limite effettivo delle quest attive); «Consulta incarichi disponibili»; «Parla con [Precettore]»; armeria e servizi disponibili; informazioni sulla sede e ritorno. Se non ci sono quest pronte, non compare una voce vuota. Sede, tier, presidio, stato della costruzione e pattuglia sono esposti con parole di gioco, evitando una tabella di bonus tecnici.
3. **Consegna.** Se una sola quest è pronta, la voce porta direttamente al momento di conferma con il Precettore; se sono più di una, la voce mostra prima i titoli tra cui scegliere. Il dialogo ordinario offre in parallelo «Ho completato [titolo]» e non usa «cerco una quest» per il turn-in. Dopo la conferma si mostrano i premi *effettivamente* assegnati, compreso il possibile cap del Favore. Un solo metodo di dominio convalida e completa la quest per entrambi gli ingressi.
4. **Nuovo incarico.** Una lista sintetica con titolo, obiettivo, tempo e premio pertinente; il dettaglio completo compare solo quando il giocatore seleziona l'offerta. Restano visibili il limite di incarichi attivi e il motivo di un requisito non soddisfatto. Il costo in passaggi si misura dal primo ingresso in sala all'accettazione, non contando menu che non offrono una scelta.
5. **Dialogo e lore.** Il Precettore presenta l'identità dell'ordine e le sue attività; la risposta «Parlami dell'ordine» usa il contenuto XML dell'ordine. Stato personale in una voce distinta: l'esterno vede relazione e possibilità di aderire; il membro vede relazione, Favore spendibile, punti/rango e prossimo privilegio. Il GM rimane l'interlocutore per la riconciliazione prevista da D-04; il Precettore non acquisisce quel ruolo per comodità di navigazione.

Esempio di sala quando esiste una quest pronta (testi indicativi, non copy finale):

```text
Sala capitolare — Golden Guard
Presidio: livello 2 · reparto: fanti veterani · incarichi pronti: 1

> Consegna «Convoglio per Epicrotea»
  Consulta incarichi (1/2 attivi)
  Parla con il Precettore
  Armeria dell'ordine
  Informazioni sul capitolo
  Torna all'insediamento
```

La prima voce evita di attraversare hub, bacheca e dettaglio dell'incarico per una consegna. Se non c'è niente da consegnare, scompare; il dialogo conserva comunque la sua voce di report esplicita quando pertinente.

Per diario, notifiche e dettaglio quest usare il senso: «Puoi riferire l'esito a qualsiasi capitolo di [ordine]. Incarico ricevuto a [sede]». Il tracciamento della sede d'origine può restare come indicazione pratica del luogo già noto, purché non sia presentato come unico luogo valido. Non serve aggiungere un elenco o un indicatore per ogni capitolo sulla mappa. La consegna continua a verificare l'ID dell'ordine della sede corrente; i dati della sede d'origine restano utili per il contesto della quest e per i salvataggi esistenti.

### Premi e accessi da rendere veritieri

- **Esterno che accetta:** mostrare relazione con l'ordine e oro previsti; nessuna promessa di Favore o punti rango. L'esatta variazione di relazione attuale è `+6`, da trattare come valore corrente e non come bilanciamento validato.
- **Membro che accetta:** mostrare oro, Favore nominale e punti rango; chiarire che il Favore effettivo può essere limitato dal cap. Il premio dell'incarico accettato deriva dallo snapshot di appartenenza, non dalla condizione al turn-in.
- **Relazione negativa:** spiegare perché i servizi personali sono sospesi; non far sembrare che presidio, produzione e pattuglie si fermino. L'accesso al GM segue la decisione D-04.
- **Progressione:** sostituire titoli/soglie legacy nei testi con il rango numerico e requisiti attivi. Eliminare elenchi statici di premi in dialogo: devono derivare dai dati o restare qualitativi.
- **Consegna multipla:** ogni voce deve puntare a una quest identificata e ancora valida; ricontrollare disponibilità e stato nella consequence. Nessun claim implicito della «prima quest» se il giocatore ne ha scelta un'altra.

## Revisione lore: descrizioni XML contro ruoli approvati

Il confronto usa le descrizioni di `_Module/ModuleData/knighthood_orders.xml` e la matrice D-06 del piano roster; gli equipaggiamenti sono stati osservati in gioco dall'utente, mentre le discrepanze testuali sotto sono un confronto statico. **Regola editoriale proposta:** riscrivere prima i testi per rappresentare i ruoli scelti, senza cambiare equipaggiamento per inseguire una frase vecchia. Ogni descrizione deve dire che cosa difende o persegue l'ordine e come combattono Squire e Knight, senza diventare l'inventario degli slot.

| Ordine | Esito | Direzione per il testo |
| --- | --- | --- |
| Steel Lily | Coerente | Conservare picche a piedi e carica di lancia a cavallo; evitare che diventi la dottrina universale. |
| Iron Rose | Parziale | Distinguere balestrieri appiedati da cavalieri con balestra montata; «tutti montati» è fuorviante. |
| Verdant Oak | Da riscrivere | Squire esploratori a cavallo con giavellotti; Knight fanti con spadone e giavellotti. Non «highland archery». |
| Wild Hunt | Da riscrivere | Squire cavalieri con lancia; Knight arcieri appiedati con arco lungo. Non falx/giavellotti lanciati da cavallo. |
| Silver Wolf | Coerente | Linea di scudi e assalto con ascia/lancia; mantenere l'identità settentrionale. |
| Frost Boar | Parziale | Knight carica con lancia, Squire schermaglia montata con giavellotti; evitare di assegnare la lancia pesante a tutti. |
| Solar Eagle | Coerente | Squire con menavlion a piedi, Knight cavalleria d'urto; il riferimento imperiale è distintivo. |
| Golden Guard | Da riscrivere | Squire balestrieri a piedi, Knight fanti con spatha, scudo e giavellotti. Eliminare «pure couched lancers»; conservare `order_gilded_lance` come ID tecnico. |
| Desert Scorpion | Parziale | Squire lancieri appiedati; Knight arcieri a cavallo con scimitarra. Evitare di attribuire l'arco a tutti. |
| Dune Wind | Da riscrivere | Squire arcieri appiedati con due faretre; Knight schermagliatori a cavallo con giavellotti. La descrizione attuale scambia i ruoli. |
| Steppe Drake | Da riscrivere | Squire con glaive a piedi; Knight cavalleria con sciabola, scudo e giavellotti. Nessuna lancia da carica. |
| Crimson Horde | Parziale | Squire arcieri montati; Knight cavalieri con glaive. Evitare l'immagine di un corpo anche appiedato se non supportata dal roster. |
| Sea Drake | Coerente | Squire scudo/ascia e Knight ascia a due mani/asce da lancio; identità marittima come provenienza e missione. |
| Storm Raven | Parziale | Entrambi montati; descrivere incursioni e difesa delle coste *a terra*, evitando di suggerire combattimento navale simulato. |

Rivedere anche formule fuori dalle descrizioni: la risposta unica del Precettore; il saluto con nome duplicato; «Caledonian songs» nella consegna di qualunque ordine; quest, notifiche, titoli di rango e testo sulle pattuglie. I riferimenti reali come «Celtic», «Bedouin» e «Damascus» nell'XML richiedono una scelta editoriale comune sul tono calradiano; non sostituirli automaticamente con termini inventati. Conservare ID XML e chiavi `{=...}` esistenti quando cambia soltanto il testo; nuovi campi lore soltanto se il singolo `description` non basta davvero. Il catalogo deve rimanere estendibile via XML, senza `switch` sui 14 ID nel dialogo.

## Fattibilità e vincoli per l'implementazione successiva

- **Menu nativi: fattibile.** `CampaignGameStarter.AddGameMenu/AddGameMenuOption` e `AddPlayerLine/AddDialogLine` sono già usati dalla mod. La visibilità condizionale e i testi variabili sono disponibili. Nessuna patch Harmony, sostituzione di GameModel o modifica alla UI vanilla è necessaria per A/B.
- **Apertura diretta del dialogo di consegna: condizionata.** Nel decompilato locale `CampaignMapConversation.OpenConversation` apre la conversazione ma non accetta un nodo iniziale. Per arrivare direttamente alla conferma da una voce del menu occorre instradare il nodo `start` con una condizione e uno stato transitorio legato alla scelta, oppure usare un passaggio nativo equivalente verificato in implementazione. Lo stato transitorio va consumato/azzerato anche se il dialogo viene annullato. Se ciò rende fragile il flusso, la consegna immediata nel menu può usare lo stesso metodo di dominio, mentre il dialogo mantiene l'opzione esplicita.
- **Save/load: fattibile con attenzione.** Il riordino di menu/testi non richiede nuovi campi salvati. I dati persistenti della quest (`ChapterSettlement`, `WasMemberAtAcceptance`, premi) vanno letti e non ricalcolati dal menu. La conversione a bacheche locali o un nuovo stato persistente richiederebbero migrazione e ID `SaveDefiner` nuovi. Nessuna mutazione a semplice apertura del menu.
- **Lifecycle, AI e prestazioni:** i callback del menu leggono stato di capitolo/quest; non devono generare offerte, eroi o pattuglie solo per mostrare un'etichetta. La simulazione AI continua indipendentemente dall'hub. Una lista di massimo tre quest pronte evita scansioni o UI permanente. Ricontrollare transizione insediamento, morte del Precettore/GM, quest scaduta mentre il dialogo è aperto e caricamento di un salvataggio a menu aperto.
- **Compatibilità:** B usa punti di estensione nativi e limita le voci ai menu BKO di città/castelli con capitolo. Non riordina opzioni di altre mod e non presume che il modello attivo sia vanilla. C aggiungerebbe layer/focus e possibili conflitti con altre UI: da validare specificamente se scelta.
- **XML e localizzazione:** `KnighthoodOrder.Description` è già caricato dall'XML come `TextObject`; il dialogo dovrebbe mostrarlo senza codificare i 14 ordini in C#. Evitare interpolazioni che perdono chiavi di localizzazione; i testi dinamici e le descrizioni di moduli aggiuntivi vanno gestiti con fallback leggibile.

Le API native citate sono state lette nello snapshot decompilato locale descritto in `docs/CONTEXT.md` come v1.5.5. In questa analisi non è stata verificata di nuovo la firma degli assembly del gioco né l'uso runtime di una UI Gauntlet custom: l'opzione C resta **condizionata**, non collaudata.

## Sequenza di lavoro proposta

1. **Decisioni minime residue:** confermare B, numero massimo di voci visibili nella sala e tono della lore. La consegna presso qualsiasi capitolo dello stesso ordine è già confermata.
2. **Testi e dati:** fare inventario di ogni stringa di menu/dialogo/quest che nomina premi, rango, unità o sede; sostituire le istruzioni che impongono il ritorno alla sede d'origine; aggiornare le 14 descrizioni XML e usare `order.Description` nel dialogo. Non cambiare statistiche, economia o roster.
3. **Percorso quest:** introdurre un'unica selezione/validazione del claim; creare la voce esplicita nel dialogo e l'azione contestuale nella sala; rendere l'offerta diversa per esterno e membro e coerente con lo snapshot al turn-in. Ridurre hub e ritorni superflui dopo aver mantenuto un percorso di back chiaro.
4. **Stato della sala:** gerarchia breve di azioni, identità dell'ordine, capitolo e presidio; mostrare i dati personali solo se utili al ruolo del giocatore. Mantenere costruzioni nella gestione nativa dell'insediamento e GM distinto dal Precettore.
5. **Collaudo condiviso leggero:** in un salvataggio di prova, l'utente percorre una quest da esterno, una da membro, una consegna con due quest pronte e visita un ordine con ruolo molto diverso (per esempio Verdant Oak o Golden Guard). Conta i passaggi, legge ad alta voce aspettativa e premio, osserva capitolo e truppe; Codex confronta quest ID, canale premio, variazioni di relazione/Favore/rango e anomalie nei log. Verificare anche save/load con quest pronta, senza toccare i salvataggi principali. Il giudizio su leggibilità e identità resta un esito di playtest, non di build.

**Criterio di successo:** dalla sala si riconosce un incarico completato e lo si consegna senza cercare una nuova missione; l'offerta dice il premio che il giocatore può davvero ottenere; un esterno non vede progressione personale falsa; il Precettore e la descrizione distinguono gli ordini secondo i ruoli effettivi. Se l'hub nativo raggiunge questi risultati, la UI custom non aggiunge abbastanza valore da giustificare il costo.
