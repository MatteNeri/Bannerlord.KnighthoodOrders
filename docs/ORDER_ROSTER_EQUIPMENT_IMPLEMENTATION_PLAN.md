# Piano di implementazione — roster, equipaggiamento e armerie degli ordini

Data: 15/10/2026. Base verificata: `main`, commit `6033199`.
Stato al 15/10/2026: modifiche a codice e XML implementate; build senza deploy e
verifiche statiche completate. Verifiche runtime e playtest P6 non eseguiti; il
bilanciamento e la qualità dell'esperienza non sono validati.

Autorità: decisioni della conversazione, [specifica](../Bannerlord.KnighthoodOrders/PROJECT_SPEC.md)
e [istruzioni del progetto](../AGENTS.md). Collegamenti: [milestone](FEATURE_MILESTONES.md),
[progressione e interazioni](PLAYER_ORDER_INTERACTIONS_IMPLEMENTATION_PLAN.md),
[stendardi](ORDER_BANNERS_IMPLEMENTATION_PLAN.md), [capitoli autonomi](AUTONOMOUS_CHAPTER_IMPLEMENTATION_PLAN.md).
Le fotografie contenute nei piani precedenti non descrivono necessariamente il codice attuale.

## 1. Risultato atteso e perimetro

Gli ordini devono risultare riconoscibili per ruolo, soldati ed equipaggiamento,
anche quando il giocatore incontra soltanto le loro compagnie. Gli scudieri sono
veterani leggermente superiori ai regolari di massimo tier nello stesso ruolo;
i cavalieri superano le élite nobili nello stesso ruolo e indossano equipaggiamento
visibilmente e funzionalmente migliore. Non devono essere superiori in ogni situazione.

L'armeria dà un motivo concreto per scegliere un ordine: accesso a oggetti distintivi,
senza obbligare il giocatore a comprare tutto o svolgere missioni continuamente.
Si applicano le prospettive di Schell su esperienza, scelta, feedback, equilibrio
e iterazione; la correttezza degli XML non dimostra la qualità dell'esperienza.

Questo intervento comprende catalogo, ruoli, abilità, equipaggiamento, oggetti BKO,
sblocchi e transazioni dell'armeria, testi inglesi e diagnostica pertinente.
Non cambia produzione e cap delle guarnigioni, logistica delle pattuglie, diplomazia,
ricompense delle quest, requisiti di adesione/fondazione o sistema dei dieci ranghi.
Non introduce nuove quest, nuovi asset grafici, truppe convertite, alberi 1..N,
localizzazione completa, balestre a ripetizione o nuovi perk generalizzati.

## 2. Decisioni confermate e valori da collaudare

### Confermato

- Quattordici ordini distribuiti, due per ciascuna delle sette culture del catalogo completo.
  Le matrici approvate mantengono Steel Lily e Iron Rose per Vlandia e rimuovono Ebon Falcon.
- Nomi visualizzati **Squire / Knight**, anche per gli ordini di fanteria.
  Gilded Lance diventa **Golden Guard**; nomi e testi restano in inglese.
- Identificativi esistenti conservati: `order_gilded_lance`, relativi ID delle truppe
  e suffissi `*_bulwark`. Cambiare un nome visualizzato non richiede cambiare un ID.
- Tutte le sei abilità d'arma hanno valori diversi da zero; Athletics e Riding sono
  definite anche per i ruoli che le usano meno. Entrambi gli ordini nordici sono Mariner.
- Cavalieri con armi distintive più forti e varianti BKO rinforzate delle armature,
  riutilizzando modelli nativi. Gli scudieri usano equipaggiamento dei regolari.
- Oggetti esclusivi normalmente ottenuti dalle armerie, senza generazione nei negozi
  e senza loot ordinario. Accettato `is_merchandise="false"` con entrambe le conseguenze.
- Dopo l'acquisizione gli oggetti seguono le regole vanilla: uso, cessione, vendita e,
  quando previsto dal tipo di oggetto, fusione. Nessun vincolo di appartenenza per indossarli.
- Prezzo base XML `value="1"` per gli oggetti esclusivi BKO; costi dell'armeria separati.
  Nessuna patch del prezzo di vendita. Fusione vanilla mantenuta.
- Armeria sbloccata **soltanto dal rango**, disponibile in qualsiasi capitolo completato
  dell'ordine; nessun requisito aggiuntivo di tier del capitolo per i singoli oggetti.
  Restano adesione e accesso ai servizi. Reclutamento: Squire rango 2; Knight rango 4,
  capitolo tier 2, secondo i default già adottati per le truppe.
- Prezzi e soglie della sezione 7 accettati come punto di partenza configurabile XML.
- Catalogo delle armerie distribuite composto **soltanto dagli oggetti esclusivi BKO**.
  Gli oggetti nativi continuano a equipaggiare le truppe dove previsto; il framework
  continua ad accettare offerte native configurate dai moduli aggiuntivi.
- Rimuovere l'assegnazione speciale BKO di Projectile Deflection a cavalieri e
  Precettori Verdant Oak, sia nei due overload di GetPerkValue sia nei flag agente.
  Conservare il perk vanilla del giocatore e i risultati prodotti da altre mod.

### Default iniziali, da collaudare

Le matrici delle sezioni 3–7 sono la base discussa, non valori già validati nel design.
Conservare inizialmente i livelli 31/36; verificare il loro significato effettivo
per tier, costo, potenza simulata e mod attive. Non aggiungere ulteriori tier.
La scelta dei singoli componenti, ID nativi secondari e bardature è un'attività
di implementazione entro i ruoli approvati, da registrare nel manifest dei contenuti.

### Chiusura dei due punti precedentemente aperti — 15/10/2026

| Tema | Stato e conseguenza |
| --- | --- |
| Offerte native nelle armerie | Confermato dall'utente: rimuoverle dal catalogo distribuito e mantenere soltanto gli esclusivi. Nessun divieto globale agli XML di altri moduli. |
| Deflessione dei proiettili di Verdant Oak | Confermato dall'utente: rimuovere l'assegnazione speciale di BKO. Non disabilitare il perk vanilla o azzerare capacità assegnate da altri sistemi. |

Entrambe sono decisioni di design registrate e ora applicate al codice e al
catalogo distribuito. Gli esiti runtime e le interazioni con altre mod restano
da verificare nelle fasi di collaudo.

## 3. Catalogo e composizione approvati

