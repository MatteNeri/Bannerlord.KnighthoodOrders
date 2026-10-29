# Piano — organizzazioni degli ordini e successione del Gran Maestro

Data: 13/10/2026. Base del codice: `main`, commit `8283cbe`.
Stato: verifica statica e piano; nessuna implementazione o prova in gioco eseguita
durante questa analisi. Il decompilato corrisponde al gioco installato secondo
conferma dell'utente; non è stato eseguito un nuovo confronto degli hash.

Aggiornamento del 14/10/2026: nel codice `683a1d4` sono presenti organizzazioni,
successione e componenti erranti; il completamento richiede ancora evidenze di
collaudo. La [roadmap](FEATURE_MILESTONES.md) distingue questo lavoro dalla nuova
[progressione e interazione](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md).
I nuovi servizi devono riutilizzare il GM esistente, senza generare altri leader.

## 1. Decisioni confermate e perimetro

- Un'organizzazione per ordine, rappresentata da un unico clan tecnico
  indipendente, condiviso dalle sue compagnie erranti.
- Un Gran Maestro come leader istituzionale del clan, fuori dai roster delle
  compagnie. Nessun capitano eroe richiesto per ogni party.
- Compagnie erranti neutrali verso i regni, ostili a banditi/disertori e alle
  sole compagnie erranti degli ordini rivali.
- Pattuglie territoriali conservano l'appartenenza al proprietario del feudo,
  mantenendo separatamente l'identità dell'ordine.
- Non rappresentare l'organizzazione tramite `IsRebelClan` o come banditi.
- Alla morte del Gran Maestro: un nuovo eroe nello stesso clan, nome diverso,
  stesse statistiche e stessa relazione con il giocatore. Compagnie e diplomazia
  rimangono invariate; nessuna successione dinastica o rigenerazione dei soldati.
- Nessuna migrazione dei clan erranti già creati dalla precedente struttura:
  sviluppare e testare su nuove campagne. Save/load della nuova struttura è
  obbligatorio; assenza di migrazione non significa assenza di persistenza.
- Riutilizzare/estendere debug e comandi di test, senza introdurre altre
  interazioni di gameplay. La richiesta corrente autorizza questo documento,
  non l'esecuzione delle fasi di coding o il deploy.

Riferimenti: [specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md),
[piano autonomia](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md).
Questo documento supera le ipotesi di clan per compagnia, capitano combattente
e migrazione degli erranti contenute nelle precedenti analisi.

## 2. Verifiche statiche completate

Percorsi nativi relativi a `C:\code\M&B_Bannerlord_Decompiled\decompiled\CampaignSystem`.
Le firme e i consumatori citati sono stati letti; non sono prototipi compilati.

| Verifica | Riscontro | Esito |
| --- | --- | --- |
| Party senza eroe | `PartyComponent.Leader` restituisce null; componenti nativi banditi/pattuglie non impongono un capitano. | Supportato staticamente. |
| Nuovo tipo derivato da Clan | `Clan` è sealed. | Non fattibile per ereditarietà. |
| Fazione alternativa senza Clan | `IFaction` esiste, ma `MobileParty.MapFaction` deriva clan/owner/sede, senza setter o override sul componente. | Fuori dal percorso scelto: richiederebbe integrazione ampia. |
| Clan vuoto | `Clan.CreateClan` registra un clan senza leader; non inizializza da solo l'organizzazione completa. | Causa tecnica confermata. |
| AI del crash | `AiPatrollingBehavior.AiHourlyTick` accede a `MapFaction.Leader.IsLord` per alcuni party/fazioni. | Leader istituzionale necessario nel percorso scelto. |
| Economia dei clan | `ClanVariablesCampaignBehavior.MakeClanFinancialEvaluation` accede a `clan.Leader.Gold`; viene chiamato giornalmente per clan non banditi e non giocatore. | Proteggere solo il punto di crash AI non basta. |
| Ciclo ribelle | `RebellionsCampaignBehavior.DailyTickClan` può eliminare eroi senza party o catturati; usa registri temporali propri. | Flag ribelle incompatibile con il modello scelto. |
| Neutralità | `DefaultDiplomacyModel.GetShallowDiplomaticStance` rende ostili fazioni bandite e non bandite; il default altrimenti è neutrale salvo altre regole/stances. | Clan non bandito, indipendente e non outlaw come base, da collaudare. |
| Pre-morte | `KillCharacterAction.ApplyInternal` invoca BeforeHeroKilled prima di successione e distruzione clan; rivaluta il leader dopo il callback. | Punto di aggancio supportato. |
| Post-morte | HeroKilled arriva dopo possibile distruzione del clan. | Non adatto come unico punto di creazione del successore. |
| Successione vanilla | `ChangeClanLeaderAction` può creare un party e modifica relazioni personali. | Non usare direttamente per la successione istituzionale. |
| Assegnazione diretta | `Clan.SetLeader` imposta il leader e il suo clan, senza generare un party. | Supportata; notifica leader cambiato da gestire esplicitamente. |
| Relazione | `CharacterRelationManager.GetHeroRelation/SetHeroRelation`; la rimozione avviene su OnHeroUnregistered, non necessariamente al momento della morte. | Catturare il valore nel pre-evento e trasferirlo. |
| Proprietario compagnie | `CustomPartyComponent` conserva `_owner`; cambiarne solo ActualClan non aggiorna quel riferimento. | Correggere ownership oltre alla fazione e al registro GM. |
| Copia delle statistiche | `CreateSpecialHero` inizializza statistiche e HeroDeveloper dal modello: non è una copia esatta del predecessore. | Snapshot e ripristino espliciti necessari. |
| Sviluppo automatico | `CharacterDevelopmentCampaignBehavior.OnHeroActivated/DailyTickHero` può allocare punti e perk. | Verificare stato finale dopo attivazione, non prima soltanto. |
| Logger e MCM | `CampaignDiagnosticsLogger` e `EnableDebugLogging` esistono, JSONL con guard fuori campagna e rotazione da 5 MiB. | Estensione del servizio esistente. |
| Comandi | `bko.info`, `set_relation`, `spawn_roaming`, `spawn_patrol`, `simulate_siege_fall`, `expel_chapter` e altri già presenti. | Riutilizzare i percorsi; aggiungere solo diagnosi e morte mirata. |

