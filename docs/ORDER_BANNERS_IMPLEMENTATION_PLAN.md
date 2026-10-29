# Piano — identità visiva e stendardi degli ordini

Data: 14/10/2026. Branch esaminato: `main`.
Base iniziale `dd23cdc`; durante la lettura il codice è avanzato fino a
`9380d5b`. I punti di intervento sono indicati per simbolo, non per offset di
linea. Ricontrollare HEAD e modifiche locali prima della futura implementazione.

Stato: contratto proposto, palette iniziale e piano richiesti dall'utente.
Nessuna implementazione C#, modifica agli XML distribuiti, build o deploy.

Riferimenti: [milestone](FEATURE_MILESTONES.md),
[specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md),
[organizzazioni](ERRANT_ORGANIZATIONS_IMPLEMENTATION_PLAN.md),
[autonomia](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md),
[compatibilità](../AGENTS.md).

## 1. Scopo e decisioni

Anticipare M5 per rendere riconoscibili gli ordini durante i test di autonomia,
rivalità e conquista. Il giocatore deve identificarli senza aprire un menu o
leggere sempre il nome. Colori e simbolo comunicano identità istituzionale;
gli indicatori diplomatici nativi continuano a comunicare alleanza/ostilità.

**Confermato:** colori e simbolo specifici per ordine, configurabili XML;
stessa identità per organizzazione, territoriali ed erranti; conquista e
trasformazione non cambiano lo stendardo dell'ordine. Nessun capitano eroe
aggiunto ai roster per ottenere una bandiera. Prima versione con elementi
nativi semplici, senza nuovi asset. Il nome distingue pattuglia ed errante.

**Proposto in questo documento:** un unico codice stendardo nativo come fonte
XML; palette seguente; politica di fallback e applicazione al load. Colori
verificati nel catalogo installato, motivi figurativi ancora da associare agli
ID tramite editor/anteprima. Non presentare questa palette come già approvata
nel dettaglio o collaudata sulla mappa.

Fuori perimetro: bonus degli oggetti banner da battaglia, equipaggiamento delle
truppe, uniformi, stendardo del feudo/regno patrono, araldica personalizzata del
giocatore, diplomazia, nuovi eroi e contenuti quest. Un'immagine araldica non
attribuisce effetti di BannerItemModel o BannerEffect.

## 2. Stato corrente e verifiche statiche

### Mod

| Riscontro | Fonte / punto futuro |
| --- | --- |
| Il clan organizzazione copia Color, Color2 e Banner dal proprietario della sede culturale; il Banner è assegnato per riferimento. | `KnighthoodOrderCampaignBehavior.EnsureOrderOrganization`. |
| Il modello ordine e il parser non hanno una definizione di stendardo. | `Core/Models/KnighthoodOrder.cs`, `Core/Services/KnighthoodOrderManager.ParseOrderElement`. |
| Territorialità della pattuglia deriva dal clan del feudo; lo spawn usa CustomPartyComponent senza leader nel roster. | `KnighthoodOrderCampaignBehavior.SpawnChapterPatrol`. |
| Gli erranti usano il clan organizzazione e un componente senza capitano. | `SpawnRoamingOrderParty`, `Behaviors/ErrantOrderPartyComponent`. |
| Trasformazione preserva il party e può essere rinviata durante MapEvent; transfer modifica ActualClan. | `TransformChapterPatrolToErrant`, `CompleteErrantTransformation`, `TransferChapterPatrolToOwner`, `_pendingErrantPartyOrders`. |
| Registri di appartenenza esistono; non serve inferire l'ordine da colore, nome o truppe. | `_chapters`/ActivePatrolPartyId, `_roamingPartiesByOrder`, `_roamingOrderParties`, `_pendingErrantPartyOrders`; IsChapterPatrol / IsRoamingOrderParty. |
| Sessione inizializza organizzazioni, diplomazia e capitoli; logger/cheat già disponibili. | `OnSessionLaunched`, `CampaignDiagnosticsLogger`, `KnighthoodOrderCheats`. |

### Native: dati e UI supportati, bandiera fisica condizionata