Gli ID degli ordini seguono quelli esistenti; l'elenco completo resta configurazione
del contenuto distribuito, non un limite del framework o dei moduli aggiuntivi.
Nel roster XML conservare Squire al primo posto e Knight al secondo: quest e altri
consumer attuali attribuiscono significato a queste posizioni.

| Cultura / ordine | Squire | Knight |
| --- | --- | --- |
| Vlandia — Steel Lily | A piedi: picca, spada a una mano, scudo. | A cavallo: lancia, spada a una mano, scudo. |
| Vlandia — Iron Rose | A piedi: balestra, dardi, spada a una mano, scudo. | A cavallo: Iron Rose Arbalest ricaricabile in sella, dardi, spada a una mano, scudo piccolo. |
| Battania — Verdant Oak | A cavallo: giavellotti, spada a una mano, scudo. | A piedi: spadone, **due set di giavellotti**; nessuna spada corta o scudo. |
| Battania — Wild Hunt | A cavallo: lancia, spada a una mano, scudo. | A piedi: arco lungo, **due faretre**, spada a una mano. |
| Sturgia — Silver Wolf | A piedi: lancia, arma a una mano, scudo. | A piedi: ascia a una mano, lancia, scudo grande, asce da lancio. |
| Sturgia — Frost Boar | A cavallo: giavellotti, ascia a una mano, scudo. | A cavallo: lancia, ascia a una mano, scudo. |
| Empire — Solar Eagle | A piedi: menavlion e arma corta a una mano. | A cavallo: lancia, spada a una mano, scudo. |
| Empire — Golden Guard | A piedi: balestra, dardi, arma a una mano. | A piedi: spatha, scudo grande, giavellotti pesanti; ruolo ispirato ai princeps. |
| Aserai — Desert Scorpion | A piedi: lancia, scimitarra, scudo. | A cavallo: arco, **una faretra**, scimitarra, scudo. |
| Aserai — Dune Wind | A piedi: arco, **due faretre**, scimitarra. | A cavallo: **due set di giavellotti**, scimitarra, scudo. |
| Khuzait — Steppe Drake | A piedi: **soltanto glaive**. | A cavallo: sciabola, scudo, giavellotti. |
| Khuzait — Crimson Horde | A cavallo: arco, **due faretre**, sciabola. | A cavallo: **soltanto glaive**, senza arco o arma a una mano. |
| Nord — Sea Drake | A piedi: ascia a una mano, scudo, asce da lancio. | A piedi: ascia a due mani, **due set di asce da lancio**; nessuna arma a una mano o scudo. |
| Nord — Storm Raven | A cavallo: asce da lancio, ascia a una mano, scudo. | A cavallo: ascia a due mani, arma a una mano, scudo; assaltatore capace di combattere anche appiedato. |

Non riempire obbligatoriamente quattro slot. Aggiornamento confermato del 15/10/2026
dopo i test: **un solo EquipmentRoster per ogni Squire/Knight**, senza varianti
casuali di spallacci o altri pezzi. Mantenere i due set di munizioni dove previsti
e non reintrodurre un'arma esplicitamente esclusa.
Per Solar Eagle Squire e Golden Guard Squire non aggiungere scudi automaticamente.
Verificare comunque i limiti degli slot e il comportamento dell'AI con ogni combinazione.

Ebon Falcon esce dal catalogo distribuito: rimuovere definizione e riferimenti interni
inutilizzati dopo ricerca completa. Non inventare rivalità sostitutive per compensarlo.
Aggiornare banner, testi, comandi e fallback nominali pertinenti senza cambiare gli
altri simboli già implementati. La distribuzione dei Nord dipende dai contenuti
NavalDLC effettivamente presenti: vedere P1, senza trasformarlo in dipendenza rigida implicita.

## 4. Abilità iniziali

Abilità d'arma non elencate: **Squire 100 / Knight 150**. La tabella indica
eccezioni, Athletics e Riding. Glaive e menavlion usano **Polearm**, anche se
impugnati a due mani. Mariner: **100 / 125** per Sea Drake e Storm Raven,
soltanto con la skill correttamente disponibile nel runtime.

| Ordine | Squire: armi | Athletics / Riding | Knight: armi | Athletics / Riding |
| --- | --- | --- | --- | --- |
| Steel Lily | Polearm 170, OneHanded 150 | 160 / 110 | Polearm 280, OneHanded 250 | 170 / 240 |
| Iron Rose | Crossbow 165, OneHanded 145 | 150 / 110 | Crossbow 260, OneHanded 220 | 170 / 240 |
| Verdant Oak | Throwing 175, OneHanded 150 | 140 / 180 | TwoHanded 270, Throwing 220 | 210 / 150 |
| Wild Hunt | Polearm 170, OneHanded 150 | 140 / 180 | Bow 260, OneHanded 210 | 190 / 150 |
| Silver Wolf | Polearm 170, OneHanded 160 | 160 / 110 | OneHanded 260, Polearm 230, Throwing 200 | 200 / 150 |
| Frost Boar | Throwing 170, OneHanded 150 | 140 / 180 | Polearm 280, OneHanded 250 | 170 / 240 |
| Solar Eagle | Polearm 175, OneHanded 150 | 160 / 110 | Polearm 280, OneHanded 250 | 170 / 240 |
| Golden Guard | Crossbow 165, OneHanded 150 | 150 / 110 | OneHanded 260, Throwing 220 | 200 / 150 |
| Desert Scorpion | Polearm 170, OneHanded 160 | 160 / 110 | Bow 250, OneHanded 240 | 170 / 240 |
| Dune Wind | Bow 180, OneHanded 145 | 150 / 110 | Throwing 250, OneHanded 230 | 170 / 250 |
| Steppe Drake | Polearm 175 | 160 / 110 | OneHanded 260, Throwing 200 | 170 / 250 |
| Crimson Horde | Bow 175, OneHanded 150 | 140 / 180 | Polearm 270 | 170 / 250 |
| Sea Drake | OneHanded 170, Throwing 165 | 170 / 110 | TwoHanded 270, Throwing 230 | 210 / 150 |
| Storm Raven | OneHanded 165, Throwing 170 | 160 / 180 | TwoHanded 260, OneHanded 240 | 200 / 240 |

Non sostituire indiscriminatamente le skill istituzionali dei Precettori/GM con
quelle dei soldati. Allineare il loro aspetto e i testi; preservare funzioni,
relazione e successione. Non modificare in massa eroi già creati nei salvataggi.

## 5. Manifest degli oggetti da realizzare

### Armi distintive e munizioni