Fonti principali:

- [Clan.CreateClan e SetLeader](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem/Clan.cs:774).
- [MapFaction dei party](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.Party/MobileParty.cs:1121).
- [KillCharacterAction](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.Actions/KillCharacterAction.cs:30).
- [ChangeClanLeaderAction](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.Actions/ChangeClanLeaderAction.cs).
- [Economia clan](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/ClanVariablesCampaignBehavior.cs:353).
- [Ribellioni](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/RebellionsCampaignBehavior.cs:168).
- [Componenti dei party](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.Party.PartyComponents/CustomPartyComponent.cs).
- [Creazione eroi](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem/HeroCreator.cs:189).
- [Relazioni](/C:/code/M&B_Bannerlord_Decompiled/decompiled/CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/CharacterRelationCampaignBehavior.cs:46).

Esito complessivo: **fattibile con condizioni** per la struttura scelta.
Prove di AI, successione reentrante, economia, cattura, save/load e compatibilità
con altre mod non sono completabili dalla sola lettura dei sorgenti.

## 3. Struttura tecnica proposta

### Registro delle organizzazioni

Associare stabilmente `orderId` a un Clan nativo e al Gran Maestro corrente.
Persistenza con dizionario `Dictionary<string, Clan>` oppure ID stringa e
resolver: scegliere una rappresentazione unica, verificando registrazione save
e lifecycle. Non sostituire un clan già valido durante il load della nuova campagna.

Creazione idempotente da un unico percorso, prima di spawn/trasformazione degli
erranti o query che richiedano il Gran Maestro. Non scegliere il clan ospitante
come fallback definitivo per gli erranti. Un riferimento culturale a una città
non è possesso di quel feudo.

Ordine delle operazioni: risolvere dati/roster/cultura/template prima di creare
il clan; registrare e inizializzare nome/cultura/banner/colori; creare GM nel
clan corretto, assegnare leader; pubblicare il registro; solo allora notificare
OnClanCreated. IsRebelClan false, nessun regno, nessun flag bandito/outlaw.
Non attivare IsMinorFaction solo per evitare il controllo AI: porta altri
comportamenti nativi e nella build ha setter privato.

Gestire errori parziali esplicitamente: log critico, nessuno spawn con fazione
invalida e nessun clan incompleto esposto silenziosamente al tick successivo.
Strategia di annullamento da provare sulle API reali, non assumere che
DestroyClanAction sia innocua: emette eventi, uccide membri e rimuove stances.

### Leader istituzionale e componenti

Il template attuale del Precettore ha occupation Special. Conservare inizialmente
questa caratterizzazione, invece di rendere automaticamente il GM un lord;
con leader non null, il guard AI può escludere il party dalla logica dei lord.
Verificare in campagna gli altri sistemi che usano occupazione e clan.