Percorsi sotto `C:/code/M&B_Bannerlord_Decompiled/decompiled/`.

| Verifica | Fonte e risultato |
| --- | --- |
| Stendardo per party senza cambio fazione | `CampaignSystem/TaleWorlds.CampaignSystem.Party/PartyBase.cs`: SetCustomBanner assegna CustomBanner e SetVisualAsDirty. CustomBanner è SaveableProperty(215). |
| Priorità dello stendardo personalizzato | `CampaignSystem/TaleWorlds.CampaignSystem.Party/MobileParty.cs`: Banner legge prima Party.CustomBanner, poi componente e MapFaction. |
| UI della targhetta | `Modules/SandBox/SandBox.ViewModelCollection/SandBox.ViewModelCollection.Nameplate/PartyNameplateVM.cs`: il refresh crea BannerImageIdentifierVM da Party.Banner. Dirty/forceUpdate sono separati dal flag visivo del party. |
| Leader solo visivo senza eroe | `CampaignSystem/Helpers/PartyBaseHelper.cs`: GetVisualPartyLeader usa la prima truppa del roster quando LeaderHero è null. Non assegna un capitano. |
| Bandiera fisica sul personaggio della mappa | `Modules/SandBox/SandBox.View/SandBox.View.Map.Visuals/MobilePartyVisual.cs`: AddMobileIconComponents ricava bannerKey da LeaderHero.ClanBanner, non Party.Banner. Con LeaderHero null può rimanere null. |
| Condizioni del portabandiera | Stessa classe: AddCharacterToPartyIcon usa bannerKey e controlli sul characterObject/eroe prima di equipaggiare campaign_banner_small e animazione _map_with_banner. Iniettare soltanto una stringa non dimostra sicurezza per truppe non Hero. |
| Sedi e tende d'assedio | Stessa classe: RefreshPartyIcon e AddTentEntityForParty hanno letture distinte da LeaderHero.ClanBanner. I marker in sede possono usare ActualClan.Banner. Non promettere identità uniforme in ogni superficie. |
| Copia sicura | `Core/TaleWorlds.Core/Banner.cs`: new Banner(Banner) copia i BannerData. Non condividere l'istanza mutabile con clan patrono o altri party. |
| Codice e colori | Banner.Serialize/Deserialize; GetPrimaryColor/GetFirstIconColor; BannerManager.ReadOnlyColorPalette/GetColorId. Colori ARGB non registrati non sono convertiti liberamente. |
| Clan e ricolorazione | `CampaignSystem/TaleWorlds.CampaignSystem/Clan.cs`: Banner/ClanOriginalBanner, Color/Color2, UpdateBannerColorsAccordingToKingdom, UpdateBannerColor. Non usare il clan patrono come deposito dell'identità BKO. |

**Esito:** fattibile staticamente per definizione, clan organizzazione e
CustomBanner; UI e persistenza supportate ma da provare. Visibilità della
bandiera fisica delle compagnie senza capitano **condizionata** a una verifica
dedicata del rendering. La conclusione preliminare «SetCustomBanner basta»
non è valida per tutte le superfici della mappa.

Non creare un Hero per risolvere il limite visivo e non cambiare ActualClan
di una territoriale. Prima provare il percorso dati/UI senza patch; un'eventuale
correzione visiva deve essere una modifica mirata e motivata separatamente.

## 3. Versione e fonti consultate

Installazione da BANNERLORD_GAME_DIR:
`C:/Program Files (x86)/Steam/steamapps/common/Mount & Blade II Bannerlord`.
`bin/Win64_Shipping_Client/Version.xml`: Singleplayer v1.5.5, coerente con
`supported-game-versions.txt`. DLL lette solo per metadati/hash, senza caricarne
il motore o eseguire codice di gioco:

| Fonte | Versione / SHA-256 |
| --- | --- |
| `bin/Win64_Shipping_Client/TaleWorlds.Core.dll` | Assembly/FileVersion 1.0.0.0; `6F853CF457B19B9540B8F8A073C6F8FFC08B32F27D5A4DC89D8892015726F83D` |
| `bin/Win64_Shipping_Client/TaleWorlds.CampaignSystem.dll` | Assembly/FileVersion 1.0.0.0; `94B8C191356AA4C789B8513910B73893EEA5946F6519C6A8F7D9A8F3D5233E67` |
| `Modules/Native/ModuleData/banner_icons.xml` | `63BBB3A39549A4001199529E60F8676717349E8A1DF738A4A334FE77037B0CEE` |