Nuovi ID con prefisso `bko_`, univoci e stabili; proposta tecnica: derivarli dalla
chiave interna dell'ordine, quindi `bko_gilded_lance_spatha` con nome Golden Guard
Spatha. Registrare nel manifest ID, nome, ordine, tipo, riferimento nativo, ricetta,
statistiche effettive, valore, flag e costo armeria. Il manifest deve rispecchiare
gli XML realizzati, evitando una seconda configurazione manuale divergente.

| Ordine | Oggetto principale | Riferimento / obiettivo |
| --- | --- | --- |
| Steel Lily | Steel Lily Lance | Lancia nobile vlandiana; candidato `vlandia_lance_2_t4`. |
| Iron Rose | Iron Rose Arbalest | Bound Crossbow, `crossbow_f`; danno 110 contro 100, un dardo caricato. |
| Verdant Oak | Verdant Oak Greatsword | Spadone battanico; candidato `battania_2hsword_5_t5`. |
| Wild Hunt | Wild Hunt Longbow | Noble Long Bow, `noble_long_bow`; danno 105 contro 95. |
| Silver Wolf | Silver Wolf War Axe | Ascia a una mano; candidato `sturgia_axe_5_t5`. |
| Frost Boar | Frost Boar Lance | Lancia nobile sturgiana; candidato `sturgia_lance_1_t4`. |
| Solar Eagle | Solar Eagle Lance | Lancia imperiale; candidato `empire_lance_2_t4`. |
| Golden Guard | Golden Guard Spatha | Spatha; candidato `empire_sword_6_t5`. |
| Desert Scorpion | Desert Scorpion Bow | Noble Bow, `noble_bow`; danno 88 contro 80, compatibile con la sella. |
| Dune Wind | Dune Wind Javelins | Jereed come confronto; 6 giavellotti per set, danno maggiore da misurare. |
| Steppe Drake | Steppe Drake Sabre | Sciabola; candidato `khuzait_sword_5_t4`. |
| Crimson Horde | Crimson Horde Glaive | Glaive; candidato `khuzait_polearm_1_t4`. |
| Sea Drake | Sea Drake Great Axe | Ascia nordica a due mani; candidato `nord_twohanded_axe_3_t5`. |
| Storm Raven | Storm Raven Great Axe | Ascia nordica a due mani; candidato `nord_twohanded_axe_4_t5`. |

| Munizione esclusiva aggiuntiva | Quantità per oggetto acquistato | Danno iniziale |
| --- | --- | --- |
| Iron Rose Bolts | 24 | 9; confronto Heavy Bolts 18 / 5. |
| Wild Hunt Arrows | 40 | 8; confronto Stacked Bodkin Arrows 32 / 3. |
| Desert Scorpion Arrows | 36 | 8. |
| Golden Guard Heavy Javelins | 3 | Pesante; valore finale da ricetta e prova. |

Per le armi da mischia: obiettivo iniziale circa **+10–15% al danno principale**
rispetto al riferimento, senza massimizzare insieme velocità, portata e maneggevolezza.
Il risultato di una CraftedItem dipende dai pezzi e dal template: confrontare
l'ItemObject caricato, non soltanto numeri inseriti nel file.
Per Iron Rose conservare inizialmente precisione e velocità di ricarica del riferimento;
verificare se flag e item usage bastano per ricaricare in sella prima di toccare perk/agent.
Non promettere che togliere un solo flag sia sufficiente senza prova in missione.

Armi secondarie: migliori varianti native adatte al ruolo, senza alterare gli
oggetti originali. I giavellotti di Verdant Oak e le asce da lancio di Sea Drake
restano inizialmente set nativi da 5: due slot, 10 proiettili totali.
La Pilum nativa non va assunta come ricetta Javelin: il suo template verificato
è TwoHandedPolearm; scegliere una vera ricetta da lancio per Golden Guard.

### Armature e cavalli

Per ogni ordine: corpo e elmo esclusivi, modello nativo e nome riconoscibile
(`Golden Guard Armor`, `Golden Guard Helmet`, ecc.). Rispetto al pezzo base:
corpo **+8 protezione torso, +3 braccia e gambe dove il pezzo protegge già**;
elmo **+4 testa**; peso inizialmente invariato. Verificare il totale completo
per zona: il nome nobile o il tier non garantiscono protezione superiore.

| Cultura / ordine | Base del corpo dei cavalieri |
| --- | --- |
| Vlandia, entrambi | `coat_of_plates_over_mail` |
| Battania, entrambi | `battania_noble_armor` |
| Silver Wolf | `sturgian_lamellar_fortified` |
| Frost Boar | `northern_brass_lamellar_over_mail` |
| Empire, entrambi | `imperial_scale_armor` |
| Aserai, entrambi | `aserai_full_scale_armor_on_chain` |
| Khuzait, entrambi | `khuzait_heavy_armor` |
| Sea Drake | `nord_king_armor` |
| Storm Raven | `nord_king_armor_d` |

Elmi, guanti, stivali e mantelli: completare il manifest dai valori runtime.
Guanti/stivali/mantelli restano nativi nella prima versione; non moltiplicare le
varianti BKO senza un'esigenza. Esempio del rischio: `khuzait_curved_boots` ha
protezione 5, mentre `mail_chausses` arriva a 22; scegliere la protezione reale.
Per gli scudieri usare riferimenti dei regolari alti della cultura e del ruolo,
inclusi equipaggiamenti montati per i ruoli montati, senza creare loro un secondo
catalogo di armature rinforzate.

| Cavalieri montati | Cavallo nativo iniziale |
| --- | --- |
| Steel Lily | Royal Destrier, `noble_horse_western` |
| Iron Rose | Pureblood, `noble_horse` |
| Frost Boar / Storm Raven | Tyal Horse, `noble_horse_northern` |
| Solar Eagle | Cossian, `noble_horse_imperial` |
| Desert Scorpion | Khamseen, `noble_horse_khamseen` |
| Dune Wind | Wadar Hotblood, `noble_horse_southern` |
| Steppe Drake / Crimson Horde | Asaligat, `noble_horse_eastern` |

Scudieri montati: cavalli da guerra regolari della cultura, inizialmente T3.
Bardature native con protezione adeguata al ruolo, più pesanti per il contatto;
registrare peso/protezione e non rendere automaticamente ogni cavalcatura identica.

## 6. Acquisizione, vendita e fusione

1. Definire nuovi oggetti, senza sovrascrivere gli ID nativi. Usare formati nativi
   Item/CraftedItem e componenti grafici già disponibili.
