# Piano — relazioni, adesione, ranghi e Favore

Data: 14/10/2026. Base: `main`, commit `683a1d4`.
Stato: piano richiesto dall'utente, senza implementazione C#/XML o deploy.

Riferimenti: [milestone](FEATURE_MILESTONES.md),
[specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md),
[autonomia](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md),
[organizzazioni e successione](ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md).
Il codice successivo dovrà essere ricontrollato prima di eseguire il piano.

## 1. Esperienza e perimetro

Il giocatore può patrocinare un ordine senza aderire; l'adesione apre una
carriera e privilegi personali. Gli ordini continuano a esistere e operare
senza il giocatore. Il rango rappresenta servizio accumulato, il Favore un
sostegno spendibile, la relazione la fiducia dell'ordine. Nessun acquisto
abbassa il rango e nessun obbligo periodico viene aggiunto per mantenerlo.

Il piano copre M2/M2-R, M3/M3-P e M4 della roadmap, con fasi separabili.
Include solo il consolidamento quest indispensabile alla nuova economia.
Stendardi, ordini personalizzati, nuove missioni, donazioni logistiche e
aggressione personale degli erranti sono esclusi. Il sottopiano sulla scelta
del lato è condizionato alla verifica della compatibilità.

## 2. Decisioni confermate

### Relazione, accesso e patronato

- Una relazione per ordine, rappresentata dal GM e condivisa tra tutti i suoi
  capitoli. Nessun valore separato per ogni sede. Preservarla nella successione.
- Adesione: tier clan minimo 2, relazione minima 10, requisiti configurabili
  per ordine negli XML. Un solo ordine attivo; appartenenza esplicita.
- Fondazione: relazione minima 0; non richiede adesione. Restano possesso,
  carta a pagamento e limiti per clan: tier 0–2 nessuna carta, 3 una, 4 due,
  5–6 tre. Cantieri e capitoli acquisiti contano; conquiste possono superare il
  cap senza consentire altre carte. Questi limiti sono comuni, non per ordine.
- Con relazione negativa i servizi del capitolo sono bloccati. Non spegnere
  edificio, produzione, pattuglia o accesso nativo alla guarnigione.
- Udienza al GM anche con relazione negativa e senza possedere un capitolo.
  Usare una sede culturale/originaria dell'ordine, senza subordinare il recupero
  alla visita al capitolo bloccato. Il GM istituzionale non diventa capitano.
- Riconciliazione soltanto col GM: da relazione negativa a 0, nessun Favore o
  punto rango. Non abbassare una relazione già positiva; niente acquisto
  ripetibile di relazione positiva tramite donazioni.
- Dopo la riconciliazione, fiducia tramite incarichi e interventi eleggibili
  negli scontri fra erranti. Missioni del GM, se disponibili, danno relazione,
  non progressione. Non creare automaticamente una nuova famiglia di quest.

### Progressione e privilegi

- Esterno = nessun rango; adesione = rango 1; dieci ranghi numerici fino a 10.
  Non attribuire al rango 10 il titolo o il potere del GM istituzionale.
- Punti rango accumulati con incarichi del capitolo svolti come membro;
  separati dal Favore. Spese non li riducono. Retrocessione/espulsione richiedono
  una decisione dedicata, non derivano da un acquisto.
- Favore spendibile, riserva massima per rango e assegnazione settimanale
  crescente. Missioni e assegnazione usano lo stesso cap; niente riserva nascosta
  o credito eccedente. Rango 1 non riceve automaticamente il massimale pieno.
- Incarico del capitolo per esterno: relazione, senza Favore/punti rango.
  Per membro: relazione, Favore e punti rango. Conservare le ricompense native
  in oro; «solo relazione» distingue le metriche dell'ordine, non abolisce l'oro.
- Fissare canale e condizione di appartenenza all'accettazione. Non aderire
  prima della riscossione per convertire una missione da esterno in servizio.
- A riserva piena gli incarichi continuano a dare punti rango; mostrare il
  Favore ottenibile effettivamente. Il passivo non assegna punti rango.
- Bulwark dal rango 2, capitolo almeno tier 1. Rango e tier sono requisiti
  separati; gli oggetti dell'armeria restano contenuti XML.
- Primo collaudo delle requisizioni dal capitolo senza quote stagionali,
  conservando costo in Favore/oro e gate di rango/tier.
- Produzione e cap della guarnigione invariati, globali MCM: T1 2 Bulwark /
  cap 15, nessun cavaliere; T2 2+1 / cap 22+15; T3 3+2 / cap 30+20 a settimana.
  Perdita/prelievo libera posti. Nessuna condivisione col saldo di Favore.