Questi dati descrivono l'installazione letta oggi, non un manifest di nuova
decompilazione. Corrispondenza decompilati/installazione confermata dall'utente;
tool/hash degli snapshot nativi non ricostruiti in questa analisi. La DLL
SandBox.View che realizza il rendering va identificata/verificata prima di
qualsiasi patch. Nessuna rigenerazione delle fonti native.

Il catalogo banner contiene Background, Animal, Flora, Handmade, Sign e Shape.
Le icone sono ID/material_name/texture_index, non nomi semantici come «falco».
La presenza di un ID prova il riferimento, non la figura disegnata o la sua
leggibilità. La nota vault «Meccanica - Ordini delle Culture di Calradia» è
stata consultata per il contesto dei 15 ordini, senza modifiche e senza usare
le sue dichiarazioni storiche come verifica della build attuale.

## 4. Contratto XML proposto

Un elemento opzionale dentro KnighthoodOrder:

```xml
<Banner code="11.12.12.1528.1528.764.764.0.0.0.200.13.13.512.512.764.764.0.0.0" />
```

Esempio strutturale: background 11 (base registrato), sfondo colore 12, icona
200 del gruppo Flora, colore 13. **Non certifica che l'icona 200 sia il giglio**
e non è ancora il codice definitivo di Steel Lily. Il codice finale si ottiene
dopo aver scelto/visualizzato il simbolo nel catalogo/editor nativo.

Il codice è l'unica fonte di colori, dimensioni, posizioni e simboli. Evitare
color/secondary_color/icon_id concorrenti che possano contraddire code.
Nella prima palette usare sfondo uniforme e un solo simbolo centrale; il
contratto può accettare codici nativi validi con più simboli senza aggiungere
un editor o uno schema proprietario di composizione.

Per il clan organizzazione derivare Color dal colore del background e Color2
dal primo simbolo. Il secondo colore del background non è automaticamente
il colore del simbolo. Non modificare Color/Color2 del clan o regno patrono.

### Validazione

- Elemento assente: contenuto precedente/sub-mod continua a caricare con la
  politica visiva attuale, segnalando «identità non configurata» nella diagnosi.
- Elemento presente: un solo nodo Banner, code non vuoto e normalizzato senza
  troncare caratteri o accettare silenziosamente un secondo nodo.
- 10 interi per livello, nessun resto finale; background più almeno un simbolo;
  non oltre 32 simboli. Dimensioni positive, flag booleani 0/1 e rotazione
  coerente con la serializzazione nativa. Controllare formati/limiti prima di
  creare oggetti grafici; non introdurre clamp che cambino l'araldica in silenzio.
- Background, icone e tutti i color ID presenti nel catalogo attivo, al
  lifecycle in cui BannerManager è inizializzato. Non validare solo contro
  una lista hardcoded di ID vanilla: una total conversion può cambiare il catalogo.
- Nei default usare icone non riservate ai regni. L'eventuale riferimento di
  una sub-mod a un'icona riservata va diagnosticato, non scambiato per identità
  di un regno o motivo sufficiente per cambiare fazione.
- Catturare errori per ordine; un banner invalido non impedisce il caricamento
  di truppe, quest e capitoli dell'ordine. Conservare un banner già valido sul
  party/clan; altrimenti usare il fallback precedente, senza banner vuoti.

**Problema dimostrato:** Banner.TryGetBannerDataFromCode itera gruppi di 10,
può ignorare un resto finale e può restituire true senza produrre dati;
IsValidBannerCode da solo non garantisce uno stendardo utilizzabile. Non usare
GetPrimaryColorId/GetIconColorId prima di aver verificato numero e riferimenti.

## 5. Palette iniziale dei 15 ordini

