# Knighthood Orders Framework — visione e decisioni di design

> Aggiornamento: 16/10/2026.
> Questo documento distingue direzione confermata, comportamento presente nel
> codice e questioni aperte. Non autorizza implementazioni.

## 1. Origine e funzione del documento

La mod è nata come porting del sistema di ordini cavallereschi di *Prophesy of
Pendor*. Durante lo sviluppo i sistemi sono stati reinterpretati per integrarsi
con le meccaniche di Bannerlord e migliorare la compatibilità con altre mod.
La specifica del 07/10/2026 descriveva soprattutto la prima implementazione:
le differenze dal codice non erano automaticamente lacune da colmare.
La versione storica resta consultabile nella cronologia Git.

Questo documento conserva la visione e le decisioni attuali. Il vecchio esempio
XML, il catalogo iniziale degli ordini e la roadmap del porting non costituiscono
più il contratto vigente. Note del vault e contesto migrato vanno letti nel loro
contesto storico e confrontati con le decisioni successive.

Le discussioni di design e il brainstorming non diventano automaticamente
richieste di implementazione. Le raccomandazioni dell'audit preliminare restano
proposte, salvo esplicita conferma dell'utente.

## 2. Visione e priorità confermate

1. **Simulazione autonoma:** ordini come istituzioni vive, autonome e riconoscibili
   nella campagna, anche senza interazione del giocatore. Capitoli, effetti sui
   feudi, pattuglie e rapporti con il mondo devono produrre conseguenze comprensibili.
2. **Interazione e progressione:** il giocatore può unirsi agli ordini, contribuire,
   avanzare di rango e ottenere privilegi come truppe ed equipaggiamento. Queste
   attività devono integrarsi con la campagna.
3. **Ordini personalizzati:** fondazione e sviluppo di un ordine del giocatore
   come obiettivo futuro, utilizzando i sistemi esistenti senza duplicarli.

Pendor è un'ispirazione, non un vincolo a riprodurne ogni meccanica. La qualità
prevale sul numero di funzionalità. Le attività devono offrire opportunità e
scelte, evitando ripetizione, obblighi gestionali artificiali e impoverimento
del gameplay vanilla.

Usare *The Art of Game Design* di Jesse Schell come prospettiva su esperienza,
scelte, feedback, equilibrio e iterazione, senza inventare citazioni o numeri di
lenti. Considerare anche semplificazione, rinvio e rimozione, senza preferire
automaticamente soluzioni ibride.

## 3. D-01 — Reclutamento senza conversione (13/10/2026)

**Problema e contesto storico:** la prima specifica prevedeva conversione di
truppe native T5/T6, costi e coda di addestramento; alcune note successive parlavano
invece di reclute di basso livello. Questi riferimenti facevano apparire
l'addestramento come una funzionalità da completare.

**Alternative storiche:** conversione di élite, addestramento di reclute oppure
abbandono della conversione.

**Decisione confermata dall'utente:** la conversione è stata abbandonata per
ragioni di compatibilità, anche con altre mod. Le truppe si reclutano:

- dal capitolo;
- dalla guarnigione, alimentata dal reclutamento automatico settimanale del capitolo.

Non sono richiesti donazione di truppe base, navigazione degli alberi di upgrade
o avvio di una coda di conversione come percorso di reclutamento. Non occorre
scegliere fra conversione di élite e di reclute: entrambe appartengono alla
direzione abbandonata. La mancanza del menu di addestramento non è una lacuna da
colmare per conformarsi alla vecchia specifica.

**Stato:** decisione confermata; nel codice sono presenti requisizioni dal
capitolo e generazione settimanale in guarnigione. Persistono componenti della
vecchia conversione, la cui presenza non implica che vadano completati.

**Limiti della decisione:** non fissa nuovi costi, quote o requisiti; non cambia
le regole native di accesso alle guarnigioni e non decide il destino delle
requisizioni dalle pattuglie attualmente implementate.

Un'eventuale pulizia futura di `TroopResolverService`, `OrderTrainingBatch`,
`TrainingQueue`, attributi e impostazioni di conversione deve verificare utilizzi
residui e compatibilità dei salvataggi. Non è autorizzata da questo aggiornamento;
non si assume che tali componenti siano tutti inerti.