2. Tutti gli esclusivi BKO, inclusi CraftedItem, hanno `value="1"` e
   `is_merchandise="false"`. Il deserializzatore nativo legge l'override di valore
   anche per le armi precomposte. Valore commerciale e prestazioni non coincidono.
3. Il modello trade può applicare modificatori e arrotondamenti: aspettarsi ricavo
   minimo, non garantire esattamente un denaro in ogni contesto o con altre mod.
4. Niente normale produzione commerciale e niente normale loot dei soldati né
   dei relativi inventari. L'eventuale merce venduta volontariamente dal giocatore
   segue il commercio vanilla: non aggiungere una rimozione dai negozi.
5. Nessuna patch per impedire uso ad altri personaggi, vendita, regalo o perdita.
   I requisiti nativi di abilità e utilizzo continuano ad applicarsi.
6. Fusione e materiali restano vanilla. Il valore 1 non riduce i materiali della
   ricetta; può restare conveniente ricavarli e forgiare un'altra arma commerciabile.

Con il modello nativo verificato, XP di fusione base `Round(0.02 * Value)` = 0
per valore 1; resta una base di ricerca di parti. Il menu di fusione seleziona
armi crafted: archi, balestre, armature e munizioni definiti come Item ordinari
non diventano automaticamente fondibili. Perk e altri modelli possono cambiare
l'esito; misurarlo sul modello attivo, senza imporre il risultato vanilla.

Per armi composte più forti, preferire pezzi BKO con mesh native, ID propri e
`is_hidden="true"`: non modificare le caratteristiche dei pezzi nativi, né
renderli nuove opzioni ordinarie della forgia. Verificare registrazione nei
template, caricamento, generazione dell'arma, fusione e ricerca. Le parti nascoste
sono escluse dallo sblocco ordinario nel codice esaminato; ciò non azzera tutta
la ricerca delle parti native prodotta dalla fusione.

Non ridurre arbitrariamente i materiali per chiudere il profitto: partecipano
anche al calcolo del tier. Prima del rilascio confrontare costo in oro/Favore,
metalli recuperati e valore ottenibile riforgiando. Se il riciclo domina la scelta
di acquisto, rivedere i costi configurabili o rinviare l'oggetto problematico;
una nuova patch della fusione richiederebbe una decisione ulteriore.

## 7. Armeria: ranghi, prezzi e feedback

| Offerta esclusiva | Rango minimo | Favore | Denari |
| --- | --- | --- | --- |
| Una faretra di frecce o dardi | 3 | 10 | 1.500 |
| Un set Golden Guard Heavy Javelins | 3 | 20 | 2.500 |
| Arma distintiva da mischia | 5 | 40 | 6.000 |
| Arco o balestra distintivi | 5 | 50 | 9.000 |
| Un set Dune Wind Javelins | 5 | 20 | 2.500 |
| Elmo dell'ordine | 6 | 45 | 7.000 |
| Armatura dell'ordine | 7 | 75 | 18.000 |

Le munizioni sono un oggetto/set per acquisto, non un singolo proiettile.
Nessuno stock limitato, cooldown o acquisto automatico aggiunto da questo piano.
I ranghi 8–10 conservano i vantaggi già previsti di cap e passivo: non richiedono
nuovi oggetti soltanto per riempire ogni rango.

Riferimento alla progressione XML corrente, da non ricodificare nell'armeria:

| Rango | Punti minimi | Cap Favore | Favore settimanale |
| --- | --- | --- | --- |
| 1 | 0 | 25 | 1 |
| 2 | 25 | 40 | 1 |
| 3 | 60 | 55 | 2 |
| 4 | 100 | 70 | 2 |
| 5 | 150 | 90 | 3 |
| 6 | 210 | 110 | 4 |
| 7 | 280 | 130 | 5 |
| 8 | 360 | 150 | 6 |
| 9 | 450 | 175 | 7 |
| 10 | 550 | 200 | 8 |

Tutti i prezzi singoli rientrano nel cap del rango che li sblocca. Il set Wild
Hunt arco + due faretre costa 70 Favore, entro il cap 90 al rango 5; armatura
+ elmo costano 120, entro 130 al rango 7. Spendere non riduce punti o rango.
Sono esempi di accessibilità, non prove di equilibrio: un'arma da 40 Favore
richiede da saldo zero 14 assegnazioni settimanali al rango 5; l'armatura da 75
ne richiede 15 al rango 7. Il playtest deve verificare che l'attesa non trasformi
le quest in un obbligo. Non aumentare automaticamente guadagni e produzione.

Mostrare rango numerico, Favore/cap, oro e motivo esatto di ogni blocco.
Rimuovere dall'armeria le spiegazioni storiche «X Favor = rank». Un membro
del rango richiesto compra lo stesso oggetto in qualsiasi capitolo completato
dell'ordine, anche tier 1. Rango del giocatore e ruolo di Gran Maestro restano distinti.

## 8. Stato del codice e interventi necessari

Riscontri **statici** sulla base indicata; nessun nuovo comportamento qui è
collaudato in gioco o validato nel design.