Proposta per il primo test. ID e hex qui sotto esistono nel banner_icons.xml
installato; nomi dei colori sono descrittivi. Il motivo voluto è una scelta
grafica proposta, **non un ID nativo verificato**. Completare gli ID delle figure
con editor/anteprima nella fase B0, senza inventarli dai nomi degli ordini.

| Order ID | Sfondo: ID / ARGB | Simbolo: colore ID / ARGB | Motivo voluto |
| --- | --- | --- | --- |
| order_steel_lily | 12 / `FF224277` — blu | 13 / `FFCEDAE7` — argento chiaro | Giglio araldico |
| order_ebon_falcon | 116 / `FF0B0C11` — quasi nero | 15 / `FFF7BF46` — oro | Rapace in volo |
| order_iron_rose | 19 / `FFC3C3C3` — argento | 142 / `FF830808` — rosso scuro | Rosa araldica |
| order_verdant_oak | 2 / `FF284E19` — verde bosco | 5 / `FFFCDE90` — oro pallido | Quercia/albero ampio |
| order_silver_wolf | 205 / `FF1C2A50` — blu notte | 250 / `FFFFFFFF` — bianco | Lupo di profilo |
| order_solar_eagle | 148 / `FF6C1512` — cremisi scuro | 143 / `FFF4CA14` — oro solare | Aquila ad ali aperte, distinta da quella dei regni imperiali |
| order_gilded_lance | 4 / `FF793191` — porpora | 15 / `FFF7BF46` — oro | Lancia verticale |
| order_desert_scorpion | 15 / `FFF7BF46` — sabbia dorata | 116 / `FF0B0C11` — quasi nero | Scorpione |
| order_dune_wind | 72 / `FF00667F` — petrolio | 228 / `FFF2EAD6` — avorio | Motivo curvo di vento, semplice |
| order_steppe_drake | 10 / `FF429081` — verde giada | 116 / `FF0B0C11` — quasi nero | Drago/creatura serpentina |
| order_crimson_horde | 142 / `FF830808` — rosso scuro | 250 / `FFFFFFFF` — bianco | Arma ricurva o ascia, silhouette marcata |
| order_sea_drake | 233 / `FF112038` — blu profondo | 238 / `FF72BFC0` — turchese chiaro | Creatura marina, diversa dal drago della steppa |
| order_storm_raven | 239 / `FFC2D3D3` — grigio chiaro | 100 / `FF332C4D` — viola quasi nero | Corvo di profilo, distinto dal rapace in volo |
| order_wild_hunt | 231 / `FF5F3F0E` — terra scura | 250 / `FFFFFFFF` — bianco | Cervo/corna ramificate |
| order_frost_boar | 3 / `FFB4F0F1` — ghiaccio | 159 / `FF26406D` — blu acciaio | Cinghiale compatto |

Gli ordini nordici Sea Drake e Storm Raven seguono required_module=NavalDLC;
nessun loro banner deve richiedere il DLC per caricare gli altri 13 ordini.
I default, dove possibile, usano il catalogo Native anche per questi due.

Controlli prioritari tra rivali: Steel Lily/Ebon Falcon, Steel Lily/Silver Wolf,
Verdant Oak/Silver Wolf, Solar Eagle/Gilded Lance, Desert Scorpion/Crimson Horde,
Steppe Drake/Crimson Horde e Sea Drake/Storm Raven. Ebon Falcon e Desert Scorpion
invertono volutamente chiaro/scuro; Steel Lily/Silver Wolf richiedono figure
molto diverse perché la famiglia cromatica è simile. Verificare tutte le
rivalità XML, incluse quelle dichiarate da un solo lato, non solo queste coppie.

Se il simbolo desiderato non esiste o è poco leggibile, scegliere un motivo
nativo distinto prima del codice finale. Non inventare asset o ID e non rendere
necessario un pacchetto aggiuntivo soltanto per rispettare letteralmente il nome.
La scelta del sostituto resta da rivedere visivamente, non un fallback casuale.

## 6. Applicazione e lifecycle

Proposta: piccolo OrderBannerService con validazione, template per orderId,
creazione di copie e applicazione a clan/party. Non inglobare nuova diplomazia
o modificare il framework dei componenti per una funzione cosmetica.