## 4. Sistemi presenti e questioni aperte

La tabella conserva riscontri statici della base iniziale dell'audit, non
risultati di playtest né lo stato aggiornato di ogni intervento dell'altra chat.
Per le decisioni successive e le basi esaminate consultare D-04/D-05/D-06 e i piani.
Riferimenti principali: [comportamento di campagna](Behaviors/KnighthoodOrderCampaignBehavior.cs),
[quest](Quests/KnighthoodOrderQuest.cs) e [edifici](Core/Services/KnighthoodBuildingManager.cs).

| Sistema | Presenza nel codice | Limite o decisione ancora aperta |
| --- | --- | --- |
| Capitoli | Carta, cantiere, livelli, effetti tramite edifici nativi, fondazioni iniziali e valutazione IA. | Requisiti, significato di `IsLandless`/`CanFoundChapter`, affidabilità della fondazione e bilanciamento. |
| Reclutamento dal capitolo | Requisizioni tramite Precettore con rango, costi e quote. | Costi, quote e rapporto con il Favore non sono riconfermati in blocco da D-01. |
| Guarnigione | `ProcessPassiveGarrisonReplenishment` aggiunge settimanalmente truppe entro massimali legati al livello. | Accesso secondo le regole della guarnigione; equilibrio fra difesa locale e prelievi da valutare in gioco. |
| Conversione storica | Resolver, dati persistenti e processamento dei batch; non è stato trovato il percorso ordinario che avvia l'addestramento. | Meccanica abbandonata: non completare il percorso per conformarsi alla vecchia specifica. |
| Pattuglie | Generazione dai capitoli di livello 3 e compagnie erranti; movimento, rifornimenti e sostituzioni. | Autonomia effettiva e impatto sulla campagna da collaudare. |
| Requisizioni sul campo | Trasferimento di soldati dalle pattuglie al giocatore. | Percorso presente ma non chiarito da D-01; nessuna rimozione automatica. |
| Favore e ranghi | Il rango deriva dal saldo di Favore, speso anche per privilegi; cerimonie di investitura. | Significato del Favore, regressione dopo acquisti e ruolo delle donazioni da discutere. |
| Relazioni | Gran Maestri come Hero, relazione, requisiti di fondazione, premi e penalità. | Rapporto personale, rapporto con l'ordine e appartenenza feudale da distinguere. |
| Quest, battaglie e tornei | Sette famiglie di incarichi e ricompense per eventi della campagna. | Sovrapposizioni, ripetizione, cooldown, validità dei bersagli e cumulo dei premi. |
| Armeria | Equipaggiamento definito in XML e acquisti legati al rango. | Interazione con la progressione e utilità delle ricompense da valutare. |
| Assedi e conquista | Aiuti difensivi, degrado/distruzione, conferma o espulsione e compagnie di esiliati. | Coerenza fra conseguenze narrative, risorse e appartenenza dei party. |
| Rivalità | Caricamento XML e preferenze AI di ingaggio. | Non provano combattimenti fra ordini dello stesso regno; `penalty` non ha una semantica operativa definita. |
| Ordine personalizzato | Obiettivo futuro; non è stato individuato un percorso completo di fondazione personalizzata. | Regole e priorità da definire senza estendere automaticamente il perimetro. |

## 5. XML e compatibilità

I contenuti degli ordini devono restare configurabili tramite XML. L'obiettivo è
separare le definizioni dalla logica del framework e usare i formati nativi per
le truppe. Il roster modulare 1..N resta un obiettivo della specifica storica,
non una capacità universale già verificata.

Riferimenti correnti:

- [Definizioni degli ordini](_Module/ModuleData/knighthood_orders.xml).
- [Definizioni native delle truppe](_Module/ModuleData/spnpccharacters.xml).
- [Loader e parser](Core/Services/KnighthoodOrderManager.cs).
- [Decisione XML sulle rivalità](../docs/XML_RIVALRIES.md).

Questi file non costituiscono ancora un contratto perfettamente allineato:
esistono attributi non consumati o divergenti dal parser, assunzioni sui primi
due elementi del roster e abilità legate a ID nel codice. Leggere un attributo
non prova che esso abbia un effetto di gameplay.