### Battaglie

- Niente Favore automatico per una battaglia.
- La regola di intervento vale solo quando l'iniziatore originario è un errante
  dell'ordine A e il bersaglio originario un errante dell'ordine rivale B.
- +3 relazione all'ordine aiutato, -3 all'altro, una sola volta per ordine e
  scontro, anche se più compagnie partecipano. Non subordinare tutto alla
  vittoria, né imporre uccisioni personali. Richiedere una partecipazione reale,
  non la semplice visita al menu dell'incontro.
- Nobile contro banditi, nobile contro ordine, pattuglia territoriale o errante
  aggiunto come rinforzo non rendono eleggibile uno scontro nato altrimenti.
- Ricompensa quest separata; non attribuire un +3 al mandante per il solo
  attacco del giocatore al bersaglio. Aggressione diretta ha una politica distinta.
- Scelta esplicita di entrambi i lati desiderata anche con relazione neutra o
  negativa. L'utente consente di rinviare interventi troppo complessi; priorità
  al recupero della relazione e alla compatibilità.

## 3. Default di collaudo, non bilanciamento validato

Queste soglie/risorse provengono dalla proposta discussa, con guadagni ridotti.
Le regole sono confermate; i numeri restano una base iniziale modificabile.
Non aumentare arbitrariamente le ricompense per riempire tutti i dieci ranghi.

| Rango | Punti rango totali | Cap Favore | Favore/settimana | Sblocco proposto |
| --- | ---: | ---: | ---: | --- |
| 1 | 0, adesione | 25 | 1 | Prima armeria, nessuna truppa |
| 2 | 25 | 40 | 1 | Bulwark, capitolo tier 1+ |
| 3 | 60 | 55 | 2 | Capacità maggiore |
| 4 | 100 | 70 | 2 | Cavalieri, capitolo tier 2+ |
| 5 | 150 | 90 | 3 | Fascia intermedia dell'armeria |
| 6 | 210 | 110 | 4 | Capacità maggiore |
| 7 | 280 | 130 | 5 | Corazze prestigiose |
| 8 | 360 | 150 | 6 | Capacità maggiore |
| 9 | 450 | 175 | 7 | Ultima fascia dell'armeria |
| 10 | 550 | 200 | 8 | Massima capacità, nessun comando istituzionale implicito |

| Impegno dell'incarico | Punti rango proposti | Favore proposto |
| --- | ---: | ---: |
| Breve / poco rischioso | 15 | 8 |
| Ordinario | 25 | 15 |
| Impegnativo / rischioso | 40 | 25 |

La riduzione riguarda il Favore. Abbassare anche i punti rango allungherebbe
la carriera: non farlo incidentalmente. Classificare le sette quest per durata,
rischio e costo reale prima di applicare le fasce; il solo nome del tipo non
dimostra la difficoltà. Le fasce non autorizzano nuove missioni.

Con prezzi correnti dei dialoghi, 2 Bulwark = 25 Favore e 1 cavaliere = 35;
armeria configurata circa 20–55, corazze 85–95, elmi 110–120. Al rango 10,
solo passivo: circa 4,4 settimane/cavaliere; con 200 Favore, 5 cavalieri e
25 Favore residuo. Oro e tier restano necessari. Cap limita il burst, guadagno
limita il flusso: le missioni ripetibili possono ancora sbilanciare l'economia.

## 4. Evidenze del codice corrente e divergenze

Percorsi della mod relativi a `Bannerlord.KnighthoodOrders/`.