- Cache per sessione delle definizioni validate, non oggetti grafici persistenti
  in un file parallelo. Inizializzazione dopo BannerManager; UI/client assenti
  non devono causare creazione prematura di BannerVisual.
- Ogni clan/party riceve una copia indipendente con new Banner(template).
  Anche il fallback copiato dal patrono deve evitare riferimenti condivisi.
- Clan dell'organizzazione: assegnare Banner, Color e Color2 prima delle
  notifiche/visualizzazione; verificare UpdateBannerColor per impedire che
  ricolorazioni native successive ripristinino dati incoerenti. Nessun regno
  patrono viene modificato.
- Party territoriali ed erranti: SetCustomBanner dopo creazione, con orderId
  risolto dai registri BKO. Non riconoscere un party dalla sola presenza di
  soldati dell'ordine: lord e guarnigioni possono averli reclutati legittimamente.
- Trasformazione: riapplicare soltanto se serve dopo conversione del componente,
  inclusa quella differita fino alla fine di MapEvent. Non creare un nuovo party.
- Conquista/transfer: ordine stabile, clan politico cambia; conservare banner
  e verificare invalidazione della UI e dell'icona. I marker del feudo restano nativi.
- Successione GM: clan stesso, banner stesso; nessun nuovo stendardo casuale.
- Save/load: CustomBanner è già serializzato dal gioco. Nei registri validi
  riapplicare una volta le definizioni XML correnti alla sessione, rendendo
  possibile correggere una palette tra test. Nessuna migrazione dei vecchi clan
  erranti e nessuna nuova campagna obbligatoria per il solo dato cosmetico se
  il salvataggio usa già la nuova struttura supportata.
- XML assente/invalido: conservare l'identità salvata se valida e diagnosticare;
  non azzerare uno stendardo imposto da un'altra mod. Fuori dai party/clan BKO
  non applicare nulla.
- Non riscrivere banner ogni tick e non contrastare continuamente altre mod
  che aggiornano l'aspetto. Documentare ordine di applicazione e rilevare una
  divergenza, senza promettere compatibilità universale.
- Party quest rivale attualmente non affiliato: escluso finché non esiste un
  riferimento d'ordine persistente affidabile. La somiglianza del roster non basta.

### Nome della compagnia

Spawn territoriale attuale: {ORDER_NAME} Vanguard; spawn errante:
{ORDER_NAME} Errant Company. La conversione passa party.Name e può conservare
Vanguard. Proposta minima: sulla trasformazione aggiornare il nome in Errant
Company preservando orderId e partyId; nessuna classificazione dal testo.
Non aggiungere nuovi menu o un indicatore gestionale per distinguere i tipi.

## 7. Fasi e criteri di completamento

### B0 — Catalogo, palette e verifica visiva

Ricontrollare versione/catalogo e definizioni attive. Associare i 15 motivi agli
ID delle icone Native nell'editor o in un'anteprima eseguita nel gioco. Escludere
default riservati ai regni; conservare una tabella ID/material/texture_index e
codice esportato. Testare sfondo uniforme, simbolo centrale e silhouette a zoom
normale/ridotto, anche senza colore. Colori già definiti qui, figure da verificare.
Uscita: nessun ID inventato, 15 codici utilizzabili e distinguibili; se un motivo
manca, alternativa documentata. Non dichiarare il rendering riuscito dai soli XML.

### B1 — Modello e parser XML

Aggiungere definizione opzionale Banner nel modello/parser e servizio minimo
di validazione. Controllare formato prima e catalogo dopo inizializzazione.
Aggiornare XML distribuiti soltanto nella futura IMPLEMENT, con codici B0.
Uscita: ordini con campo assente, valido, invalido e modulo opzionale assente
caricano correttamente; diagnostica per ordine, nessun crash da banner vuoto.

### B2 — Clan e party, senza patch native

Applicare copie indipendenti a organizzazione/spawn/transfer/trasformazione e
session load. Preservare MapFaction/ActualClan, identità dei feudi e roster.
Rendere corretto il nome dell'errante trasformato. Verificare ciò che appare
nella targhetta nativa e come viene aggiornata su conquista/load.
Uscita: modello, banner del clan e CustomBanner corretti per registri BKO;
nessun cambiamento a lord, banditi, guarnigioni, clan/regni patroni o diplomazia.