La compatibilità con sub-mod e total conversion è un obiettivo da verificare,
non una garanzia. Abbandonare la conversione riduce il vincolo agli alberi delle
truppe native, ma non dimostra la compatibilità dell'intera mod. Analogamente,
`SyncData` e identificativi stringa non garantiscono che rimuovere un modulo
da un salvataggio sia sicuro.

## 6. Rapporto con il piano di consolidamento

Il [piano di consolidamento](../docs/DEVELOPMENT_PLAN.md) resta una proposta
tecnica da leggere alla luce delle decisioni successive.

La sequenza attuale è nella [roadmap delle milestone](../docs/FEATURE_MILESTONES.md).
Il [piano interazioni e progressione](../docs/PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md)
registra le decisioni D-04, i default di collaudo e le parti ancora condizionate.

**D-01 supera la fase 4 «Conversione truppe / addestramento» del piano:** il
percorso non va implementato. Anche i richiami al collegamento dei parametri di
conversione devono essere riesaminati come residui della direzione abbandonata,
non trasformati automaticamente in funzionalità operative. Il piano non viene
riscritto da questo aggiornamento della specifica.

Le decisioni successive su autonomia, fondazione, effetti, reclutamento e
pattuglie sono raccolte nel [piano dei capitoli autonomi](../docs/AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md).
Il significato del Favore e il ruolo delle quest sono aggiornati da D-04;
restano aperti i dettagli indicati nei piani e il bilanciamento da collaudare.
Le altre proposte dell'audit
non sono automaticamente confermate. La vecchia roadmap in quattro fasi del
porting non rappresenta più lo stato o la sequenza di lavoro attuali.

### D-02 — Decisioni sull'autonomia (13/10/2026)

- Nuove carte limitate per clan: tier 3 = 1, tier 4 = 2, tier 5–6 = 3;
  capitoli e cantieri posseduti contano, anche quelli acquisiti. Le acquisizioni
  possono superare il limite, ma impediscono nuove carte; stessa regola per IA.
- Costruzione esclusivamente nativa. Carta IA porta il progetto tier 1 in cima
  alla coda; tier 2/3 seguono la selezione casuale nativa. Superare il contributo
  aggiuntivo al cantiere dopo diagnosi del blocco osservato nei test precedenti.
- Eliminare bonus diretti a lealtà e prosperità; sicurezza +0,5/+1/+1,5.
  Mantenimento da valutare in gioco, iniziando dai costi esistenti.
- Produzione e cap globali MCM, uguali per tutti gli ordini. Default per tier:
  Bulwark 2/2/3 a settimana con cap 15/22/30; cavalieri 0/1/2 con cap non
  applicabile/15/20. Sono punti di partenza da collaudare.
- Una pattuglia territoriale per capitolo tier 3: difesa dei villaggi legati,
  attacchi sostenibili e sostegno agli alleati. Rientro per viveri, prigionieri
  e recupero; capacità propria di rimpiazzo percentuale alla sede, senza
  prelievi dalla guarnigione. Rifornimento astratto compreso nel mantenimento.
- Perdita della pattuglia implica tempo di ricostituzione. Assedio impedisce
  nuove uscite e recupero/rifornimento dalla sede. Nessun autoscaling ai banditi
  delle impostazioni Sandbox; parametri di pattuglia configurabili MCM.
- Capitolo conservato tier 3: pattuglia passa al nuovo proprietario. Perdita,
  espulsione o degrado della sede sotto tier 3: superstiti diventano erranti,
  conservando roster, con sostentamento ma senza rimpiazzi. Erranti neutrali
  verso i regni, ostili a banditi/disertori e alle sole compagnie erranti rivali.
- Debug attivabile da MCM con log recuperabili per analizzare i test.

**Stato:** scelte di design confermate, non ancora implementate da questa chat.
Il piano distingue regole, default di test, passaggi tecnici e decisioni residue.
Donazioni che influenzano il recupero restano un'idea futura; le interazioni del
giocatore vengono dopo la base autonoma. Il decompilato corrisponde all'installazione
attuale secondo conferma dell'utente, senza un nuovo controllo degli hash in questa chat.