Per i party mantenere il comportamento custom senza LeaderHero. Opzione
preferita da validare in compilazione: componente dedicato derivato da
CustomPartyComponent, con PartyOwner risolto dal leader corrente del clan,
e nessun leader nel roster. Se si conserva invece il componente nativo,
aggiornare il suo owner alla successione attraverso un'API pubblica che preservi
lo stato: ChangePartyOwner è internal nella build e non va presunta accessibile.

Non riutilizzare automaticamente PatrolPartyComponent: IsPatrolParty cambia
consumo del cibo, limiti legati al Guard House e registrazione nella sede.
Un componente custom derivato mantiene IsCustomParty tramite i controlli `is`;
campi propri e classe richiedono definizione save e verifiche di load.

Usare ActualClan del clan ordine soltanto sugli erranti; pattuglie territoriali
rimangono sul patrono. Lo stesso GM non va usato come owner delle pattuglie
territoriali se ciò cambia i fallback di appartenenza.

La forza aggregata del clan nativo è calcolata da WarPartyComponents e feudi:
un clan di sole CustomParty potrebbe riportare forza zero. Valutare le decisioni
di scontro sui roster/forza dei party, non su quel totale. Aggiungere correzioni
alla forza aggregata solo se un consumatore necessario mostra un problema reale.

## 4. Successione nel ciclo di morte

### BeforeHeroKilledEvent — preparazione e assegnazione

1. Riconoscere solo il GM corrente registrato della mod e il clan organizzazione
   atteso. Non intervenire su lord/eroi vanilla o clan in eliminazione intenzionale.
2. Applicare guard di reentrancy per ordine; snapshot di clan, relazione, nome,
   statistiche e riferimenti delle compagnie. Non chiamare un getter che crei
   eroi mentre si sta soltanto identificando la vittima.
3. Creare un nuovo eroe nel clan esistente usando il template dell'ordine e un
   nome culturale diverso. Età adulta di partenza appropriata: proposta 48 anni
   come nella creazione attuale, senza copiare l'età avanzata del predecessore.
4. Attivare/posizionare il successore nella sede istituzionale senza party;
   ripristinare statistiche dopo l'inizializzazione/attivazione nativa.
5. Trasferire relazione con Hero.MainHero con SetHeroRelation, senza bonus di
   relazione iniziale. Aggiornare clan.SetLeader, registro GM e owner delle
   compagnie. Emettere OnClanLeaderChanged dopo che i riferimenti sono coerenti.
6. Lasciare proseguire la morte vanilla. Con leader già sostituito, il branch
   ordinario può trasferire l'oro della vittima al nuovo leader: evitare copie
   manuali duplicate del patrimonio.

Non chiamare ChangeClanLeaderAction: può generare un LordParty e cambiare
relazioni. Non staccare artificiosamente il morto dal clan per eludere la morte.

### HeroKilledEvent — verifica dell'esito

Controllare vittima morta, successore vivo, stesso clan non eliminato, relazione
conservata, nessun roster/party nuovo e ownership aggiornata. Log prima/dopo,
esito e differenze di statistiche. Il callback post non è il recupero principale
di un clan già distrutto: errori nel pre-evento richiedono diagnosi esplicita.

Creazione e assegnazione devono essere sicure rispetto a HeroCreated,
OnHeroActivated e OnClanLeaderChanged, che possono richiamare altri consumer.
Il fallback GetOrCreateGrandmaster non deve creare un secondo successore o
reinizializzare nome/relazione durante la transizione. Separare prima creazione,
query pura e successione; mantenere handler minimi e idempotenti.

### Contratto delle statistiche

Conservare almeno abilità, attributi, focus, perk, tratti e livello; confrontare
snapshot prima/dopo. Non clonare l'intero Hero o usarlo come template mutabile.
HeroCreator inizializza dati e sviluppo automaticamente, quindi ripristinare
esplicitamente con API pubbliche: SetSkillValue/SetTraitLevel, HeroDeveloper
Add/RemoveAttribute, Add/RemoveFocus, ClearPerks/AddPerk e gestione coerente del
livello. Non usare indiscriminatamente ResetCharacterStats, che rialloca punti.

Coerenza di XP e punti non spesi da provare: il tick di sviluppo non deve
modificare subito il profilo copiato per residui generati dall'inizializzazione.
Non copiare DeathMark, stato morto/prigioniero, ferite, familiari o riferimenti
a party. Nome e identità cambiano; stessi valori non implica stessa persona.