### B3 — Bandiera fisica sulla mappa: verifica condizionata

Provare territoriali/erranti senza Hero, confrontando targhetta e portabandiera.
Prima di coding: identificare firma/metadati di SandBox.View e il punto minimo
di estensione, eventuali consumer/mod concorrenti e condizioni per truppe
non Hero in AddCharacterToPartyIcon. Verificare anche il refresh della UI:
SetVisualAsDirty non prova che _isPartyBannerDirty venga aggiornato.

Preferire estensione nativa supportata; se insufficiente, valutare una patch
ristretta al rendering dei soli party BKO identificati dai registri. Preservare
metodo originale per altri party, colori diplomatici, rappresentante visivo,
equipaggiamento reale, animazioni e cache. Non cambiare LeaderHero, Hero.Clan
o ActualClan; non sostituire globalmente GetVisualPartyLeader.

Non prescrivere ora un Prefix/Transpiler specifico: il singolo getter Banner
non è il consumer del portabandiera e la sola iniezione di bannerKey può
esporre un percorso non Hero non ancora collaudato. Documentare il costo e
il risultato della VALIDATE prima di IMPLEMENT. Niente rimozione globale di
controlli, copie intere di MobilePartyVisual o patch che obblighino tutte le
compagnie della campagna a mostrare bandiere.

Uscita: fattibile/condizionato/non verificato con evidenze. Una bandiera corretta
nei dati o nella targhetta non chiude il requisito «riconosco subito l'ordine
sulla mappa» se la resa pratica è insufficiente. In caso di costo eccessivo,
discutere il risultato senza introdurre automaticamente un capitano o altra UI.

### B4 — Persistenza, diagnostica e compatibilità

Eseguire matrice seguente e verificare mutabilità/cache. Nessun nuovo ID
saveable necessario per una definizione XML se lo stato usa Banner nativo e
registri esistenti; registrare nuove strutture solo se effettivamente introdotte.
Uscita: load/conquista/successione mantengono ordine e diplomazia, aggiornamenti
grafici non duplicano entità né condividono banner tra ordini.

### B5 — Collaudo di riconoscibilità e chiusura M5

Mostrare sulla mappa almeno due rivali e due ordini della stessa cultura;
identificarli a zoom normale/ridotto senza tooltip; ripetere prima/dopo conquista
e trasformazione. Provare contesti diurno/notturno e terreni diversi.
Misurare errori di riconoscimento e confusione con alleanza/ostilità, non soltanto
assenza di crash. Poi usare gli stendardi nel collaudo di M0/M4.
Solo questa prova supporta «validato nel design» per l'identità visiva.

## 8. Diagnostica e comandi

Riutilizzare EnableDebugLogging MCM, bko.debug e CampaignDiagnosticsLogger;
stesso JSONL con rotazione e failure isolation. Eventi proposti:
order_banner_config_validated/invalid/missing, order_banner_applied/skipped,
order_banner_visual_mismatch e order_banner_restored.

Campi: order_id, party_id/clan_id, tipo territorial/errant/organization,
motivo spawn/load/transfer/transformation/succession, codice previsto/effettivo,
background/icon/color ID, ActualClan/MapFaction prima-dopo e LeaderHero,
esito/ragione fallback. La diagnostica deve distinguere dati, targhetta e
rendering fisico; un banner_code corretto non prova una bandiera visibile.
Log solo su applicazioni/variazioni, niente spam orario o log di ogni frame.

| Comando | Proposta |
| --- | --- |
| bko.banner_info <order_id> | Sola lettura: configurazione, validazione, clan e party associati, Banner/CustomBanner effettivi e tipo di appartenenza. Non crea clan, Hero, party o BannerVisual. |
| bko.validate_banners [order_id] | Sola lettura di riferimenti/copie e divergenze; output non dichiara superato il test grafico. |
| bko.reapply_banner <order_id> | Mutazione debug esplicita sui soli oggetti BKO già registrati, usando il servizio reale; utile se cache/UI non si aggiornano. Nessuno spawn implicito. |
| bko.spawn_patrol / bko.spawn_roaming | Esistenti: riutilizzare per confronto visivo, insieme a organization_info, simulate_siege_fall e test_grandmaster_death. |