### D-03 — Organizzazioni erranti e successione (13/10/2026)

- Un clan tecnico indipendente per ordine, condiviso dagli erranti, senza flag
  ribelle o bandito. Un Gran Maestro istituzionale fuori dai roster; nessun
  capitano eroe richiesto alle compagnie. Territorialità delle pattuglie
  del capitolo resta legata al patrono del feudo.
- Alla morte del GM, nuovo eroe nello stesso clan con nome diverso, stesse
  statistiche e stessa relazione dell'ordine con il giocatore. Nessun soldato
  nuovo e nessuna ricostituzione delle compagnie legata alla successione.
- Nuove campagne: non serve migrare i clan erranti della precedente struttura.
  Salvataggio e caricamento della nuova struttura devono comunque funzionare.
- Estendere logger MCM/JSONL e comandi esistenti con ispezione delle organizzazioni,
  validazione delle invarianti e morte mirata per test.

**Stato:** design confermato; analisi statica supporta BeforeHeroKilledEvent come
punto di successione prima della distruzione nativa del clan. HeroKilledEvent
serve al controllo post. La rappresentazione resta condizionata alle prove
runtime, senza implementazione di questa decisione nella chat di design.

Il [piano organizzazioni e successione](../docs/ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md)
riporta evidenze, API, fasi, log/comandi proposti e test. Sostituisce le ipotesi
di clan per compagnia, capitano combattente e migrazione degli erranti.
Età del nuovo GM e dettagli di copia dei dati di sviluppo sono proposte tecniche
nel piano; la relazione confermata è quella col giocatore, non tutte le relazioni
personali del predecessore.

### D-04 — Relazioni, adesione e progressione (14/10/2026)

- Relazione unica per ordine, condivisa dai capitoli e rappresentata dal GM.
  Relazione negativa blocca i servizi personali, senza spegnere la simulazione
  del capitolo o modificare l'accesso nativo alla guarnigione.
- Adesione esplicita a un ordine alla volta: default tier clan 2 e relazione 10.
  Fondazione senza obbligo di adesione: default relazione 0. Requisiti negli
  XML degli ordini; possesso, costi della carta e limite dei capitoli per tier
  del clan restano. Sicurezza minima e altri gate storici vanno riesaminati.
- Udienza al GM anche da esterno/con relazione negativa. Riconciliazione solo
  dal GM: negative riportate a 0, nessun Favore o punto rango, positive
  conservate. Prezzo, condizioni e pace diplomatica ancora da decidere.
- Dieci ranghi numerici, dal rango 1 all'adesione; punti rango separati dal
  Favore spendibile. Acquisti non retrocedono. Nessun titolo di GM assegnato
  automaticamente al giocatore di rango 10.
- Favore con cap del saldo e assegnazione settimanale crescenti col rango.
  Incarichi di capitolo per membri danno punti e Favore; per esterni danno
  relazione senza progressione. Incarichi del GM danno relazione, non Favore
  o punti. Fissare il canale e l'appartenenza all'accettazione.
- Punti rango continuano a crescere al cap del Favore; niente riserva nascosta
  per le eccedenze. Guadagno passivo non attribuisce punti rango.
- Bulwark reclutabili dal rango 2. Cavalieri rango 4/tier capitolo 2 è un default
  di test; sblocchi dell'armeria distribuiti su alcuni ranghi. Primo collaudo
  delle requisizioni senza quote stagionali, preservando cap/produzione MCM
  della guarnigione, costi in Favore/oro e requisiti di rango/tier.
- Battaglie senza Favore automatico. +3/-3 relazione una volta per ordine
  soltanto per partecipazione a scontro originato da un errante contro un
  errante rivale; non per mera presenza come rinforzo in battaglie di terzi.
  Ricompense quest separate dalla regola di intervento.
- Scelta libera del lato desiderata anche con relazione negativa o neutra,
  ma condizionata a verifica degli incontri e della compatibilità. Aggressione
  personale degli erranti rinviabile; non introdurre guerre globali implicite.