| Riscontro statico | File e simbolo | Conseguenza per il piano |
| --- | --- | --- |
| Rango da saldo, cinque stati, set_rank modifica Favore. | `Behaviors/KnighthoodOrderCampaignBehavior.cs`: GetPlayerOrderRank, SetPlayerRank, GetMinFavorForRank; `Core/Models/OrderEnums.cs`. | Separare modello e tutti i consumer, non soltanto cambiare le soglie. |
| AddOrderFavor limita solo a zero. | Stesso behavior: AddOrderFavor / SetOrderFavor. | Cap, motivazione del premio e spesa atomica centralizzati. |
| GM già creato in sede culturale, clan e successione persistenti. | EnsureOrderOrganization, GetRegisteredGrandmaster, OnBeforeHeroKilled / OnHeroKilled. | Riutilizzare l'organizzazione, senza duplicare eroi per l'udienza. |
| Fondazione personale controlla tier XML, sicurezza, relazione, costi e cap; IA usa propri filtri. | GetPlayerCharterRequirementFailures, GrantCharter, ProcessAiChapterEvaluation. | Applicare nuova soglia e distinguere gate territoriali, personali e valutazione IA. GrantCharter da solo non ricontrolla tutti i gate personali. |
| MinRelation default 15; mancano requisiti di adesione. | `Core/Models/FoundingRequirements.cs`, `KnighthoodOrder.cs`; `Core/Services/KnighthoodOrderManager.cs`: ParseFoundingRequirements. | Nuovo modello/parser membership, default fondazione 0 e XML distribuiti allineati. |
| Cap guarnigione e limiti carte già separati. | GetChapterCardLimitForClan, ProcessPassiveGarrisonReplenishment; `Settings/KnighthoodOrderSettings.cs`. | Preservare; la rimozione delle quote non li modifica. |
| Quote stagionali nei dialoghi; acquisti consumano saldo e oro. | GetRemainingKnightsQuota / GetRemainingBulwarksQuota, AddOrderArmorySubmenu, dialoghi bko_req_knights / bko_req_bulwarks. | Togliere gate/testi delle quote nel percorso concordato; revalidare la transazione nella consequence. |
| Rifornimento personale dal party ha prezzi/gate diversi; comandi di scorta derivano dal vecchio Commander. | Dialoghi bko_patrol_req_* e bko_patrol_order_*. | Percorsi da decidere; non considerarli automaticamente privilegi dei nuovi ranghi. |
| Favore automatico per fondazione, conferma, costruzione, conquista/assedi, tornei, covi e donazione errante. | Tutti i call site di AddOrderFavor nel behavior. | Inventario completo; chiudere fonti esterne al servizio di capitolo/passivo e aggiornare il feedback. Non sostituire automaticamente ogni premio con relazione. |
| AddOrderFavor anche nelle decime di cavalli/prigionieri del capitolo. | Menu bko_tithe_* e CanTitheHorses / CanTithePrisoners. | Attività di capitolo non equivalgono automaticamente a missioni: destino da decidere, no nuova economia di donazioni implicita. |
| Quest premia +6 relazione e Favore; dimezza il Favore Outsider secondo il rango al completamento. | `Quests/KnighthoodOrderQuest.cs`: CompleteOrderQuestSuccess. | Snapshot all'accettazione, punti rango separati, eliminare calcolo incoerente al turn-in; +6 relazione è baseline esistente da collaudare, non nuovo premio deciso. |
| Quest ha campi save 1–12; OrderQuestData proprietà 1–14. | Stessa quest; `Core/Models/OrderQuestData.cs`; `Core/Data/KnighthoodOrderSaveDefiner.cs`. | Aggiungere metadati con nuovi ID, senza riciclare quelli esistenti. |
| AcceptBoardQuest controlla rango/numero, non cooldown/scadenza/validità. | AcceptBoardQuest, RefreshChapterQuestBoard, GenerateReplacementQuestSlot. | Controlli tecnici minimi prima di attivare nuova economia. |
| Battaglia premia per party alleato vincente +15 Favore/+3 relazione; nemici -50/-30. | OnPlayerBattleEnd, intorno alla linea 1851. | Riscrivere l'eleggibilità e deduplicare, non ridurre soltanto i numeri. |
| Bersaglio rival quest convertito in bandito, senza identità d'ordine persistente affidabile. | KnighthoodOrderQuest.SpawnRivalQuestParty. | Non inferire l'affiliazione dal nome o dal roster; trattare come lavoro distinto. |
| Logger opt-in e comandi già disponibili. | `Core/Services/CampaignDiagnosticsLogger.cs`, `Commands/KnighthoodOrderCheats.cs`. | Estendere gli stessi servizi, nessun secondo logger o console. |

Le note del vault del 12–13/10 su Precettore/Favore, relazioni, armeria e quest
descrivono la struttura precedente: Favore = rango, titoli, quote, donazioni e
requisiti diversi. Sono state consultate come contesto storico, non aggiornate.
I riferimenti numerati alle lenti presenti nelle note non vengono adottati:
si usano soltanto esperienza, scelte, feedback, equilibrio e iterazione.

## 5. Decisioni aperte e ambito del blocco

1. Riconciliazione: prezzo/condizioni, trattamento della guerra quando il
   giocatore è indipendente, mercenario o vassallo; udienza se la città è ostile,
   sotto assedio o il GM non è disponibile. Non presentare relazione 0 come
   pace automatica. Blocca P2-R completo, non P1/P3.
2. Relazione negativa dopo adesione: servizi bloccati è confermato; sospensione
   del passivo, prosecuzione/riscossione di incarichi già accettati e accesso
   alternativo al rapporto finale richiedono una scelta. Non cancellare punti
   rango o espellere automaticamente il membro.