Niente comando che cambia globalmente i colori dei regni o una scansione di
tutti i party a ogni frame. Aggiornare help e messaggi leggibili; debug false
non deve creare file o introdurre notifiche ripetute.

## 9. Matrice di test

| Caso | Risultato atteso |
| --- | --- |
| 13 ordini base, 15 con NavalDLC | Banner definiti soltanto per contenuti attivi; assenza DLC non produce errori sugli altri ordini. |
| Banner assente in sub-mod | Comportamento precedente/fallback conservato e diagnosi esplicita. |
| Code vuoto, meno di 20 token, resto finale, non interi, ID inesistenti o troppi livelli | Nessun banner invalido applicato, ordine ancora disponibile, nessun accesso a indici vuoti. |
| Colore ARGB desiderato fuori palette | Riferimento non inventato o conversione silenziosa; usare ID attivo, registrare il problema. |
| Clan organizzazione, territoriale e errante dello stesso ordine | Stessa identità; copie distinte e appartenenze previste. |
| Due capitoli dello stesso ordine in regni diversi | Stesso stendardo, diplomazia/indicatori nativi differenti e corretti. |
| Territorialità con LeaderHero null | Dati e targhetta corretti; bandiera fisica provata esplicitamente, senza nuovo eroe. |
| Capitolo conquistato e pattuglia mantenuta | Owner/fazione cambiano, identità dell'ordine resta; UI e cache aggiornate. |
| Downgrade/espulsione e trasformazione durante/fuori MapEvent | Stesso party/roster, stesso banner; nome errante, nessun duplicato o banner del patrono riapparso. |
| Morte GM e successore | Clan/stendardo stabili, nessun reset grafico o modifica al roster. |
| Save/load, modifica palette tra sessioni, campo rimosso/invalido | Applicazione della politica XML corrente/fallback, senza migrazione clan o salvataggi paralleli. |
| Mutare la copia di un party | Altro party, template e clan patrono non cambiano. |
| Nomeparty, portabandiera, tende/insediamento, battaglia e mare | Superfici valutate separatamente; non correggere indicatori del feudo o equipaggiamento per ampliare il perimetro. Limiti documentati. |
| Party vanilla, bandito, lord con truppe BKO o bersaglio quest non affiliato | Nessuna assegnazione BKO basata sul roster o nome. |
| Catalogo di una total conversion / mod di banner o rendering | Riferimenti risolti sul catalogo attivo; originali conservati fuori BKO, conflitti segnalati senza lotta ogni tick. |
| Lunga sessione e molti party | Nessuna ricreazione continua di banner/texture/entità; cache e debug controllati. |
| Zoom ridotto, rivali, stessa cultura, colori simili | Identificazione dal simbolo; nessuna dipendenza esclusiva dal colore. |

Test mirati necessari per validazione di codici/riferimenti e isolamento delle
copie; niente suite che replica soltanto getter. Per rendering e save/load
servono prove nel gioco con campagne e salvataggi dedicati.

Build futura di verifica, senza deploy:

```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Lavorare nel checkout principale, preservando gli interventi dell'altra chat.
Ricontrollare target BUTR se SDK cambia. Deploy soltanto su richiesta; gioco,
decompilati e vault restano in sola lettura durante piano/build di verifica.

## 10. Consegna e limiti residui

Per ciascuna fase: base verificata, diff, build/errori/warning, configurazione,
log ed evidenze visive. Distinguere codice implementato, verifica statica,
collaudo in gioco e risultato di riconoscibilità. Allegare immagini dal test
reale per le figure, senza usare mockup come prova della resa nativa.

Le scelte ancora da verificare sono gli ID semantici dei 15 simboli e il
percorso del portabandiera senza Hero. Non impediscono di avere questo piano
e una palette concreta, ma impediscono di dichiarare pronta una soluzione
grafica completa o garantire che non servirà una patch mirata.