| Punto reale | Evidenza attuale | Intervento previsto |
| --- | --- | --- |
| [spnpccharacters.xml](../Bannerlord.KnighthoodOrders/_Module/ModuleData/spnpccharacters.xml) | 15 ordini: 30 soldati e 15 Precettori; nomi Bulwark, livelli 31/36, ruoli precedenti e varianti di equipaggiamento. Le altre armi non sono tutte a zero: spesso sono già 140/180. | Applicare le nuove matrici, non descrivere il lavoro come sola correzione di skill nulle. |
| [knighthood_orders.xml](../Bannerlord.KnighthoodOrders/_Module/ModuleData/knighthood_orders.xml) | 15 ordini, progressione numerica presente; armerie native con soglie simboliche precedenti. | Catalogo 14, nomi e riferimenti; nuovi prezzi/sblocchi numerici. |
| [OrderArmoryItem](../Bannerlord.KnighthoodOrders/Core/Models/OrderArmoryItem.cs) | `MinRank` usa ancora l'enum `OrderRank`. | Requisito numerico 1–10 per l'armeria, senza cambiare globalmente la semantica dell'enum. |
| [KnighthoodOrderManager.ParseArmory](../Bannerlord.KnighthoodOrders/Core/Services/KnighthoodOrderManager.cs) | `Enum.TryParse<OrderRank>`; fallback silenzioso a KnightBrother per stringhe non valide. | Parsing numerico esplicito, range e diagnostica; gestione documentata degli alias storici. |
| [CampaignBehavior: GetPlayerProgressionRank / GetPlayerOrderRank](../Bannerlord.KnighthoodOrders/Behaviors/KnighthoodOrderCampaignBehavior.cs) | Getter numerico già disponibile; adattatore legacy raggruppa 1–3/4–7/8–10 e non restituisce Grandmaster. | Usare il getter numerico negli acquisti; gli attuali oggetti Grandmaster non devono restare irraggiungibili per errore di adattamento. |
| `AddOrderArmorySubmenu`, nello stesso behavior | Condizione menu controlla rango/saldi; conseguenza ricontrolla ordine/accesso/oggetto, ma non rango e disponibilità effettiva di entrambi i saldi. | Validazione condivisa e ricontrollo all'acquisto; niente addebito o oggetto su fallimento. |
| [OrderAgentCombatPatches](../Bannerlord.KnighthoodOrders/Patches/OrderAgentCombatPatches.cs) | Perk/flag per balestra montata, archi montati e deflessione tramite sottostringhe degli ID; perimetro diverso fra patch. | Rimuovere i rami di assegnazione speciale della deflessione. Per le altre capacità verificare necessità sul nuovo equipaggiamento, ridurre dipendenze e identificare contenuti esatti BKO preservando risultati di altre mod. |
| [CharacterTierPatches](../Bannerlord.KnighthoodOrders/Patches/CharacterTierPatches.cs) | Max tier 7 globale e tier da livello anche per personaggi non BKO. | Verificare necessità e perimetro; non estendere l'intervento globale per sostenere il refactor. |
| [SubModule.xml](../Bannerlord.KnighthoodOrders/_Module/SubModule.xml) | Registra NPCCharacters; non ancora i nuovi Items/CraftingPieces. | Registrare dati nei tipi nativi corretti e verificare ordine di caricamento/template. |
| `GetOrCreateGrandmaster`, `GetOrCreatePreceptor` | Creazione dai template; fallback nominali comprendono Ebon Falcon/Gilded Lance. | Allineare contenuti e nomi senza riscrivere lifecycle e successione. |
| [KnighthoodOrderQuest](../Bannerlord.KnighthoodOrders/Quests/KnighthoodOrderQuest.cs) | Consumer di `Troops[0]` e `Troops[1]`. | Preservare ordine Squire/Knight; non aprire ora un refactor generale del roster. |

## 9. Evidenze native e fattibilità

Installazione letta: `BANNERLORD_GAME_DIR`, `bin/Win64_Shipping_Client/Version.xml`,
**v1.5.5**. Fonti consultate in `C:\code\M&B_Bannerlord_Decompiled\decompiled`,
in sola lettura; corrispondenza con l'installazione dichiarata dall'utente.
Il contesto storico registra commit `f83e90c`; non è stata ricostruita in questa
analisi una catena di hash sorgente/assembly o garantita compatibilità con altre versioni.

| Fonte, classe e metodo | Riscontro / limite |
| --- | --- |
| `Core/TaleWorlds.Core/ItemObject.cs`, `Deserialize` | Override `value` per Item e CraftedItem, lettura `is_merchandise`; prestazioni/tier non sono il solo prezzo. |
| `CampaignSystem/TaleWorlds.CampaignSystem.GameComponents/DefaultBattleRewardModel.cs`, `GetRandomItem`; `CampaignSystem/TaleWorlds.CampaignSystem.MapEvents/MapEvent.cs`, `LootDefeatedPartyItems` | Filtro NotMerchandise nei percorsi ordinari del loot esaminati. |
| `CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/WorkshopsCampaignBehavior.cs`, `IsProducable` | Esclusione dalla produzione commerciale ordinaria. |
| `CampaignSystem/TaleWorlds.CampaignSystem.GameComponents/DefaultTradeItemPriceFactorModel.cs`, `GetPrice`; `Core/TaleWorlds.Core/EquipmentElement.cs`, `ItemValue` | Prezzo finale influenzato da fattori commerciali e modificatori; valore minimo nativo. |
| `Core/TaleWorlds.Core/CraftingPiece.cs`, `Deserialize`; `CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/CraftingCampaignBehavior.cs`, `OpenNewPart` | Parti nascoste lette da XML ed escluse dagli sblocchi ordinari. |
| `Core/TaleWorlds.Core/Crafting.cs`, `CreatePreCraftedWeaponOnDeserialize` | Percorso nativo per armi precomposte; template e ricette da verificare sui nuovi oggetti. |
| `CampaignSystem/TaleWorlds.CampaignSystem.GameComponents/DefaultSmithingModel.cs`, `GetSmeltingOutputForItem`, `AddSmeltingReductions`, `GetPartResearchGainForSmelting` | Materiali dai pezzi, consumo carbone, ricerca distinta da valore di rivendita. |
| `CampaignSystem/TaleWorlds.CampaignSystem.CampaignBehaviors/CraftingCampaignBehavior.cs`, `DoSmelting` | Consumo dell'oggetto, assegnazione materiali/XP/ricerca e stamina; conservare il percorso nativo. |
| `CampaignSystem.ViewModelCollection/TaleWorlds.CampaignSystem.ViewModelCollection.WeaponCrafting.Smelting/SmeltingVM.cs` | Lista di fusione per armi crafted; non estenderla ad altri oggetti. |
| `Core/TaleWorlds.Core/Equipment.cs` | Calcolo della protezione dai pezzi effettivamente equipaggiati: confrontare tutte le zone. |