**Stato:** direzione confermata; il codice esaminato a `683a1d4` conserva rango
da saldo, quote e premi esterni. Non implementato da questa chat. Tabelle di
soglie, cap, guadagni ridotti e sblocchi nel piano sono default da collaudare,
non prova di bilanciamento. Restano da decidere uscita/espulsione/rientro,
passivo con relazione negativa, decime, requisizioni/comandi alle pattuglie,
penalità di aggressione e bersaglio reale delle quest rivali.

Questa decisione supera i riferimenti storici a Favore = rango e ai premi
automatici, ma non autorizza modifiche al codice, XML distribuiti o vault.

### D-05 — Identità visiva degli ordini (14/10/2026)

- Colori e simbolo specifici per ordine, configurabili XML; prima versione con
  elementi nativi semplici. La milestone è anticipata per rendere più leggibili
  i test di autonomia, rivalità, conquiste e trasformazioni.
- Stessa identità per organizzazione, pattuglia territoriale ed errante.
  Conquista e perdita del capitolo non cambiano lo stendardo dell'ordine;
  appartenenza politica e indicatori diplomatici restano quelli previsti.
- Nessun eroe aggiunto ai roster per mostrare una bandiera. Nome della compagnia
  distingue stato territoriale/errante; nessun nuovo sistema di reputazione.
- Contratto proposto: nodo Banner con codice nativo completo come unica fonte
  di colori/simboli. Palette iniziale proposta per tutti i 15 ordini nel
  [piano stendardi](../docs/ORDER_BANNERS_IMPLEMENTATION_PLAN.md).

**Stato:** decisione confermata sulla direzione visiva, formato e palette ancora
proposte. Native supporta CustomBanner e la targhetta legge il Banner del party;
la bandiera fisica sulla mappa usa anche LeaderHero.ClanBanner e richiede una
verifica separata per compagnie senza capitano. I colori sono presenti nel
catalogo installato v1.5.5; gli ID delle figure vanno confermati visivamente.
Nessuna implementazione, modifica agli XML distribuiti o prova in gioco qui.

### D-06 — Roster, equipaggiamento e armerie (15/10/2026)

- Catalogo distribuito di 14 ordini, due per cultura: Steel Lily e Iron Rose
  restano per Vlandia, Ebon Falcon esce dal catalogo. Nessun limite di due ordini
  imposto dal framework ai moduli aggiuntivi.
- Nomi visualizzati Squire e Knight; Gilded Lance diventa Golden Guard.
  Conservare gli ID esistenti, inclusi `*_bulwark` e `order_gilded_lance`.
  Testi inglesi; localizzazione completa successiva.
- Dopo il primo test degli equipaggiamenti: un solo set di equipaggiamento per
  ciascun Squire/Knight, senza varianti casuali; conservare le dotazioni multiple
  di giavellotti, asce e faretre dove previste.
- Scudieri veterani sopra i regolari massimi nel proprio ruolo; cavalieri sopra
  le élite nobili, con ruoli distinti e debolezze riconoscibili. Matrici di ruoli,
  skill, munizioni e cavalcature nel piano; sei skill d'arma non nulle e Mariner
  per i due ordini nordici quando disponibile.
- Armi distintive più forti e armature BKO rinforzate con modelli nativi.
  Equipaggiamento degli scudieri e pezzi secondari selezionati dai contenuti nativi.
- Armerie distribuite con soli oggetti esclusivi BKO; offerte native ancora
  ammesse dal framework per gli XML dei moduli aggiuntivi.
- Rimuovere l'assegnazione speciale BKO di deflessione ai cavalieri e Precettori
  Verdant Oak. Preservare il perk vanilla e capacità assegnate da altre mod.
- Esclusivi normalmente dalle armerie: `is_merchandise="false"`, accettando anche
  l'esclusione dal loot ordinario. Dopo l'acquisizione uso, cessione e vendita
  secondo le regole native, senza restrizioni di appartenenza.
- Valore base XML 1; prezzi di armeria separati. Fusione vanilla mantenuta,
  inclusa la possibilità di recuperare materiali: non è una chiusura di tutte
  le opportunità economiche della forgiatura.