3. Uscita/espulsione/rientro: conservazione o reset di Favore/punti, quest
   pendenti, cambio ordine, successione del giocatore. Non introdurre pulsanti
   di uscita/cambio con regole implicite. L'adesione iniziale rimane separabile.
4. Gate di fondazione non riconfermati: MinSettlementSecurity, MinClanTier XML
   aggiuntivo e significato IsLandless/CanFoundChapter. Non trattare le note
   storiche come decisione per rimuovere tutti i vincoli. Evidenziare i gate
   aggiuntivi prima della chiusura del pacchetto fondazione.
5. Decime, requisizioni sul campo e comando delle pattuglie: scegliere se
   conservare, riallineare, rinviare o rimuovere. Non attribuire progressione
   o risorse a canali non approvati; nessuna sostituzione automatica con relazione.
6. Aggressione diretta e rival quest: valori/cumulo con -10 nativo e guerra;
   eventuale uso di un vero errante come bersaglio; nessun +3 al mandante senza
   origine eleggibile. Non perdere la ricompensa dell'incarico per questa separazione.
7. Compatibilità dei salvataggi anteriori alla progressione: test primari su
   nuove campagne; nessuna appartenenza dedotta dal vecchio Favore. La rinuncia
   alla migrazione dei vecchi clan erranti non decide da sola questa politica.
8. Soglie armeria, investiture, numero di quest attive per rango, vecchi alias
   XML e collocazione della configurazione globale di progressione: proposte
   tecniche da fissare in P1, senza moltiplicare premi o missioni obbligatorie.

## 6. Struttura tecnica proposta

### Stato persistente minimo

Nel campaign behavior o in un servizio dedicato piccolo: ID dell'ordine attivo,
punti rango per ordine, saldo Favore, prossimo pagamento passivo e versione del
nuovo stato. Il rango deriva dai punti solo per l'ordine a cui si appartiene;
per un esterno lo stato è 0 anche se esistono dati storici. Non servono dieci
eroi, clan del giocatore aggiuntivi o dieci edifici.

Riutilizzare Dictionary<string,int>, Dictionary<string,CampaignTime> e
SyncData già supportati; nuova classe save solo se utile, con nuovi ID nel
SaveDefiner. Persistenza dei metadati quest: canale GM/capitolo, appartenenza
all'accettazione, premi pattuiti, esito di riscossione. Snapshot non autorizza
un ex membro a recuperare privilegi: chiudere prima le regole di uscita.

### Operazioni e invarianti

- IsMember, CanJoin, CanAccessChapterServices e CanGrantPlayerCharter leggono
  lo stato e restituiscono motivi di rifiuto; letture non creano GM o clan.
- AddRankPoints non tocca Favore; AwardFavor applica clamp 0..cap e restituisce
  richiesto/effettivo/eccedenza; TrySpendFavor rifiuta saldo insufficiente.
- Ogni guadagno esplicita il motivo. Non usare la stessa API permissiva per
  trasformare qualsiasi evento del mondo in progressione del membro.
- Join inizializza stato e settimana una sola volta, senza premio anticipato.
- CompleteQuest assegna una sola volta i premi pattuiti del canale eleggibile.
- Purchase rivalida appartenenza, relazione, rango, tier, item/truppa e risorse
  al momento della consequence; fallimento non sottrae oro/Favore.
- Successione GM non modifica appartenenza, punti, Favore o tempo di pagamento.

### Pagamento settimanale

Usare tempo di campagna e tick giornaliero, non timer reale o apertura menu.
Persistire la scadenza; nessun premio al caricamento o cambio sessione. Eseguire
prima dell'early return EnableRoamingOrders nell'OnDailyTick corrente: disattivare
gli erranti non deve spegnere la progressione personale.

Conteggiare intervalli trascorsi senza cicli non limitati e senza moltiplicare
retroattivamente il rango nuovo per tutte le settimane precedenti. Alla
promozione liquidare prima quanto maturato secondo il rango precedente;
testare la promozione nel giorno di pagamento. Anche a cap raggiunto avanzare
la scadenza: spendere più tardi non recupera settimane «messe da parte».
Accesso e pagamento sono distinti; la condizione con relazione negativa va
risolta prima del rilascio. Aggregare notifiche, niente spam giornaliero.

### Contratto XML proposto

Dentro ogni ordine:

```xml
<MembershipRequirements min_clan_tier="2" min_relation="10" />
<FoundingRequirements min_relation="0" gold_cost="30000" influence_cost="25" />
```