Riferimento primario aggiuntivo: [documentazione TaleWorlds sulla composizione delle armi](https://moddocs.bannerlord.com/asset-management/weapon_smithing/).
Le ricette native supportano armi da mischia/lancio; archi e balestre si definiscono
come oggetti con componenti appropriati, non inventando pezzi di forgiatura non supportati.

**Fattibile staticamente:** nuovi oggetti con asset nativi, prezzo/merchandise,
roster e soglie numeriche. **Condizionato:** nuove ricette con pezzi nascosti,
ricarica montata della balestra, uso delle combinazioni da parte dell'AI,
Mariner senza DLC e compatibilità con mod che modificano gli stessi sistemi.
**Non verificato in gioco:** bilanciamento di combattimento, economia, fusione,
save/load e valore della scelta fra ordini.

## 10. Contratto XML e lifecycle

- Mantenere le definizioni degli ordini nel loader modulare esistente. Separare
  proposti file BKO di Items/CraftedItem e CraftingPieces; registrazione tramite
  XmlName nativi. Aggiungere CraftingTemplates soltanto se tecnicamente necessario,
  senza modificare globalmente template/parti nativi o sostituire la forgia.
- Roster e skill nel formato NPCCharacter nativo; nessuna nuova configurazione MCM
  per i dati specifici dei singoli ordini. I parametri globali di produzione restano MCM.
- Armeria: `min_rank` canonico intero **1..10**. Esempio futuro, non XML già presente:

  ```xml
  <Item id="bko_gilded_lance_spatha" min_rank="5"
        favor_cost="40" gold_cost="6000" category="weapon" />
  ```

- Proposta di compatibilità per nomi legacy: LayBrother→1, KnightBrother→4,
  Commander→8, Grandmaster→10, con warning di deprecazione. Non cambia i ruoli
  istituzionali. I numeri XML significano ranghi reali, non valori ordinali del
  vecchio enum; non interpretare silenziosamente 0 come Outsider acquistabile.
- Range errati, costi negativi, ID duplicati, voci prive di ID e riferimenti mancanti
  devono produrre diagnosi leggibili con modulo/ordine/oggetto. Non sostituire un
  oggetto mancante con quello di un altro ordine. Le voci non valide non sono acquistabili.
- Validare struttura al parsing; risolvere ItemObject, CharacterObject, skill,
  template e pezzi dopo l'inizializzazione appropriata degli oggetti di gioco.
  Non segnalare falsi errori solo perché il catalogo ordini è letto prima degli ItemObject.
- La validazione deve rispettare override XML parziali e ordine di caricamento:
  alcune definizioni NavalDLC non ripetono tutti i dati del pezzo base. L'oggetto
  runtime è la prova finale; un indice ingenuo dell'ultimo nodo XML non basta.
- Con NavalDLC presente verificare i due Nord e Mariner; senza, seguire il percorso
  opzionale esistente e verificare che non rimangano riferimenti obbligatori a
  skill/asset mancanti. Se la separazione dei dati nativi non è sufficiente,
  risolverla prima del rilascio senza inventare una cultura o skill sostitutiva.
- Conteggi 14 ordini / 28 soldati sono controlli del **catalogo distribuito completo**,
  non assunzioni da imporre a ogni modulo o total conversion. Non usare il nome
  della truppa o `Contains("knight")` per riconoscere contenuti BKO.

Campagne nuove per il collaudo principale. Mantenere ID esistenti riduce il rischio,
ma non rende automaticamente sicura la rimozione di Ebon Falcon dai vecchi save.
La rinuncia alla migrazione dei vecchi clan erranti non è un'autorizzazione generale
a rompere altri salvataggi. Un'eventuale distribuzione per campagne esistenti
richiederà verifica dedicata o dichiarazione esplicita di nuova campagna richiesta.
Save/load delle campagne create con il nuovo catalogo è obbligatorio.

## 11. Fasi di implementazione e criteri di uscita

### P0 — Congelare manifest e contratti

1. Ricontrollare Git, versione e diff già presenti; aggiornare la base del piano
   se nel frattempo un'altra chat ha modificato gli stessi file.
2. Registrare la mappa 14 ordini / 28 soldati, ID conservati, 14 armi distintive,
   4 munizioni aggiuntive, 14 corpi e 14 elmi, con riferimenti nativi verificati.
3. Applicare al manifest le due decisioni della sezione 2: armerie distribuite
   con soli esclusivi e nessuna assegnazione speciale della deflessione.
4. Definire parsing del rango numerico, alias e modalità di validazione runtime.
5. Collegare subito la diagnostica esistente: controlli successivi devono lasciare
   evidenze prima di dichiarare contenuti corretti.

Uscita: manifest verificabile e criteri condivisi; nessuna ambiguità trasformata
silenziosamente in nuova funzione. Possibili commit distinti per contenuti e logica.

### P1 — Registrare e creare gli oggetti

1. Registrare i tipi XML necessari in SubModule e verificare il ciclo di caricamento.
2. Realizzare prima un caso per famiglia: arma crafted con parte nascosta, arco,
   balestra, munizione, corpo ed elmo. Verificare oggetti caricati e ricette reali.
3. Applicare `value=1` e NotMerchandise a tutti gli esclusivi, senza override nativi.
4. Completare il catalogo solo dopo aver verificato il caso rappresentativo.
5. Separare correttamente gli asset opzionali nordici e la disponibilità di Mariner.

Uscita: tutti gli oggetti previsti risolti, nomi/mesh/icone corretti, valori effettivi
ispezionabili; niente parti BKO nella normale selezione/sblocco del fabbro.
Un problema dei template deve essere risolto o riportato prima di moltiplicare le ricette.

### P2 — Aggiornare roster e riferimenti

1. Applicare ruoli, skill, cavalcature ed equipaggiamento in un unico set per
   ogni Squire/Knight, secondo la decisione successiva al primo collaudo.
2. Rinominare etichette Bulwark→Squire, Gilded Lance→Golden Guard conservando ID e chiavi.
3. Allineare i template dei Precettori nel perimetro visivo; non cambiare dati
   istituzionali o successione senza una necessità dimostrata.
4. Rimuovere Ebon Falcon dal contenuto distribuito e i riferimenti obsoleti;
   ricercare NPC, armory, banner, fallback, stringhe, documentazione e rivalità.
   Conservare la semantica direzionale prevista da [XML_RIVALRIES](XML_RIVALRIES.md).
5. Verificare quest, spawn e reclutamento con Squire/Knight nelle posizioni attese.

Uscita: roster corrispondenti alla matrice in ogni variante, sei skill d'arma
non nulle, nessuna perdita accidentale di dotazioni, nessun riferimento interno pendente.

### P3 — Ridurre le dipendenze da patch di combattimento

1. Provare Iron Rose Arbalest in mano al giocatore e a un agente AI montato.
   Preferire i dati dell'oggetto: il privilegio deve seguire l'arma acquisita,
   non una sottostringa dell'ID del cavaliere.
2. Verificare che gli archi montati dei nuovi roster funzionino con i loro item usage;
   Crimson Horde Knight non usa più arco. Non assegnare HorseMaster automaticamente.
3. Rimuovere l'assegnazione speciale di ProjectileDeflection nei due overload
   patchati di GetPerkValue e l'OR di CanDeflectArrowsWith2HSword per Verdant Oak.
   Non forzare il risultato a false e non cancellare flag già presenti: preservare
   il perk vanilla e altre mod. Per le altre capacità rimuovere soltanto i rami
   provati ridondanti, conservando il comportamento necessario alla balestra montata.
4. Verificare `CharacterTierPatches` su truppe BKO e native, costi e potenza simulata.
   Circoscrivere dove possibile; non eliminare alla cieca il supporto al tier 7.

Uscita: comportamento desiderato verificato in missione. Per ogni patch residua:
metodo/firma/versione, necessità, ambito, effetti su altri consumer, conservazione
dei risultati già prodotti e test con una mod pertinente. Niente nuove patch
globali, priorità Harmony arbitrarie o sostituzioni di GameModel per il solo refactor.
Se servono interventi estesi, fermare quella capacità e confrontare il costo con
un ridimensionamento prima di implementarla.

### P4 — Collegare armeria, ranghi e prezzi

1. Modello e parser con rango numerico; adottare i costi della sezione 7 e sostituire
   le offerte native distribuite con il solo catalogo esclusivo BKO. Conservare
   nel loader la possibilità di configurare offerte native da altri moduli.
2. Menu e tooltip basati su `GetPlayerProgressionRank`; nessun gate per tier
   degli oggetti oltre al capitolo completato. Non toccare i gate del reclutamento.
3. Percorso unico di acquisto: ricontrollare capitolo attuale/completato, ordine,
   appartenenza/accesso, oggetto, rango, costi validi, saldi e inventario destinazione.
4. Addebito e consegna come transazione coerente: nessuna mutazione su rifiuto;
   in caso di errore ripristinare soltanto i delta effettivamente applicati,
   evitando doppi rimborsi e assegnazioni parziali.
5. Testare ripetizione del click e dati cambiati tra condizione e conseguenza.
   Non modificare punti rango, appartenenza o relazione durante l'acquisto.

Uscita: saldo e inventario cambiano esattamente del costo/quantità prevista,
anche con risorse precise o insufficienti; spendere non retrocede. Catalogo
distribuito composto soltanto dagli esclusivi previsti, senza limitare altri moduli.

### P5 — Allineare tutti i testi e le informazioni diagnostiche

Aggiornare menu, messaggi, tooltip, quest che nominano le unità, aiuto dei comandi,
descrizioni XML e documentazione utente pertinente. Conservare chiavi di localizzazione
esistenti dove appropriate; nessuna traduzione aggiunta adesso. Negli ID tecnici
e nei documenti storici Bulwark/Gilded Lance non costituiscono automaticamente errori.
Rendere espliciti sblocchi numerici, costo e quantità; evitare descrizioni che
promettono loot, fusione o perk non supportati dall'oggetto effettivo.

Uscita: nessuna vecchia etichetta esposta come nome corrente; Steel Lily/Iron Rose
e Golden Guard riconoscibili anche in incontri e spawn, banner esistenti preservati.

### P6 — Verifica tecnica e playtest

Eseguire i controlli della sezione 13. Compilazione senza deploy, poi installazione
di test solo su richiesta separata. Registrare commit, versioni dei moduli,
configurazione, seed/save di test, log e risultato. Ribilanciare prima il singolo
contenuto problematico, senza cambiare insieme statistiche, cap e produzione.

Uscita: distinguere contenuti implementati, controlli statici superati, prove in
gioco superate e design ancora da validare. Nessuna chiusura dalla sola build.

## 12. Debug, log e comandi

Riutilizzare [CampaignDiagnosticsLogger](../Bannerlord.KnighthoodOrders/Core/Services/CampaignDiagnosticsLogger.cs)
e opzione MCM `EnableDebugLogging`, con `bko.debug on|off|status` già presente.
JSONL con sessione, tempo campagna ed evento; rotazione esistente di circa 5 MiB.
Percorso corrente: `%LOCALAPPDATA%\Mount and Blade II Bannerlord\Logs\KnighthoodOrders`,
file `chapter-diagnostics-*.jsonl`. Non aggiungere un secondo logger.

Eventi proposti, **non ancora implementati**:

| Evento | Dati minimi e frequenza |
| --- | --- |
| `content_validation` | Modulo, ordine, ID, riferimento/tipo, risultato e motivo; all'inizializzazione/controllo esplicito, non a ogni tick. |
| `equipment_inspection` | Truppa, variante, slot, skill, munizioni, protezione per zona, cavalcatura; su comando. |
| `armory_purchase` | Ordine, capitolo, oggetto, rango richiesto/attuale, costo, saldi prima/dopo, quantità, esito e motivo; una volta per tentativo. |
| `agent_capability_check` | Truppa/oggetto, capacità attesa e flag effettivi; su ispezione o campionamento limitato in debug, non per colpo. |
| `smelting_inspection` | Item, parti/materiali, valore, output/XP previsti dal modello attivo e contesto; su comando, distinto dall'esito reale osservato. |

Riutilizzare [comandi esistenti](../Bannerlord.KnighthoodOrders/Commands/KnighthoodOrderCheats.cs):
`bko.help`, `bko.info`, `bko.give_armory_item`, `bko.give_troops`,
`bko.spawn_patrol`, `bko.spawn_roaming`, comandi di capitolo, Favore e relazione.
I comandi che assegnano oggetti sono scorciatoie di test: non provano che l'acquisto funzioni.

Estensioni proposte, da aggiungere solo se servono e documentare in `bko.help`:

| Comando proposto | Comportamento |
| --- | --- |
| `bko.validate_equipment [order_id]` | Controlli del catalogo e riferimenti runtime; sola lettura. |
| `bko.inspect_troop <troop_id>` | Skill, tier, tutte le varianti, protezione e dotazioni; sola lettura. |
| `bko.inspect_item <item_id>` | Statistiche, flag, valore e ricetta del modello attivo; sola lettura. |
| `bko.inspect_armory [order_id]` | Requisiti numerici, costi e confronto col cap della configurazione attiva; sola lettura. |
| `bko.inspect_smelting <item_id>` | Output previsto senza consumare oggetto/carbone/stamina o attribuire ricerca; sola lettura. |
| `bko.set_progression_rank <order_id> <1..10>` | Test mutante, solo per membro esistente; impostare punti alla soglia del rango e rispettare il cap, senza adesione implicita o aumento automatico di Favore/relazione. Log prima/dopo. |

Il vecchio `bko.set_rank` accetta nomi e numeri 0..4 legacy: non cambiare in silenzio
il loro significato in 1..10. Aggiornare `bko.info` e l'aiuto per distinguere i due
percorsi. Le ispezioni non devono creare GM/clan, avviare quest o modificare party.

## 13. Matrice di verifica

### Statica e build

- XML ben formati; registrazioni dei tipi, ID unici e riferimenti validi; 14 ordini
  nel catalogo completo senza hardcode del conteggio nel loader modulare.
- Manifest contro ogni variante di equipaggiamento: quantità, ruoli, skill,
  cavalli, nessuna arma esclusa reintrodotta. Tutti gli esclusivi hanno valore/flag attesi;
  tutti gli oggetti nativi riutilizzati conservano definizione originale.
- Test mirati del parser per ranghi 1/10, fuori range, alias, costi negativi e dati
  malformati; test della transazione per rifiuto, saldi esatti e fallimento della
  consegna. Non aggiungere test che ricopiano semplicemente ogni riga di contenuto.
- Verifica patch per ID simili di un altro modulo, eroi/non eroi e risultato già
  modificato da un'altra patch: nessun effetto fuori dal perimetro esplicito BKO.
- Verificare che nessuno dei tre percorsi BKO assegni più la deflessione a Verdant
  Oak; un perk vanilla o un flag precedente di un altro sistema deve restare intatto.
- Verificare che le armerie distribuite offrano soltanto gli esclusivi, mentre
  un'offerta nativa valida configurata da un modulo di test resti caricabile.
- Build di verifica, senza copia nel gioco:

  ```powershell
  dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
  ```

  Controllare errori e warning; stack `net472`, C# 10, BUTR SDK `1.1.0.124`.
  Ricontrollare i target se cambia l'SDK; non retargetizzare al runtime installato.

### Runtime, nuove campagne e save/load

| Scenario | Risultato da verificare |
| --- | --- |
| Catalogo completo e avvio senza NavalDLC | Oggetti risolti nei rispettivi moduli, Nord/Mariner gestiti coerentemente, nessun crash o riferimento obbligatorio assente. |
| Rango appena sotto/esatto, membro/esterno, relazione negativa | Acquisto abilitato soltanto con tutti i requisiti; stesso esito al click, non solo nel tooltip. |
| Capitolo tier 1/2/3 completato e cantiere incompleto | Identica armeria per rango nei capitoli completati; cantiere senza accesso prematuro. Gate delle truppe invariati. |
| Acquisto con saldi precisi, insufficienti e click ripetuto | Quantità/costi corretti, nessun saldo negativo, regalo involontario o perdita senza consegna. |
| Acquisto, cambio equipaggiamento, cessione e vendita | Oggetto utilizzabile secondo le regole native anche da compagni o dopo uscita dall'ordine; nessun vincolo aggiunto. Misurare denari ricevuti. |
| Negozi e battaglia contro soldati equipaggiati BKO | Nessuna nuova produzione/loot ordinario degli esclusivi; oggetti nativi non penalizzati. Distinguere merce rivenduta da generazione. |
| Fusione di una melee e di un giavellotto BKO | Materiali, carbone, stamina, XP e ricerca coerenti col modello attivo; parti nascoste non sbloccate normalmente. Confrontare arma nativa e profitto da riforgiatura. |
| Arco/balestra/armatura BKO nel menu forgia | Nessuna aspettativa artificiale di fondibilità; controllare la lista effettiva. |
| Salva/carica prima e dopo acquisto, equipaggiamento e fusione | Nessun oggetto duplicato/perso, ID risolti, saldi/rango invariati, nessuna nuova assegnazione per il caricamento. |
| Pattuglia territoriale/errante e successione GM | Roster e identità corretti dopo spawn, trasformazione e ricaricamento; nessuna regressione del lifecycle istituzionale. |

### Combattimento e qualità dell'esperienza

1. **Duelli e arena:** isolare arma/skill da equipaggiamento sostituito dall'arena;
   provare anche armi secondarie. Skill non nulle non garantiscono da sole prestazioni corrette.
2. **Campo aperto, forze comparabili:** confrontare ogni ruolo con regolari massimi
   e nobili pertinenti. Ripetere con terreno/posizione diversi; registrare perdite,
   feriti, durata e composizione, evitando conclusioni da una singola vittoria.
3. **Contromisure:** arcieri esposti alla cavalleria, cavalieri rallentati, reparti
   senza scudo sotto tiro. La superiorità d'élite deve lasciare debolezze leggibili.
4. **Mischia e assedio:** picche, lance, glaive e asce in spazi stretti; verificare
   cambio arma di Storm Raven, munizioni doppie e utilità delle armi corte dove previste.
5. **Sella e mare:** ricarica ripetuta della balestra per AI e giocatore, non soltanto
   il primo colpo; skill Mariner e Nord negli scenari navali pertinenti.
6. **Battaglia simulata:** confrontare separatamente autoresolve e missione reale;
   il modello può dipendere dal tier e non riprodurre il vantaggio delle armi.
7. **Campagna autonoma:** conservare inizialmente numerosità e produzione correnti;
   osservare compagnie da 45 come riferimento configurato, perdite, sopravvivenza,
   banditismo residuo e supporto ai feudi. Cercare ordini utili senza svuotare il mondo
   di opportunità per il giocatore o rendere irrilevanti gli eserciti vanilla.
8. **Progressione reale:** una sessione senza adesione e una da membro; rilevare se
   l'identità emerge sulla mappa, cosa si sceglie nell'armeria, quanto serve al primo
   acquisto e se la fusione o una sola offerta dominano tutte le altre scelte.
   Valutare attesa passiva e missioni necessarie, non solo il tempo concesso dai cheat.

Compatibilità: almeno una prova con un modulo che aggiunge contenuti e una con
modifiche pertinenti a combattimento/commercio/forgia, se disponibili. Registrare
quali combinazioni sono state provate; non dichiarare compatibilità universale
o con total conversion prive degli asset di base usati dal catalogo distribuito.

## 14. Consegna e regola di chiusura

Sequenza consigliata: **P0 → P1 → P2 → P3 → P4 → P5 → P6**, con log introdotti
da P0 e verifiche runtime progressive dopo ogni famiglia. Il collegamento numerico
dell'armeria e l'integrità della transazione possono procedere in un intervento
separato mentre si verificano i contenuti, senza pubblicare un catalogo incompleto.

Consegna dell'implementazione: diff limitati e rivedibili, manifest effettivo,
documentazione inglese aggiornata, build senza deploy, risultati statici e runtime
separati e log leggibili per i casi critici. Nessun ritocco dei cap di guarnigione
o nuovo sistema come compensazione automatica a un problema di bilanciamento.
Le due decisioni precedentemente aperte sono confermate nella sezione 2;
restano da implementare e collaudare nei rispettivi passaggi.

Questo documento conserva criteri e piano del lavoro. L'implementazione XML/codice
è presente nel checkout; il piano non attesta collaudo in gioco o bilanciamento
delle nuove truppe e delle nuove armerie.