La relazione confermata è quella dell'ordine col giocatore; non trasferire
automaticamente tutte le relazioni personali del predecessore. Favore resta
registrato per orderId e non cambia alla successione.

## 5. Sequenza di implementazione

| Fase | Interventi | Criterio di completamento |
| --- | --- | --- |
| 1. Registro e diagnosi | Mapping ordine-clan, validazione pura, eventi logger, ispezione console. | Stati incompleti identificabili; niente creazione durante una semplice query. |
| 2. Creazione organizzazione | Un clan per ordine e GM istituzionale, dati completi prima dell'evento. | New game: leader valido e fuori roster, nessun clan ribelle per errante. |
| 3. Party e diplomazia | Owner corrente, spawn e trasformazione sul clan ordine, ostilità selettive. | Più erranti condividono fazione; pattuglie territoriali restano sul patrono. |
| 4. Successione | BeforeHeroKilled + controllo post, profilo/relazione, guard. | Un successore, stesso clan, nessun capitano/party e nessuna perdita di relazione. |
| 5. Persistenza e prove | Save/load nuove campagne, morte ripetuta, simulazione lunga e rivalità. | Invarianti stabili e log analizzabili; vecchi save fuori supporto senza migrazione. |

Punti mod: EnsureErrantFaction/EnsureAllRoamingPartiesAreErrants,
GetOrCreateGrandmaster/GetOrderRelation, CompleteErrantTransformation,
SpawnRoamingOrderParty, RegisterEvents/SyncData, KnighthoodOrderSaveDefiner,
CampaignDiagnosticsLogger, Settings e KnighthoodOrderCheats.

Operare nel checkout principale secondo AGENTS.md attuale; non creare worktree
senza richiesta. Preservare documentazione e modifiche preesistenti.

## 6. Debug: estendere ciò che esiste

Toggle MCM esistente, default false, percorso esposto da DiagnosticLogPath.
Cartella attuale: `%LOCALAPPDATA%\Mount and Blade II Bannerlord\Logs\KnighthoodOrders`.
Riutilizzare JSONL, session ID, rotazione, guard Campaign.Current e timestamp.
Aggiornare descrizione MCM da sola costruzione a diagnostica campagna/ordini.
Log degli eventi, non stampe della stessa condizione a ogni tick.

Eventi proposti:

- organization_created/validated: orderId, clanId, GM ID, flag, regno e sede;
- errant_affiliation_changed: partyId, clan/owner prima-dopo, LeaderHero e
  composizione roster prima-dopo;
- organization_stance_checked: fazioni, stato effettivo, atteso e reason;
- grandmaster_succession_started/completed/failed: vittima/successore, causa,
  fase, relazione prima-dopo, confronto statistiche e clan.IsEliminated;
- organization_invariant_failed: tipo errore e riferimenti, senza riparazione
  automatica silenziosa;
- test_command_started/completed: comando, argomenti, snapshot e risultato.

Invarianti: mapping univoco, leader vivo nel clan corretto, nessun kingdom/rebel/
bandit/outlaw; GM fuori dai roster; ogni errante nel clan atteso e senza LeaderHero;
owner risolto sul GM corrente; territoriali sul patrono; stances coerenti.

Snapshot dettagliato delle statistiche solo nei test/successione; niente
dump globale di eroi o informazioni estranee. Warning/errori essenziali restano
visibili anche a debug disattivato; log dei comandi disponibile con debug attivo.
Verificare debug on/off fuori campagna e accesso ai log durante il gioco.

## 7. Comandi custom proposti

Riutilizzare `spawn_roaming`, `spawn_patrol`, `expel_chapter`,
`simulate_siege_fall`, `set_relation`, `info` e `help`. I comandi esistenti che
usano GetOrCreateGrandmaster non sono query pure: distinguere diagnosi da setup.

| Comando nuovo/esteso | Scopo |
| --- | --- |
| `bko.organization_info <order_id>` | Solo lettura: clan/GM, flag, owner, party, relazione e stato. Non crea registri mancanti. |
| `bko.validate_organizations [order_id]` | Solo lettura: invarianti e stances, PASS/FAIL con motivi; nessuna auto-correzione. |
| `bko.test_grandmaster_death <order_id> <old_age|remove>` | Mutazione esplicita di test: passa dalla KillCharacterAction reale e verifica successione. Old_age rispetta le opzioni; remove usa il percorso di rimozione forzata per testare l'evento. |
| `bko.debug <on|off|status>` | Riutilizza toggle MCM e logger; status mostra percorso. Non crea un secondo sistema di logging. |