Oro/influenza nell'esempio provengono da un ordine già distribuito: non sono
nuovi costi globali. Aggiornare i costi solo se deciso. Il cap carte continua a
derivare dal tier del clan. Non riutilizzare min_clan_tier della fondazione per
significare adesione. Default mancanti 2/10 per adesione e 0 per relazione
fondazione; valori fuori scala o malformati producono diagnostica.

Min_rank numerico 1..10 per armeria e privilegi, 0 per contenuto esterno se
ammesso. Tabelle di progressione comuni agli ordini come base; evitare copie
divergenti per ogni ordine. La scelta tra file XML comune e impostazioni MCM
per la tabella non è ancora confermata. Gli oggetti/truppe e i loro requisiti
restano configurabili XML; produzione/cap guarnigione restano in MCM.

OrderRank attuale è serializzato e ha nomi/valori 0..4: non convertirli a 0..10
con un semplice cast. Preparare mappa esplicita dei vecchi nomi XML per i
consumer, documentarne la semantica oppure diagnosticarli come non supportati.
La mappa non può essere dedotta dai vecchi interi. Separare compatibilità delle
definizioni di sub-mod da eventuale migrazione del vecchio stato di campagna.
Validare: dieci ranghi, soglie crescenti, cap/passivo non negativi e ogni oggetto
acquistabile entro il cap del suo rango minimo. Non inventare fallback a item
o truppe di un altro ordine se il contenuto opzionale è assente.

## 7. Fasi di implementazione e criteri di uscita

### P0 — Inventario, diagnostica e baseline

Ricontrollare Git e istruzioni, call site di Favor/rango/relazione, menu,
quest, cheat e save. Allegare configurazione/versione e log di nuova campagna
con autonomia disabilitata/abilitata. Riutilizzare logger e debug MCM.
Uscita: nessun percorso di ricompensa o privilegio resta fuori dall'inventario;
difetti della base autonoma separati dalle nuove regole. Qui P0 è il numero
della fase, non una nuova classificazione di severità del backlog.

### P1 — Modelli, XML e persistenza

Aggiungere MembershipRequirements; allineare FoundingRequirements e parser;
separare stato membro, punti e Favore; configurare dieci ranghi e consumer.
Decidere schema comune/alias e gate legacy prima di rimuoverli. Appendere
campi save e mantenere ID registrati. Correggere set_rank: non modifica Favore.
Uscita: adesione/fondazione leggono parametri effettivi, rank e saldo indipendenti
dopo save/load; XML non valido non corrompe stato o abilita privilegi.

### P2 — Adesione e accesso ai capitoli

Implementare percorso esplicito di adesione tramite interlocutore/menu BKO;
verificare tier, relazione e ordine già attivo nelle condizioni e consequences.
Appartenenza non deriva da Favore, rango pregresso o possesso del feudo.
Applicare relazione negativa a tutti i servizi del capitolo e relativi dialoghi,
preservando gestione feudale, conferma/espulsione della sede e sistemi autonomi.
Uscita: soglie 1/2 di clan e 9/10 di relazione testate; nessun accesso alternativo
aggira il blocco; un esterno idoneo può fondare senza aderire.

### P2-R — Udienza e riconciliazione, pacchetto condizionato

Riutilizzare GM esistente e modello di conversazione del Precettore; rendere
visibili sede e ragione del blocco. Verificare interlocutore anche dopo successione.
Implementare solo dopo decisioni su costo e guerra. Relation -1/-30 → 0,
nessun punto/Favore; relation positiva conservata, operazione non ripetibile
per comprare fiducia positiva. Gestire indisponibilità senza teletrasporti,
duplicazioni o amnistie globali implicite. Eventuali incarichi GM riutilizzano
tipi compatibili del sistema quest col canale relazione, senza nuovi premi.
Uscita: recupero possibile nei casi approvati e nessuna guerra collaterale
modificata. Se pace non risolta, non dichiarare completata la riconciliazione.

### P3 — Ricompense degli incarichi e chiusura dei guadagni esterni

Rivalidare offerta all'accettazione; aggiungere snapshot dei premi/canale,
punti rango e appartenenza. Rimuovere conversione del premio al completamento
basata sul rango corrente. Premio terminale idempotente, testi effettivi al cap.
Controllare ordine di dispatch quest/torneo/battaglia senza affidarsi all'ordine
dei listener. Niente premio automatico di Favore per tornei/covi/battaglie,
carta, edificio o donazione errante; nessun nuovo premio relazione sostitutivo
senza decisione. Le relazioni passive esistenti di tornei/covi richiedono
riallineamento alla regola «missioni o intervento»: non conservarle implicitamente.
Decidere separatamente decime e penalità prima di cambiare risorse o inventare
un servizio logistico. Fallimenti non sottraggono punti rango; politica delle
penalità Favore/relazione da fissare, senza punire bersagli già invalidi.
Uscita: esterno/GM non guadagnano punti o Favore; membro guadagna soltanto dal
canale approvato e non due volte; nessuna fonte storica sfugge all'inventario.