- Armeria per rango numerico, stesso accesso in qualsiasi capitolo completato,
  senza tier aggiuntivo per gli oggetti. Munizioni dal rango 3, armi dal 5,
  elmi dal 6, armature dal 7; prezzi e soglie accettati come default di playtest.
  Reclutamento e produzione/cap della guarnigione restano distinti e invariati.

**Stato:** decisioni di design registrate nel
[piano roster ed equipaggiamento](../docs/ORDER_ROSTER_EQUIPMENT_IMPLEMENTATION_PLAN.md).
Il codice esaminato a `6033199` contiene già progressione numerica e stendardi,
ma ancora 15 ordini, vecchi roster e requisiti di armeria basati sull'enum legacy.
I passaggi tecnici, i log/comandi e la matrice di test sono pianificati, non
implementati da questa chat. Valori di combattimento, prezzi e tempi di acquisto
non sono ancora validati nel design.

Le decisioni su offerte native e deflessione sono state confermate dall'utente:
catalogo esclusivo e rimozione dell'assegnazione speciale. Non sono ancora
implementate nella base esaminata; il piano include i controlli di regressione.
Ricette con parti nascoste, ricarica montata e contenuti nordici opzionali richiedono
verifica runtime. Questa registrazione non autorizza coding o deploy.

### D-07 — Revisione dopo i primi playtest (16/10/2026)

**Aggiornamento implementazione, 16/10/2026:** realizzati i contenuti e il codice
del piano su richiesta dell'utente, preservando il lavoro locale. Build e test
offline eseguiti; visibilità UI/Favore, AI, save/load, compatibilità e bilanciamento
richiedono ancora collaudo in gioco. Nessun deploy. Il
[resoconto tecnico](../docs/PLAYTEST_FOLLOWUP_IMPLEMENTATION_RESULTS.md)
aggiorna lo stato storico riportato a fine decisione senza confondere
implementazione e validazione del design.

- Dotazioni speciali degli ordini anche per armi secondarie, munizioni e armi
  da lancio; supera la scelta D-06 dei pezzi secondari nativi. Potenziamenti da
  calibrare per ruolo; riduzione del divario arcieri/fanteria da verificare in
  gioco. Cavalli e bardature restano quelli attualmente definiti, con gli stessi
  ID e statistiche: nessuna nuova definizione o variante BKO per questi slot.
- Banda della quest con sole truppe bandite della cultura dell'insediamento
  d'origine e dimensionamento rispetto al party del giocatore, con minimo e
  massimo. Default di test confermati: target 80% della forza, 15–80 banditi,
  massimo 25% esperti. Valutare una volta all'accettazione il solo party principale,
  inclusi eroi e feriti come recuperati, esclusi prigionieri e non combattenti.
  Area locale equivalente a 6 ore di percorso terrestre alla velocità di
  riferimento fissa, confine esterno di 8 ore per inseguimenti. Nessun ingresso
  volontario nei rifugi, respawn o rimpiazzo: dopo la sconfitta restano i superstiti.
- Armeria e reclutamento separati, con schermate custom BKO ispirate a quelle
  native e transazioni dedicate a oro/Favore/requisiti. Nessuna sostituzione
  globale dei servizi vanilla. Precettore come referente del reclutamento quando
  disponibile, altrimenti nessun referente obbligatorio.
- Armeria: catalogo a sinistra, personaggio/compagni al centro, dettagli e
  riepilogo a destra. Nessun inventario personale trasferibile o vendibile;
  soltanto acquisti. Oggetti/truppe futuri visibili con lucchetto e spiegazione
  dei requisiti. Selezione e conferma distinte, annullamento senza effetti.
- Mantenere requisiti di rango/tier separati nel reclutamento; l'armeria resta
  per rango in qualsiasi capitolo completato, senza un nuovo requisito di tier.
  Nessuna nuova produzione, scorta, quota o conversione implicita nella nuova UI.
- Menu e riepiloghi più diretti, rimozione del contenitore “Order Logistics”,
  adesione con risposta esplicita del Precettore e rango iniziale 1 conservato.
  Correggere etichette duplicate delle offerte e indicatore del Favore assente.
