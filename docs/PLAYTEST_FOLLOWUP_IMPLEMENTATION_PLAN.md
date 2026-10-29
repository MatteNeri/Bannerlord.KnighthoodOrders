# Piano — revisione dopo i primi test di equipaggiamenti e interfaccia

**Attuazione del 16/10/2026:** codice e contenuti P0–P6 realizzati nel checkout
principale su richiesta dell'utente; integrazione e controlli offline P7 eseguiti.
I criteri che richiedono gioco, rendering e playtest restano aperti: non è stato
eseguito deploy. Dettagli, API, compatibilità dei salvataggi ed evidenze nel
[resoconto dell'implementazione](PLAYTEST_FOLLOWUP_IMPLEMENTATION_RESULTS.md).
I paragrafi seguenti conservano lo stato storico della pianificazione.

Data: 16/10/2026. Base: checkout principale `main`, HEAD `6033199`, con
modifiche locali estese già presenti. I riscontri sotto riguardano il contenuto
del checkout, non soltanto il commit. Stato: design e piano documentati su
richiesta; nessuna implementazione C#/XML, build, prova in gioco o deploy in
questa attività di pianificazione. Decisioni residue confermate il 16/10/2026,
con cavalli e bardature attuali conservati: dettaglio nella sezione 9.

Riferimenti: [specifica, D-07](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md),
[roster](ORDER_ROSTER_EQUIPMENT_IMPLEMENTATION_PLAN.md),
[manifest contenuti](ORDER_ROSTER_EQUIPMENT_CONTENT_MANIFEST.md),
[interazioni e progressione](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md),
[menu e lore](CHAPTER_MENUS_AND_ORDER_LORE_PLAN.md),
[Favore e UI](FAVOR_AND_CHAPTER_UI_IMPLEMENTATION_PLAN.md).

## 1. Problema ed esperienza desiderata

I primi test dell'utente segnalano cavalieri con arco molto più efficienti dei
ruoli a piedi, dotazioni secondarie ordinarie, banda di quest finita lontano
dalla sede dopo sconfitta/cattura del giocatore, offerte di armeria con etichette
duplicate, menu poco comprensibili, adesione poco percepibile e icona del Favore
assente. Sono osservazioni dell'utente, non test eseguiti da Codex.

Risultato desiderato: riconoscere la dotazione speciale di un ordine, affrontare
una minaccia locale culturalmente coerente e comprendere privilegi e progressione
prima di spendere risorse. Le nuove schermate rendono leggibili sistemi esistenti;
non aggiungono obblighi gestionali, produzione, nuove quest o un'economia separata.
Gli ordini devono continuare a funzionare autonomamente senza aprire questi menu.

## 2. Decisioni confermate e precedenze

- Dotazioni degli ordini con oggetti speciali, comprese armi secondarie,
  munizioni e armi da lancio; superata la scelta D-06 di lasciare dotazioni
  secondarie native. Il potenziamento va calibrato per ruolo, senza promettere
  che rendere speciali gli oggetti risolva automaticamente il divario di efficacia.
- Banda della quest composta solo da banditi associati alla cultura
  dell'insediamento d'origine: per esempio cultura khuzait → steppe bandit.
  Nessun campione vlandiano o altro regolare inserito come comandante.
- Forza della banda proporzionata al party del giocatore, con limite inferiore
  e superiore. Default numerici di collaudo confermati nella sezione 9.
- Reclutamento e armeria sono due schermate custom BKO, ispirate alla struttura
  nativa ma con regole e transazioni BKO. Riutilizzare componenti e asset
  disponibili senza sostituire globalmente commercio/reclutamento vanilla.
- Reclutamento in elenco di offerte con limiti di slot espliciti; nessun ritratto
  supplementare del Precettore o anteprima del personaggio non necessaria.
- Armeria e reclutamento devono seguire il flusso delle schermate native mostrate
  dall'utente: elenco/slot, tableau dove utile e riepilogo semplice. Mostrare oro,
  Favore, requisiti e quantità. Evitare pannelli comparativi o funzioni decorative.
  L'inventario personale non viene caricato come lista di oggetti vendibili o
  trasferibili.
- Nessuna vendita dall'armeria. Oggetti e truppe futuri restano visibili con
  lucchetto e tooltip dei requisiti; il testo accompagna sempre l'icona.
- Stato bloccato per requisito distinto da risorse insufficienti o servizio
  sospeso. Mostrare insieme tutti i requisiti mancanti.
- Selezione prima della conferma; annullamento senza effetti su oggetti,
  roster, equipaggiamento, oro o Favore. La conferma applica una transazione
  validata, senza esiti parziali o doppie spese.
- Menu con azioni dirette e riepiloghi leggibili; rimuovere il contenitore
  generico “Order Logistics”. Adesione esplicita con risposta del Precettore;
  rango iniziale 1 conservato. Correggere l'indicatore del Favore.

Queste decisioni superano la navigazione di acquisto/requisizione nei vecchi
menu e dialoghi e la rinuncia precedente a schermate dedicate per questi due
servizi. La sala capitolare resta un hub contestuale, non diventa una schermata
gestionale a schede. Restano consegna in qualsiasi capitolo dello stesso ordine,
progressione separata dal Favore, requisiti sociali e simulazione autonoma.

L'armeria mantiene lo sblocco per rango numerico in qualsiasi capitolo
completato, senza aggiungere un gate di tier: D-06 non è stata superata su questo
punto. Il reclutamento conserva rango e tier della sede come requisiti distinti.
Testi di gioco inglesi, documentazione italiana; preservare ID e localizzazione.

Aggiornamento successivo: la richiesta D-08 dell'utente riduce la UI custom e
introduce slot di reclutamento progressivi. Default implementato da collaudare:
Rank 2 = 1 slot, +1 ogni due ranghi; tier 1/2/3 con cap 1/3/5. Ogni slot equivale
a un pacchetto XML (2 Squire o 1 Knight). Il limite si applica per visita, senza
quote stagionali o modifiche alla guarnigione. Vedi [specifica D-08](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md).

## 3. Evidenze tecniche e limiti della verifica

| Riscontro nel checkout | Implicazione / stato |
| --- | --- |
| `spnpccharacters.xml`, Sea Drake Knight: arma BKO e due `northern_throwing_axe_1_t1` | Dotazione secondaria debole verificata staticamente; superiorità complessiva degli arcieri riportata dal playtest, non misurata qui. |
| `KnighthoodOrderQuest.SpawnOutlawQuestParty`: `vlandian_champion`, fazione `mountain_bandits`, conversione a `BanditPartyComponent`, ordine iniziale di pattugliamento | Composizione incoerente dimostrata; l'ordine iniziale non costituisce un vincolo territoriale persistente. |
| Native `AiVisitSettlementBehavior.CalculateVisitHideoutScoresForBanditParty` valuta rifugi della cultura del party e bottino/prigionieri; `AiLandBanditPatrollingBehavior.AiHourlyTick` usa la sede del party | Spiegazione plausibile dello spostamento dopo la cattura. La sequenza concreta non è stata riprodotta da Codex. |
| `AddOrderArmorySubmenu`: ogni riga scrive `BKO_ARMORY_ITEM_TITLE` | Variabile globale condivisa coerente con etichette duplicate nello screenshot. Se il vecchio percorso resta durante la transizione, correggerlo prima del collaudo. |
| `TryJoinOrder` e `bko_preceptor_join_order` | Adesione assegna rango 1 e ritorna allo stesso nodo con messaggio informativo; manca una risposta dedicata nel flusso. |
| `OrderMapBarPatches`, `OrderConversationPatches`: attributi sui metodi senza annotazione di classe; `SubModule.OnSubModuleLoad` chiama `PatchAll()` | Forte candidata alla mancata registrazione delle patch UI. Confermare con introspezione della Harmony installata e log, non dichiarare il problema risolto aggiungendo soltanto un attributo. |
| `GetOrCreatePreceptor` conserva `ChapterData.PreceptorHero` | Esiste già un Hero utilizzabile per il ritratto; il template CharacterObject non è l'unica rappresentazione. |
| `TryGetChapterRequisition` e conseguenze del dialogo | Pacchetti di 2 Squire / 1 Knight, acquisto con oro e Favore, senza prelievo dalla guarnigione. Non presentare scorte finite inesistenti. |

Fonti native lette nello snapshot locale
`C:\code\M&B_Bannerlord_Decompiled\decompiled`, descritto come v1.5.5 in
`CONTEXT.md`; `supported-game-versions.txt` dichiara v1.5.5. Hash e firme degli
assembly installati non sono stati ricontrollati in questa pianificazione.

Punti nativi pertinenti:

- `CampaignSystem/Helpers/InventoryScreenHelper.cs`: `OpenScreenAsTrade`.
- `CampaignSystem/TaleWorlds.CampaignSystem.Inventory/InventoryLogic.cs`:
  `Initialize`, `AfterTransfer`, logica di prezzo e conferma; la transazione
  nativa non rappresenta automaticamente la seconda valuta BKO.
- `CampaignSystem.ViewModelCollection/...GameMenu.Recruitment/RecruitmentVM.cs`:
  costruzione da notabili e `OnDone`, che consuma `Hero.VolunteerTypes`.
- Nella stessa cartella `RecruitVolunteerVM` e `RecruitVolunteerOwnerVM`:
  riferimenti al fornitore Hero, prezzi e presentazione delle truppe.
- `...Map.MapBar/MapInfoVM.cs`, `MapInfoItemVM.cs` e view Gauntlet di
  conversazione mappa/missione: punti già esaminati dal piano Favore.

Esito: modifiche dati/menu e transazioni dedicate fattibili staticamente;
riuso effettivo di prefab/widget nativi, anteprima equipaggiamento, caricamento
icone, lifecycle e contenimento AI restano condizionati alla verifica P0 e al
collaudo. Nessuna compatibilità universale o qualità del gameplay dimostrata.

## 4. Regole per l'implementazione

Questa sezione applica le decisioni confermate, completate dalla sezione 9.
Le strategie tecniche restano da verificare in P0; i default di collaudo accettati
non costituiscono bilanciamento validato in gioco.

### 4.1 Dotazioni speciali complete

Produrre una matrice per ordine/ruolo/slot, includendo Squire, Knight e relativa
dotazione del Precettore. Rendere esplicito l'elenco degli slot coperti: armi,
scudi, munizioni e protezioni personali. Cavalli e bardature restano quelli
attualmente definiti, con gli stessi ID e statistiche: nessuna variante BKO,
nessun nuovo cavallo o finimento e nessuna sostituzione di questi slot.
Riutilizzare modelli nativi per i nuovi oggetti personali e mantenere ID BKO stabili.

Speciale non significa identico tra ruoli: scudieri veterani e cavalieri devono
restare distinti. Scegliere confronti nativi pertinenti, verificare statistiche
effettive degli ItemObject/armi forgiate, non soltanto nome e tier dichiarato.
Nessuna modifica automatica a skill, numero di faretre/asce, velocità o AI per
compensare il divario. Evitare un aumento proporzionale indiscriminato di tutte
le armi a distanza. Aggiungere offerte coerenti al catalogo XML e aggiornare il
manifest senza duplicare manualmente tutte le statistiche.

Conservare `is_merchandise="false"`, politica di valore base e vendita/fusione
successiva di D-06, salvo decisione dedicata. Il divieto di vendita riguarda
questa armeria, non i mercati normali dopo l'acquisto.

### 4.2 Banda locale, composizione e scala

Risoluzione cultura → fazione/pool di banditi tramite configurazione XML;
verificare truppe e template realmente disponibili nel modulo attivo.
Non usare il proprietario politico come sostituto della cultura e non scegliere
il primo clan bandito disponibile in caso di dati mancanti. Per culture custom
senza pool valido: offerta indisponibile con diagnosi leggibile, finché il modulo
non fornisce la mappatura. Nessun ricorso silenzioso a regolari vanilla.

Scala confermata: valutare una volta, all'accettazione, una forza del party
che tenga conto di quantità e qualità delle truppe; generare un roster bandito
con target proporzionale entro limiti di numerosità e qualità configurabili.
Non copiare il roster del giocatore e non introdurre banditi con statistiche
scalate artificialmente. Usare un'API di valutazione verificata della versione
attiva, considerando eventuali modelli di altre mod; evitare formule sui tier
che presumano tutti gli alberi vanilla. Escludere prigionieri e unità non
combattenti; includere i feriti come recuperati e limitarsi al party principale,
inclusi giocatore e compagni, secondo la sezione 9.

Default di test confermati: forza target 80% del party principale, 15–80 uomini,
esperti al massimo 25% e area locale da 6 ore di percorso con confine esterno
da 8 ore per inseguimenti, alla velocità di riferimento fissa del bersaglio.
Registrare questi valori negli XML; restano da collaudare. Il minimo crea una
sfida anche per party piccoli; il massimo evita
una corsa agli armamenti contro eserciti. Sconfitte, rinforzi e guarigione del
giocatore non rigenerano né ridimensionano il bersaglio già creato. Questo limita
il ricalcolo opportunistico, ma non elimina l'abuso di accettare con un party
ridotto e rinforzarsi dopo: valutarlo senza aggiungere vincoli gestionali ora.

Il bersaglio resta una minaccia attorno all'insediamento d'origine, con inseguimenti
limitati e rientro nell'area dopo gli incontri. Verificare se controlli per-party
ed eventi nativi bastano a impedire che l'AI bandita lo trasferisca stabilmente
in un rifugio lontano. Se non bastano, confrontare componente BKO dedicato e
intervento circoscritto prima del coding; niente patch globale sui banditi.
Preservare ostilità e normale attaccabilità del solo bersaglio.

Il diario spiega area, obiettivo, scadenza e stato della banda. Conservare i
superstiti dopo sconfitta/cattura; verificare esiti quando il bersaglio viene
distrutto da terzi. Riutilizzare le regole attuali di premio/fallimento salvo
incoerenze da segnalare, senza aggiungere ricompense automatiche.

### 4.3 Dati e transazioni condivisi

Separare lettura dell'offerta, verifica dei requisiti e applicazione dell'acquisto.
Schermate, tooltip e percorsi di dialogo residui devono usare le stesse regole.
Ogni offerta ha ID stabile, quantità/pacchetto, costi e lista dei requisiti;
nessuna etichetta globale condivisa tra righe.

Conservare inizialmente le unità economiche correnti: 2 Squire per pacchetto,
1 Knight per pacchetto. Non dividere arbitrariamente il prezzo del pacchetto
tra due scudieri; mostrare quantità e prezzo del pacchetto e selezionare multipli
interi. Rango/tier e prezzi correnti sono default di regressione, non valori
nuovamente bilanciati. Per contenuti modulari estendere il contratto XML con
campi dal significato esplicito e fallback compatibili: non riusare costi legacy
della conversione che oggi non rappresentano questa transazione.

La conferma ricontrolla ordine, appartenenza, relazione, capitolo, rango, tier
ove previsto, risorse, offerta e quantità; applica una sola volta costi e risultati.
Prevenire overflow, quantità negative, doppio clic e selezioni divenute invalide.
Nessuna spesa parziale: validazione completa prima di mutare, con ripristino
controllato se l'applicazione fallisce. Annullamento/chiusura non eseguono commit.

Non aggiungere stock finito, prelievo dalla guarnigione, quote stagionali,
produzione, sconti o cooldown come conseguenza della nuova UI. Se manca uno
stock nel dominio, la schermata non mostra un numero di disponibilità inventato.
Verificare la capacità party con il modello attivo; se la selezione supera il
limite, mostrare un avviso e richiedere conferma esplicita, senza blocco rigido.

### 4.4 Due schermate BKO

**Reclutamento:** lista di offerte, ritratto del Precettore esistente, dettagli
della truppa, requisiti soddisfatti/mancanti, quantità per pacchetto, selezione
e totale oro/Favore. Rango e livello del capitolo sono indipendenti. Nessuna
scrittura in `VolunteerTypes` e nessuna promozione del Precettore a notable per
adattarsi al VM vanilla. Se manca il referente, nome dell'ordine e sede bastano.

**Armeria:** catalogo esclusivo BKO a sinistra, anteprima del personaggio o del
compagno al centro, dettaglio/confronto e riepilogo a destra. Il confronto può
leggere l'equipaggiamento indossato senza popolare un inventario trasferibile.
Anteprima su copie temporanee: nessuna modifica reale prima della conferma;
acquisti nell'inventario del party, senza auto-equipaggiamento, come confermato.
Oggetti bloccati consultabili e provabili visivamente se il componente lo consente,
ma non aggiungibili alla selezione. Non creare funzionalità di equipaggiamento
o commercio aggiuntive per imitare ogni comando della finestra vanilla.

Il backend accetta soltanto ID del catalogo attivo e quantità acquistate: nessun
comando inventario → armeria, nessun pagamento al giocatore, nessun oggetto
personale usato come valuta. Evitare un normale trade con controlli soltanto
nascosti. Oro/Favore correnti e costo totale sono sempre identificabili.

Aspetto comune: lucchetto per requisito non raggiunto, messaggi diversi per
risorse insufficienti e relazione negativa; contrasto leggibile senza affidarsi
solo al colore. Per esterni/altri ordini non presentare il Favore del proprio
ordine come spendibile. Riprendere asset/prefab nativi compatibili, mantenendo
VM e conferma BKO: nessuna copia delle fonti decompilate nel repository.

### 4.5 Hub, dialoghi e Favore

Gerarchia confermata: consegna pronta → incarichi → reclutamento → armeria →
Precettore → informazioni sul capitolo → ritorno. Le azioni context-sensitive
restano tali; niente contenitori generici per pochi collegamenti.

Riepilogo in tre blocchi brevi: identità e sede; livello/presidio; appartenenza,
rango, punti verso il prossimo rango, Favore disponibile/cap e relazione.
Distinguere cap del Favore dalla soglia di progressione. Al rango massimo non
mostrare una falsa soglia successiva; gli esterni non hanno rango 0 visualizzato
come carriera attiva. Non dichiarare stati della pattuglia non effettivamente noti.

Informazioni edificio in “Chapter information”, con effetti descritti in termini
di gioco; eliminare “applied via Settlement Building”. Rimuovere “Order Logistics”;
conservare eventuali azioni feudali nel contesto del proprietario e costruzione
nella gestione nativa. Usare nomi diretti per incarichi, armeria e reclutamento.

Adesione: richiesta → spiegazione breve di appartenenza/rango 1/Favore → scelta
esplicita del giuramento → risposta del Precettore con aggiornamento dello stato.
Annullare prima del giuramento non modifica l'appartenenza. Promozioni successive
con feedback distinto, senza nuove cerimonie obbligatorie o premi non decisi.
Il dialogo offre spiegazioni e apre i servizi senza duplicare le transazioni.

Ripristinare l'icona C del Favore nella barra accanto all'Influenza e durante il
dialogo appropriato, secondo il piano UI precedente. Verificare barra espansa,
saldo zero, accrediti/spese, sospensione e refresh dopo adesione. Il test va da
patch registrata a dato letto, asset caricato e widget visibile: nessun successo
dedotto da una build. Conservare tutte le voci e risultati UI di altre mod.

## 5. Sequenza di implementazione e criteri di uscita

| Fase | Lavoro | Criterio di uscita |
| --- | --- | --- |
| P0 — Base e fattibilità | Rileggere diff locali e istruzioni; verificare versione/assembly, registrazione Harmony, loader e risorse native delle due UI. Tradurre i parametri confermati in configurazione XML, censire gli slot personali escludendo cavalli/bardature e definire il contratto offerte XML. Documentare punti di estensione. | Elenco di file/API e default tracciabile; strategia concreta per UI e AI, senza dipendenze implicite da metodi globali. Se serve prototipo runtime per sciogliere un vincolo, esplicitarne scopo e richiederlo separatamente. |
| P1 — Difetti e feedback immediati | Correggere registrazione/lifecycle/asset del Favore, etichette duplicate se percorso ancora attivo, adesione e riepiloghi. | Favore visibile in gioco, righe corrette, giuramento comprensibile, nessuna variazione involontaria dell'economia. |
| P2 — Banda della quest | Implementare pool culturali XML, scala limitata all'accettazione, contenimento locale e diario; gestire salvataggio, sconfitte e cleanup. | Solo banditi corretti, limiti rispettati, superstiti locali e nessun duplicato dopo load; test anche di cultura custom senza mapping. |
| P3 — Dotazioni | Inventario slot e confronti nativi, oggetti BKO mancanti, roster e cataloghi XML, manifest aggiornato. | Slot nel perimetro coperti, ID risolti, nessun oggetto speciale solo nominale; mantenuti ruoli e munizioni. Equilibrio ancora soggetto al playtest. |
| P4 — Offerte e transazioni | Introdurre lettura/validazione/conferma condivise; XML esplicito per pacchetti e requisiti; adattare temporaneamente i vecchi ingressi. | Test pertinenti di costi, fallimento senza effetti, annullamento e conferma unica; risultati uguali tra vecchio e nuovo percorso. |
| P5 — Reclutamento custom | VM/view BKO, referente, pacchetti, lucchetti, tooltip e riepilogo; ingresso diretto dall'hub. | Reclutamento completo senza consumo di volontari o guarnigione; nessuna offerta nascosta soltanto perché manca il rango. |
| P6 — Armeria custom | VM/view BKO, catalogo, confronto/anteprima, selezione, prezzi e conferma; nessun inventario vendibile. | Acquisti funzionanti, vendite impossibili anche nel backend, anteprima reversibile e identità corretta di ogni riga. |
| P7 — Integrazione e collaudo | Completare navigazione, rimuovere ingressi duplicati superati, verificare input/lifecycle/save/load e fare playtest comparativo dei ruoli. | Matrice sotto compilata con esiti e limiti; nessuna dichiarazione di bilanciamento o compatibilità basata sulla sola build. |

P2/P3 sono indipendenti dalle nuove finestre; P5/P6 dipendono da P0/P4.
Diff piccoli e verificabili per fase nel checkout principale, preservando il
lavoro locale. Nessun worktree, aggiornamento dipendenze o deploy implicito.
L'attuazione delle fasi richiede una successiva richiesta di implementazione.

## 6. Lifecycle, salvataggi, prestazioni e compatibilità

- UI: selezione/anteprima sono transitorie. Chiudere/rilasciare movie, layer,
  focus, callback e subscription a uscita, cambio contesto e fine campagna.
  Testare ritorno da enciclopedia, dialogo mappa/scena e nuova campagna nella
  stessa sessione. Nessuna mutazione per semplice lettura o hover.
- Quest: il roster generato e `_targetParty` rappresentano il bersaglio già
  creato. Al load non rigenerare dalla forza corrente del giocatore. Verificare
  quali dati aggiuntivi servono per area/cultura/origine; nuovi campi save con
  ID univoci e gestione dei valori assenti. Quest già attive non vanno sostituite
  o ripopolate: descrivere la compatibilità effettiva dei vecchi save e limitare
  eventualmente la nuova generazione alle quest accettate dopo l'aggiornamento.
- XML: mappature banditi e offerte estendibili, validazione di pool vuoti,
  numeri negativi, limiti invertiti, ID mancanti e dipendenze opzionali. Non
  imporre un catalogo chiuso di 14 ordini al framework. Nessuna conversione truppe.
- Prestazioni: valutare la banda solo alla generazione; UI aggiornata su eventi
  pertinenti e variazioni di stato. Nessuna scansione del mondo o ricostruzione
  dei cataloghi per frame; caching con invalidazione quando cambiano i dati.
- AI: controlli soltanto sul party bersaglio BKO e pulizia alla fine della quest;
  nessun cambio globale di diplomazia o comportamento dei banditi. Verificare
  inseguimenti, sosta, cattura, battaglie con terzi e rientro dopo combattimento.
- Mod: preferire view/menu/eventi dedicati. Prima di una nuova patch o modifica
  alle patch esistenti registrare metodo, firma/versione, necessità, perimetro e
  interazioni. Preservare modelli attivi, altre voci della barra e altri layer;
  nessun override globale della finestra nativa per tutti i merchant/notabili.
- Diagnosi: log mirati a registrazione UI, risorsa mancante, conferma/rifiuto
  transazione, generazione/uscita dall'area della banda e cleanup. Separare dato,
  intenzione ed effetto; niente log per frame o contenuti privati estranei.

## 7. Verifica e criteri di accettazione

Build futura con BUTR SDK `1.1.0.124`, `net472`, C# 10:

```powershell
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Controllare errori/warning e ricontrollare i target se cambia lo SDK. Questa
build non deve copiare nel gioco. Deploy separato su richiesta. Test di
transazione e generazione significativi, verifiche XML e confronto degli
ItemObject runtime; evitare test che replichino soltanto l'implementazione.

| Area | Scenari minimi | Risultato richiesto |
| --- | --- | --- |
| Adesione/Favore | Esterno → membro; saldo zero; accredito/spesa; cap; relazione negativa; altro ordine; barra espansa; dialogo mappa/scena | Appartenenza esplicita, rango 1 comprensibile, icona una sola volta, saldo e tooltip corretti, nessun Favore spendibile presso l'ordine sbagliato. |
| Requisiti | Squire/Knight con rango insufficiente, tier insufficiente, entrambi, oro/Favore mancanti | Offerte visibili; lucchetto e motivi esatti; nessuna confusione tra sblocco e risorse. |
| Transazioni | Un pacchetto e multipli; acquisto di oggetti distinti; annullamento; doppio clic; risorse cambiate durante la finestra | Prezzi e quantità esatti; una sola applicazione; nessuna spesa parziale o ricompensa gratuita. |
| Armeria | Oggetto bloccato/sbloccato; cambio compagno; anteprima e annullamento; acquisto | ID/testo/costo corrispondenti; inventario personale non trasferibile; nessuna vendita; nessuna modifica reale da anteprima. |
| Quest | Cultura khuzait e un'altra; pool custom assente; party piccolo/medio/grande e di qualità diversa | Sole truppe bandite corrette, min/max rispettati, nessun fallback a campioni/regolari. |
| Quest lifecycle | Sconfitta e cattura, liberazione, salvataggio/caricamento, vittoria di terzi, scadenza e annullamento | Bersaglio coerente e locale, superstiti conservati, nessun respawn/premio doppio o party orfano. |
| Equipaggiamento | Audit di tutti gli slot coperti; battaglie comparabili a piedi/montate, campo aperto/assedio | Oggetti speciali risolti, uso corretto delle armi, ruolo riconoscibile; confrontare perdite/efficacia su più prove, senza pretendere parità in ogni scenario. |
| UI/lifecycle/mod | Due scale UI, tastiera/mouse e input supportati dal riuso scelto; riaperture; moduli opzionali presenti/assenti; altra UI mod se disponibile | Nessuna sovrapposizione, focus perso, layer duplicato, risorsa obbligatoria mancante o alterazione del servizio vanilla. |

Playtest solo con salvataggi di prova, senza sovrascrivere quelli principali.
Prima della consegna registrare separatamente: implementato, verificato
staticamente, collaudato in gioco e validato nel design. Il giudizio su chiarezza
e divario tra ruoli resta aperto finché non ci sono osservazioni pertinenti.

## 8. Completamento e verifiche residue

Completamento tecnico: banda culturale limitata e persistente; dotazioni speciali
nel perimetro fissato; due servizi dedicati senza vendite o variazioni economiche
implicite; requisiti visibili; menu e adesione chiari; Favore effettivamente visibile.

Decisioni di gameplay residue chiuse dalla conferma della sezione 9. Restano
verifiche tecniche P0 su API di forza/percorso, contenimento AI e riuso dei widget;
P3 deve censire gli ID nuovi e fissarne statistiche/prezzi coerenti con le fasce
accettate. Sono dettagli implementativi e parametri da collaudare, non autorizzazione
a cambiare le regole confermate. Eventuali impossibilità tecniche vanno segnalate
prima di introdurre un comportamento diverso. Cavalli e bardature restano esclusi
dai nuovi contenuti e dalle nuove offerte BKO.

Esito di questa attività: piano scritto e collegato alla specifica/roadmap;
nessun nuovo comportamento implementato o collaudato.

## 9. Decisioni residue confermate il 16/10/2026

Stato: pacchetto accettato dall'utente con correzione esplicita su cavalli e
bardature: conservare quelli attuali, senza nuove definizioni. Questa sezione
completa D-07. I numeri sono default iniziali di playtest confermati come punto
di partenza, senza evidenze sufficienti per dichiararli bilanciati.

| Tema | Decisione confermata | Motivazione e limite |
| --- | --- | --- |
| Perimetro oggetti speciali | Slot personali usati da Squire, Knight e Precettori: armi, scudi, munizioni e protezioni. Cavalli e bardature esclusi. | Dà una dotazione coerente all'intero ordine; scudieri e cavalieri conservano livelli di qualità distinti. Non richiede nuovi modelli 3D. |
| Cavalcature e bardature | Conservare esattamente le dotazioni attuali, con gli stessi oggetti e statistiche; nessuna nuova definizione o variante BKO. | L'utente considera già sufficientemente forti i cavalli nobili; non serve aggiungere cavalli o bardature speciali. |
| Forza bersaglio | Target pari all'80% della forza del party del giocatore, calcolata una volta all'accettazione, con banda fra 15 e 80 uomini. | Incarico ordinario affrontabile, con quantità adattata alla qualità dei banditi locali; min/max prevalgono sul rapporto e possono rendere la missione dura per party piccoli o facile per eserciti grandi. Non promette un tasso di vittoria. |
| Chi conta nella forza | Solo il party principale, inclusi giocatore, compagni e soldati combattenti, feriti valutati come recuperati; esclusi prigionieri, civili e altri party dell'armata. | Evita una scala dipendente da rinforzi temporanei e da ferite appena subite. Possibile accettazione con pochi uomini e rinforzo successivo: abuso accettato inizialmente, senza bloccare la gestione del party. |
| Qualità dei banditi | Pool locali di banditi deboli/intermedi/esperti; esperti al massimo il 25% degli uomini, arrotondato per difetto; il resto scelto dal pool valido per avvicinare il target senza alterare statistiche. | Nessun regolare o élite militare per inseguire la forza del giocatore. Se il target non è raggiungibile entro i limiti, si accetta il roster valido più vicino e lo si registra. Le fasce sono configurate XML, senza dedurle da tier vanilla universali. |
| Area della banda | Area locale raggiungibile entro circa 6 ore di viaggio terrestre dalla sede alla velocità di riferimento fissa del bersaglio; limite esterno equivalente a 8 ore per inseguimenti. | Restare nei dintorni senza immobilizzare il party. Confine misurato su percorso navigabile, non su tempo corrente del party o un raggio fisso che attraversa mare/montagne. In P0 verificare l'API e tradurre il budget in distanza di percorso; nessuna scansione per frame. |
| Rifugi e sconfitta | Nessun ingresso volontario nei rifugi per il bersaglio di questa quest; dopo combattimento e liberazione/cattura del giocatore rimangono i superstiti, che rientrano nell'area. Nessun respawn o rimpiazzo. | Rende la minaccia ritrovabile e non trasforma un inseguimento locale in un'incursione obbligatoria lontana. Ai confini mappa/percorso impossibile usare un punto raggiungibile nell'area, con diagnosi; nessun teletrasporto come regola di rientro. |
| Prezzi e quantità reclutamento | Conservare pacchetti correnti: 2 Squire o 1 Knight; selezione di multipli interi. Prezzi e gate correnti preservati per il primo collaudo; nessuna scorta finita aggiunta. | Riduce le variabili cambiate insieme alla UI; la finestra dichiara chiaramente quantità del pacchetto e totale, senza fingere che sia un prezzo per soldato. |
| Capacità party | Come nell'esperienza nativa, segnalazione e conferma esplicita se il reclutamento supera il limite; nessun nuovo divieto rigido. | Il giocatore mantiene la scelta e vede il totale risultante prima di spendere. |
| Consegna acquisti | Tutti gli acquisti nell'inventario del party; selezionare un compagno modifica solo anteprima e confronto, senza auto-equipaggiamento. | Annullamento semplice e prevedibile; nessuna ambiguità su destinatario o oggetti sostituiti. Equipaggiare poi tramite inventario normale. |
| Catalogo visibile | Catalogo completo dell'ordine consultabile anche da esterno o con servizi sospesi; acquisti/reclutamento bloccati finché non sono soddisfatti appartenenza, relazione, rango e tier ove previsto. | Mostra opportunità e motivi del blocco senza attribuire un portafoglio spendibile agli esterni. Non cambia i requisiti per usare il servizio. |
| Armeria: slot e prezzi nuovi | Offrire nell'armeria anche i nuovi oggetti BKO personali equipaggiati. Soglie: munizioni 3, armi/scudi 5, elmi e protezioni secondarie 6, armatura del corpo 7. Nessuna nuova offerta per cavalli/bardature; prezzi coerenti per categoria, fissati nel manifest di P3 prima del test. | Progressione leggibile e nessun oggetto esclusivo assegnato alle truppe ma irraggiungibile dal giocatore. Prezzi esatti dipendono dall'inventario dei nuovi ID e sono parametri di contenuto, non un nuovo modello economico. |

Per gli oggetti nuovi P3 deve fissare una tabella di prezzi XML prima di consegnare
i contenuti: conservare quelli degli oggetti esistenti, usare la medesima fascia
per oggetti nuovi equivalenti e documentare scostamenti dovuti al ruolo. Non
inventare ora una lista di prezzi per ID che non sono ancora stati censiti.

La gerarchia dell'hub e le regole di transazione/anteprima della sezione 4
completano questo pacchetto. Restano verifiche tecniche P0, non decisioni di
gameplay delegabili alla compilazione: API di forza/percorso, widget disponibili,
registrazione Harmony, caricamento asset e supporto dell'anteprima.

Alternativa scartata: scala solo sul numero di soldati,
conteggio dei soli sani e ricalcolo continuo. È più semplice nel primo caso,
ma equipara reclute ed élite e può far variare la difficoltà per ferite/rinforzi
successivi. Non serve un controllo continuo per una banda già esistente.