### P4 — Assegnazione passiva e promozioni

Implementare pagamento persistente e cap con le regole della sezione 6.
UI: rango X/10, punti/prossima soglia, Favore saldo/cap, assegnazione e prossimo
pagamento. Adeguare investiture esistenti ai numeri senza creare dieci premi
di rinomanza/morale automaticamente; decidere se conservarne solo alcune.
Uscita: nessuna retrocessione per acquisto, nessun recupero delle settimane
bloccate al cap, promozioni e save/load non duplicano assegnazioni o cerimonie.

### P5 — Reclutamento e armeria

Bulwark rango 2/tier 1, cavalieri default rango 4/tier 2; articoli XML numerici
entro cap. Primo test senza quote stagionali: rimuovere gate e testo del percorso
capitolo, senza confondere i dati delle quote con quelli della guarnigione.
Preservare quantità e costi finché non ribalanciati; XML troops oggi non è
automaticamente il consumatore dei prezzi hardcoded dei dialoghi: scegliere
una fonte canonica e documentarla. Non prelevare automaticamente dalla
guarnigione né dalla pattuglia per alimentare questo canale separato.
Uscita: una transazione non può spendere insufficientemente o creare due volte
il risultato; item/truppa assente lascia risorse invariate; guarnigione continua
a produrre entro i propri cap e condizioni. Percorsi sul campo da decidere
prima del rilascio complessivo, non ampliare privilegi come effetto collaterale.

### P6-A — Origine dello scontro e relazione

Agganciare MapEventStarted con attaccante/bersaglio originari; memorizzare
identità d'ordine, rivalità e lati prima di nuovi rinforzi. Non usare i leader
finali o la mera lista dei partecipanti per dedurre l'origine. OnPlayerBattleEnd
applica +3/-3 solo al contesto eleggibile e una sola volta per ordine.
Conservare abbastanza contesto attraverso save/load di una battaglia aperta;
verificare forma serializzabile di MapEvent/identificativo prima di sceglierla.
Non usare un hash temporaneo come ID persistente. Pulire a fine incontro.
Precisare criterio di partecipazione e casi di ritirata, annullamento o sola
apertura menu senza introdurre soglie di danno personale non decise.
Uscita: vittoria/sconfitta reale eleggibili, mera presenza no; quest premia
separatamente e non trasforma un attacco diretto in soccorso tra due ordini.

### P6-B — Scelta libera del lato, VALIDATE prima di IMPLEMENT

Fonti native lette nella build dichiarata v1.5.5, corrispondente all'installazione
secondo l'utente. Nessun nuovo controllo hash/tag è stato completato qui.
Percorsi sotto `C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/`:

| Vincolo verificato staticamente | Fonte |
| --- | --- |
| MapEventStarted riceve l'attaccante e il difensore originari, dopo inizializzazione. | `TaleWorlds.CampaignSystem.MapEvents/MapEvent.cs`: Initialize; `TaleWorlds.CampaignSystem/CampaignEvents.cs`: MapEventStarted. |
| CanPartyJoinBattle richiede nessuna guerra con ogni alleato e guerra con ogni avversario; non legge relazione personale. | `TaleWorlds.CampaignSystem.MapEvents/MapEvent.cs`: CanPartyJoinBattle. |
| Menu attaccanti/difensori chiamano CanPartyJoinBattle; consequence chiama JoinBattle. | `TaleWorlds.CampaignSystem.CampaignBehaviors/EncounterGameMenuBehavior.cs`: game_menu_join_encounter_help_* e relative consequences. |
| PlayerEncounter.Init può assegnare automaticamente il lato usando CanPartyJoinBattle. | `TaleWorlds.CampaignSystem.Encounters/PlayerEncounter.cs`: Init, JoinBattle / JoinBattleInternal. |
| Rivalidazione diplomatica può espellere partecipanti o chiudere l'incontro. | `TaleWorlds.CampaignSystem.CampaignBehaviors/PartyDiplomaticHandlerCampaignBehavior.cs`: CheckMapEvents. |
| La pace modifica le stances delle fazioni e notifica altri sistemi; per vassallo la fazione è il regno. | `TaleWorlds.CampaignSystem.Actions/MakePeaceAction.cs`: Apply / ApplyInternal; `TaleWorlds.CampaignSystem/Clan.cs`: MapFaction. |