- Confermati pacchetti di reclutamento correnti (2 Squire / 1 Knight), prezzi
  iniziali conservati e avviso con conferma per superamento della capacità party.
  Cataloghi consultabili anche da esterni/con servizi sospesi, transazioni
  subordinate ai requisiti. Acquisti nell'inventario, anteprima senza auto-equip.
  Nuovi oggetti personali offerti in armeria: munizioni rango 3, armi/scudi 5,
  elmi/protezioni secondarie 6, corpo 7; nessuna nuova offerta cavalli/bardature.

**Stato:** direzione e decisioni residue confermate, con default di playtest nel
[piano di revisione](../docs/PLAYTEST_FOLLOWUP_IMPLEMENTATION_PLAN.md) richiesto
dall'utente. I problemi di leggibilità e combattimento sono riportati dai suoi
test; la pianificazione contiene riscontri statici e ipotesi tecniche, non nuove
prove runtime o implementazioni. Supera i vecchi percorsi UI dei due servizi,
non il resto di D-04/D-06. Il riequilibrio non è validato dalla sola dotazione.

### D-08 — Servizi BKO con presentazione vicina alle schermate native (16/10/2026)

- Armeria e reclutamento devono seguire la struttura visiva e il flusso delle
  schermate native mostrate dall'utente: catalogo/slot, tableau del personaggio
  dove utile e riepilogo della selezione. Evitare pannelli comparativi e funzioni
  decorative aggiunti dalla UI BKO.
- Mostrare soltanto le informazioni necessarie alla decisione: costo in oro e
  Favore, requisiti, quantità e totale. L'anteprima dell'armeria resta visiva;
  non richiede un confronto numerico personalizzato.
- Gli slot di reclutamento per visita dipendono da rango e tier del capitolo,
  secondo il modello di disponibilità progressiva del reclutamento vanilla.
  Le requisizioni mantengono i requisiti e i costi per ruolo già definiti in XML.
- Regola iniziale implementata da collaudare: Rank 2 apre 1 slot e se ne apre
  uno aggiuntivo ogni due ranghi; il tier 1/2/3 limita il totale rispettivamente
  a 1/3/5 slot. Ogni slot selezionato rappresenta un pacchetto XML, quindi un
  pacchetto Squire contiene due soldati e uno Knight ne contiene uno. Il limite
  vale per visita, senza quota stagionale o modifica alla guarnigione.

**Stato:** preferenza sulle schermate e sul modello a slot confermata dall'utente;
la cadenza numerica e i massimali sono valori iniziali implementati, da collaudare
e bilanciare. Il gioco non è stato avviato dopo questo aggiornamento.

### D-09 — Consolidamento servizi, rimozione del Favore e ruolo del Rango 10 (20/10/2026)

- **Rimozione del Favore:** Favore rimosso dal ciclo di gioco e dalle transazioni
  per semplificare il gameplay e consentire il riuso diretto delle schermate
  native del gioco. Gli sblocchi di armeria e truppe avvengono esclusivamente
  tramite il Rango di progressione nell'Ordine.
- **Riuso Schermate Native:** L'armeria utilizza l'`InventoryState` nativo in
  modalità Trade, mentre il reclutamento adotta il `RecruitmentPopup` Gauntlet nativo.
- **Costi di Reclutamento:** Il costo adotta il modello salariale e di reclutamento
  nativo del gioco, permettendo l'applicazione coerente dei perk del giocatore
  (con cavalieri che superano i 1000 denari).
- **Quote Stagionali:** La quota stagionale su 21 giorni, differenziata per
  Scudieri e Cavalieri e crescente con il Rango, è confermata come strumento
  di bilanciamento primario per prevenire prelievi eccessivi di truppe d'élite.
- **Nessun titolo di Gran Maestro al Giocatore:** Il giocatore di Rango 10 viene
  investito come *Alto Paladino* (*High Paladin*), il rango marziale più nobile
  e campione supremo della confraternita. Il Gran Maestro rimane l'autorità
  istituzionale autonoma e distinta alla guida dell'Ordine.

**Stato:** decisioni di design confermate dall'utente. Corretti i testi dell'investitura
al Rango 10 nel codice e nella localizzazione.

### D-10 — Revisione e sobrietà dei testi di gioco (Carta di tono BKO) (29/10/2026)