ID esatto e ordine obbligatorio per comandi distruttivi: non usare il fallback
al primo ordine di ResolveOrder. Bloccare fuori campagna, su clan non della mod,
durante successione o eliminazione; non uccidere Hero.MainHero/lord vanilla.
Con old_age e ciclo vita disattivato restituire NO_ACTION, non PASS.
Comando death eseguito soltanto su campagne di test dedicate. Help esplicita
che remove è un test forzato, non una morte naturale osservata.

Esecuzione/cattura reali vanno comunque provate separatamente: il comando remove
non le dimostra. Aggiungere un comando di preparazione della cattura solo se
gli strumenti nativi non permettono una prova ripetibile; nessun clone/successore
generato dal semplice evento di cattura.

## 8. Matrice di test e limiti della verifica

| Scenario | Atteso |
| --- | --- |
| New game, più ordini, più erranti dello stesso ordine | Un clan per ordine, leader valido, nessun eroe nel roster e niente crash orario/giornaliero. |
| Due campagne nuove nella stessa sessione app | Nessun riuso di riferimenti di clan/eroi della campagna precedente. |
| Trasformazione pattuglia | Stesso party/roster, nuova appartenenza errante, senza capitano o rimpiazzi. |
| Neutralità regni in pace/guerra | Nessuna guerra ereditata dal feudo originario; ostilità verso banditi, rivalità solo errante-errante. |
| Morte del GM con due compagnie | Un nuovo GM e stesso clan, owner aggiornato per entrambe, nessun nuovo party. |
| Relazione negativa/zero/positiva | Identico valore dopo morte e reload; nessun bonus iniziale riassegnato. |
| Profilo modificato prima della morte | Abilità/attributi/focus/perk/tratti/livello identici al successore, anche dopo un tick di sviluppo. |
| Old_age abilitata/disabilitata | Successione se morte avviene; nessuna creazione se la morte è rifiutata. |
| Cattura e successiva esecuzione | Cattura senza successione; esecuzione con successione unica e nessun clan eliminato. |
| Morte ripetuta del successore | Un successore nuovo ogni volta; mapping, relazione e roster stabili. |
| Save/load prima/dopo morte | Nessuna ricreazione di clan/GM, campi save corretti, nessun owner morto residuo. |
| Debug off/on, menu senza campagna | Nessuna eccezione, percorso leggibile e log con eventi coerenti. |
| Prova lunga senza feudi dell'organizzazione | Clan persiste, non assume regole ribelli; economia non genera soldati o mercenari indesiderati. |
| Mod opzionale/template assente | Diagnostica precisa e nessun clan incompleto pubblicato. |

Test mirati alle regole pure e verifiche runtime per lifecycle; non scrivere test
che si limitano a rispecchiare l'implementazione. Build senza deploy:

```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Ricontrollare target BUTR se cambiano. Deploy separatamente richiesto; gioco e
decompilati solo lettura durante questa analisi. Nessuna migrazione vecchi save.
Una compilazione riuscita non completa la matrice runtime.

Compatibilità: un'organizzazione appoggiata a Clan rimane visibile ai consumer
nativi e ad altre mod. Evitare patch globali; se un consumer richiede esclusione,
limitarla ai clan registrati BKO e documentare la ragione. Nessuna garanzia
universale di compatibilità da questa verifica statica.

## 9. Punti da verificare durante l'implementazione

- Copia esatta dei dati di sviluppo senza allocazioni automatiche residue;
  confermare in compilazione accessibilità delle API, senza reflection generalizzata.
- Componente dedicato e proprietà dinamica del proprietario, incluse eventuali
  custom owner su PartyBase, serializzazione e riferimenti alla sede.
- Gestione della creazione parziale e dell'errore di successione: non ignorare
  eccezioni nel pre-evento; verificare come mantenere consistenza senza cancellare
  l'organizzazione o annullare arbitrariamente le morti.
- Economia e UI native del clan istituzionale senza WarParty/feudi; non aggiungere
  una tesoreria di gameplay o nascondere clan/eroi senza una necessità dimostrata.
- Neutralità col regno garantita nel modello base, ma aggressioni volontarie del
  giocatore e modifiche diplomatiche di altre mod non sono una politica definita
  in questa chat: non ripristinare ogni tick la pace cancellando tali conseguenze.

Primo diff consigliato: registro organizzazione + creazione completa + ownership
coerente degli erranti, con log e diagnosi. Il diff successivo introduce successione
e comando di morte mirato; verificare ogni passaggio prima del collaudo lungo.