Un nuovo pulsante o una chiamata JoinBattle non bastano a dimostrare il requisito.
Se necessario, progettare un contesto esplicito main party / MapEvent / lato
scelto, con durata limitata e cleanup su uscita, annullamento e load. Qualunque
patch deve restituire il comportamento originale fuori dal contesto BKO.
Non rendere entrambi i lati globalmente consentiti, non cambiare stances per
entrare e non saltare globalmente controlli diplomatici, limiti sanitari o regole
delle armate. Verificare gli NPC che si aggregano e incontri misti con lord.
Se compatibilità/costo non sostenibili, documentare il risultato e rinviare;
nessuna patch estesa già autorizzata da questo piano. Uscita della VALIDATE:
fattibile, condizionato o non verificato con evidenze, prima di coding.

### P7 — Collaudo, bilanciamento e consegna

Eseguire matrice seguente, confrontare log con risultato visibile e registrare
configurazione/commit. La build prova compilazione, non AI/gameplay/compatibilità.
Aggiornare specifica e milestone solo con lo stato effettivamente dimostrato.

## 8. Log di debug e comandi

Riutilizzare EnableDebugLogging MCM, bko.debug e CampaignDiagnosticsLogger.
Percorso attuale: `%LOCALAPPDATA%/Mount and Blade II Bannerlord/Logs/KnighthoodOrders`,
JSONL per sessione con rotazione 5 MiB. Log solo se attivato; lettura del log
non deve richiedere salvataggi o strumenti proprietari. Niente secondo file
di stato del gameplay o un sistema parallelo di persistenza.

Eventi proposti: membership_checked/joined/rejected; chapter_access_denied;
reconciliation_checked/completed/rejected; rank_points_changed/rank_changed;
favor_awarded/spent/capped; passive_favor_paid/skipped; quest_reward_snapshot /
quest_reward_applied; requisition_completed/rejected; order_battle_origin /
order_battle_relation_applied/skipped; battle_side_selected/cleared; validation_failed.

Campi: order_id, settlement_id se pertinente, hero_id, quest_id/battle_id,
canale/motivo, relazione, appartenenza, rango/punti prima-dopo, saldo/cap,
quantità richiesta/effettiva/scartata, oro, settimana/scadenza, origine e lato,
esito/ragione di rifiuto. Header: configurazione economica e versione schema.
Niente eventi ripetuti a ogni tick per un cap già pieno; loggare transizioni
o aggregare. Nessun dato privato estraneo al progetto.

| Comando | Stato / scopo |
| --- | --- |
| bko.debug on/off/status | Esistente: riutilizzare. |
| bko.organization_info, validate_organizations, test_grandmaster_death | Esistenti: collaudare interazioni senza ricreare organizzazioni. |
| bko.info, set_relation, add_relation, set_favor, add_favor, set_rank | Esistenti: info senza mutazioni; set_rank sui punti, favor entro cap. Mutazioni marcate come debug. |
| bko.progression_info <order_id> | Proposto: stampa membro, punti, rango, saldo/cap, prossimo pagamento e requisiti XML; sola lettura. |
| bko.validate_progression [order_id] | Proposto: invarianti/configurazione/stato save, senza riparare. |
| bko.add_rank_points <order_id> <amount> | Proposto: test delle soglie usando il servizio reale. |
| bko.test_membership <order_id> | Proposto: esegue l'adesione reale e restituisce gate, senza bypass implicito. |
| bko.test_passive_favor <order_id> | Proposto, solo se serve: scadenza di test esplicita e stesso percorso di pagamento; niente modifica dell'orologio globale. |
| bko.battle_context | Proposto per P6: sola lettura di origine/eleggibilità/lato scelto. |

Non aggiungere comandi per simulare una prova di AI riuscita: l'ispezione non
dimostra l'ingaggio reale. Aggiornare bko.help e distinguere cheat dalle azioni
normali. Usare soltanto campagne/salvataggi di test.

## 9. Matrice di verifica