Revisione sistematica dei testi EN e IT (Batch 1–5: menu/UI, dialoghi/lore, quest, nomi ordini/truppe/oggetti, impostazioni MCM) per eliminare verbosità, iper-solennità, tutorial mascherati e incongruenze di registro, secondo la carta di tono approvata:

- **D-Testi-1 — Fatti intoccabili:** Numeri, quantità, giorni, costi in denari, punti rango, logica e condizioni di sblocco sono preservati al 100%. EN e IT esprimono esattamente gli stessi fatti; nessun placeholder `{VAR}` rimosso o alterato.
- **D-Testi-2 — Registro sobrio e asciutto:** Flavour controllato nei dialoghi (massimo 1 termine formale/alto per battuta, "voi" uniforme nei parlanti BKO verso il giocatore e tra cavalieri). Zero termini alti o arcaismi in UI, menu, log del diario e notifiche.
- **D-Testi-3 — Zero esclamazioni e niente formule di chiusura:** Punti esclamativi (`!`) completamente rimossi da notifiche, quest log e interfacce. Eliminate formule di chiusura posticce e dialoghi del Precettore che elencano elenchi puntati con trattini o tutorial mascherati (rimandati ai tooltip di interfaccia).
- **D-Testi-4 — Nomi corti di ordini, truppe e armeria:**
  - Nomi oggetto: schema asciutto `{Tipo breve} {di/del Simbolo}` (IT) / `{Simbolo} {Tipo breve}` (EN), eliminando prefissi pomposi ("Antica", "Benedetta", "Leggendaria") e suffissi "da Scudiero"/"da Cavaliere" di default.
  - Suffisso minimo `(Scudiero)`/`(Cavaliere)` (e `(Squire)`/`(Knight)`) limitato esclusivamente alle collisioni di equipaggiamento native tra scudiero e cavaliere dello stesso ordine all'interno dell'armeria (0 duplicati complessivi su 283 oggetti).
  - Descrizioni ordini ridotte a 1 singola frase di chiara identità tattica.
- **D-Testi-5 — Allineamento e pulizia localizzazione:**
  - Risolti gli ID orfani e mancanti (`bko_gm_generic`, `bko_outlaw_quest_name`, normalizzazione prefissi `[Ordini Cavallereschi]`).
  - Sostituito il blocco MCM: eliminati i 18 ID obsoleti del vecchio naming e mappati 1:1 tutti i 47 ID attuali di `KnighthoodOrderSettings.cs` in italiano e con default EN sobri.
- **Esclusioni note e confermate:**
  - Titoli EN hardcoded nel comando cheat `ForceStartQuest` (`KnighthoodOrderCampaignBehavior.cs:1373-1399`): lasciati invariati su decisione dell'utente in quanto perimetro solo debug.
  - Retroattività salvataggi: i testi di titoli/descrizioni delle quest già attive nei salvataggi in corso rimangono persistiti nei campi `_customTitle`/`_customDescription` fino alla loro conclusione; la riscrittura si applica a tutte le nuove attivazioni.

**Stato:** implementato e verificato staticamente (compilazione BUTR verde, 0 warning, placeholder e ID 1:1, 0 collisioni nomi). Collaudo in gioco della lingua italiana (Step 5) predisposto.

## 7. Riferimenti tecnici ed evidenze

- [Progetto](Bannerlord.KnighthoodOrders.csproj): BUTR SDK `1.1.0.124`, target
  `net472`, C# 10. Il dual-target citato nella prima specifica non è implementato.
- [Versione dichiarata](supported-game-versions.txt): `v1.5.7` (allineata a installazione locale e decompilato `d652587`). Verificare quando
  necessario la corrispondenza con gioco installato e snapshot decompilato.
- Decompilati: `C:\code\M&B_Bannerlord_Decompiled\decompiled`, solo lettura.
- [Contesto storico](../docs/CONTEXT.md).

Distinguere sempre **implementato**, **verificato staticamente**, **collaudato
in gioco** e **validato nel design**. Questo aggiornamento registra una decisione
dell'utente e riconcilia la documentazione con l'analisi del codice; non include
modifiche al comportamento, build o nuovi test in gioco.