| Caso | Risultato atteso |
| --- | --- |
| Clan tier 1/2, relazione 9/10; altro ordine attivo. | Adesione soltanto quando tutti i requisiti sono soddisfatti; nessun doppio ordine. |
| Fondazione relazione -1/0/+10 senza adesione. | -1 rifiutata, 0/+10 consentite se gli altri requisiti approvati sono validi; nessun Favore o punto per la carta. |
| Clan tier 3/4/5/6 e cap raggiunto; capitolo acquisito oltre cap. | Limiti 1/2/3/3; acquisito conservabile, nuove carte rifiutate; cantiere conta. |
| Relazione negativa, membro/esterno; città con capitolo proprio/altrui. | Servizi bloccati coerentemente; edificio, pattuglia, produzione e accesso nativo alla guarnigione continuano. |
| Udienza negativa e GM successore; città ostile/assedio. | Percorso previsto dalle decisioni P2-R, senza clone o pace implicita. |
| Riconciliazione -1/-30/0/+20, indipendente/vassallo/mercenario. | Negative a 0, positive conservate; costo e stances solo secondo la politica approvata; nessun punto/Favore. |
| Stessa quest GM / capitolo esterno / capitolo membro. | Metriche distinte, oro coerente; appartenenza al turn-in non converte il premio. |
| Riscossione doppia, save/load prima/dopo premio, target rimosso da terzi. | Una sola ricompensa; nessuna perdita per un'offerta già invalida; terminali coerenti. |
| Cap meno di 1, cap pieno, premio maggiore dello spazio. | Favore clamp; punti rango interi, nessuna eccedenza conservata, UI e log mostrano importo effettivo. |
| Saldo 0, cap, sette giorni, lunga assenza e reload al giorno di pagamento. | Pagamento corretto una sola volta; nessun credito accumulato dietro al cap. |
| Promozione a cavallo del pagamento; EnableRoamingOrders false. | Nessun pagamento retroattivo al rango nuovo; il passivo non dipende dagli erranti. |
| Bulwark ranghi 1/2; cavalieri ranghi 3/4 e capitoli tier 1/2. | Sblocchi corretti; nessuna retrocessione dopo spesa. |
| Oro/Favore insufficienti, item/truppa assente, cambio condizioni tra menu e consequence. | Nessun addebito parziale o ricompensa gratuita; revalidazione. |
| Guarnigione ai cap, feriti/prelievi/perdite e upgrade. | Produzione secondo regole autonome; nessuna rimozione dei cap insieme alle quote. |
| Errante A inizia contro rivale B; aiuto a entrambi con relazione -1/0/positiva. | Origine valida, +3/-3 una volta dopo partecipazione; scelta lato solo se P6-B verificata. |
| Lord-banditi con errante alleato, lord-ordine con errante aggiunto, territoriale-rivale. | Nessun premio della regola di intervento tra erranti. |
| Vittoria, sconfitta, ritiro prima di combattere, nessun intervento, più compagnie e reload. | Premia soltanto partecipazione eleggibile, nessun cumulo per party o reload. |
| Quest contro rivale e attacco diretto; bersaglio bandito attuale. | Premio quest separato; niente falsa affiliazione o +3 mandante; aggressione secondo politica dedicata. |
| GM muore durante quest/passivo, ordine o modulo opzionale assente. | Progressi e relazione coerenti; riferimento assente diagnosticato, nessun ordine sostitutivo o crash. |
| Mod con diplomazia/encounter/AI modificati e total conversion. | Eseguire prove pertinenti; comportamento originale fuori BKO e assenza di patch/ID vanilla obbligatori non dichiarati. |

Verifiche mirate della logica economica: cap, soglie, tempo/idempotenza,
ricompense e transazioni sono regole non banali da testare. Non introdurre
test che riproducono soltanto getter o nomi di proprietà. Scenari di AI,
conversazioni e save/load richiedono prove in gioco.

Build di verifica, nel checkout principale, senza deploy:

```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Ricontrollare i target BUTR se SDK/versione cambia. Nessun retarget da net472,
nessuna build ordinaria con copia implicita, nessuna modifica alle fonti native.
Deploy e sessione di gioco sono attività separatamente richieste.

## 10. Playtest del design

Confrontare una campagna senza adesione, una da patrono esterno, una da membro
con servizio occasionale e una al rango massimo. Misurare giorni e incarichi
per promozione, tempo di attesa per acquisto, Favore perso al cap, cavalieri
ottenuti da capitolo/guarnigione, utilità reale dell'equipaggiamento e tempo
speso in menu/viaggi. Annotare le scelte fatte, non soltanto i saldi finali.

Criteri qualitativi: i primi privilegi arrivano senza lunga trafila; il giocatore
sceglie tra acquisti desiderabili; al rango massimo le missioni accelerano ma
non sono necessarie continuamente; raggiungere il cap non induce acquisti
inutili; gli ordini arricchiscono la mappa senza sottrarre tutte le sfide vanilla.
I cap non compensano automaticamente incarichi farmabili o equipaggiamento
inutile. Modificare una famiglia di parametri alla volta e confrontare le prove.

Consegna di ciascuna fase: commit/base verificata, diff, build/errori/warning,
log e scenari eseguiti, problemi dimostrati, rischi plausibili e decisioni
residue. Non segnare «validato nel design» prima di un playtest pertinente.
