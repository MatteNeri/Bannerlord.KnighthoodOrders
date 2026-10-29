# Manifest contenuti — roster e armerie

Questo indice collega ordini, oggetti esclusivi e offerte. I dati autorevoli delle
statistiche, dei componenti nativi, delle ricette e dei flag restano negli XML:
[oggetti BKO](../Bannerlord.KnighthoodOrders/_Module/ModuleData/bko_items.xml),
[pezzi di forgia](../Bannerlord.KnighthoodOrders/_Module/ModuleData/bko_crafting_pieces.xml)
e [catalogo/prezzi](../Bannerlord.KnighthoodOrders/_Module/ModuleData/knighthood_orders.xml).
Non mantenere una seconda copia manuale di statistiche o costi in questo indice.

Per le 46 definizioni BKO iniziali, l'XML imposta `value="1"` e
`is_merchandise="false"`. I 14 corpi esclusivi usano il mesh nativo del modello
scelto con +8 torso e +3 a braccia/gambe già protette; i 14 elmi hanno +4 testa.
Il peso dei pezzi è quello del modello nativo. Le ricette `CraftedItem` usano
pezzi nativi o i due pezzi BKO nascosti elencati sotto; i loro valori di combattimento
vanno confrontati con gli `ItemObject` caricati nel gioco.

### Estensione D-07 del 16/10/2026

Totale corrente: **283 oggetti**, di cui **237 nuovi**, con `value="1"` e
`is_merchandise="false"`. [Matrice completa](ORDER_PERSONAL_EQUIPMENT_MATRIX.csv):
400 slot su 42 Squire/Knight/Precettori, inclusi cavalli e bardature conservati.
[Origini dei nuovi oggetti](ORDER_PERSONAL_EQUIPMENT_SOURCES.csv): ID BKO, oggetto
originario, modello effettivo e fascia. I CSV sono indici; statistiche e prezzi
autorevoli restano negli XML collegati sopra.

Le nuove protezioni aggiungono 3 punti Squire / 5 Knight ai soli distretti già
protetti; scudi +15% / +25% punti struttura e +3 / +5 resistenza. Le nuove lame
forgiate aggiungono 0,10 / 0,16 ai fattori di danno dei modi già presenti, senza
alterare skill o numero di slot. Per armi non forgiate: munizioni +1 danno,
archi/balestre +1 / +2, lancio +10 / +16 e mischia +8 / +12; velocità e munizioni
restano quelle del modello. Le 46 definizioni preesistenti restano conservate.
Sono parametri di collaudo, non un riequilibrio dimostrato fra arcieri e fanteria.

Le due varianti del `nord_throwing_axe_1_t5` usano una ricetta/modello core per
evitare asset NavalDLC obbligatori nel catalogo Items caricato senza DLC. La
lama dedicata conserva lo stack di **5** asce e parte dal fattore di danno 3,8
del riferimento nordico, portato a 3,96. Forma e statistiche finali della ricetta
devono essere controllate runtime; nessuna sostituzione di cavalli/bardature.

| Nuove offerte | Rango | Squire: Favore / oro | Knight e Precettore: Favore / oro |
| --- | --- | --- | --- |
| Frecce/dardi | 3 | 15 / 1.500 | 15 / 1.500 |
| Armi, incluso lancio | 5 | 40 / 6.500 | 60 / 10.000 |
| Scudi | 5 | 30 / 5.000 | 40 / 6.500 |
| Elmi | 6 | 35 / 5.500 | 45 / 7.000 |
| Protezioni secondarie | 6 | 25 / 3.500 | 30 / 4.500 |
| Corpo | 7 | 60 / 14.000 | 75 / 18.000 |

Le differenze di prezzo per fascia riflettono dotazioni Squire meno potenziate.
I prezzi degli oggetti preesistenti restano quelli originari. Lo script
[di completamento](../scripts/Complete-OrderPersonalEquipment.ps1) sostituisce
solo riferimenti nativi personali; non potenzia nuovamente ID BKO già presenti
né sovrascrive attributi di reclutamento espliciti.

| Ordini | Riferimento nativo del corpo |
| --- | --- |
| Steel Lily, Iron Rose | `coat_of_plates_over_mail` |
| Verdant Oak, Wild Hunt | `battania_noble_armor` |
| Silver Wolf | `sturgian_lamellar_fortified` |
| Frost Boar | `northern_brass_lamellar_over_mail` |
| Solar Eagle, Golden Guard | `imperial_scale_armor` |
| Desert Scorpion, Dune Wind | `aserai_full_scale_armor_on_chain` |
| Steppe Drake, Crimson Horde | `khuzait_heavy_armor` |
| Sea Drake, Storm Raven | `sturgian_lamellar_fortified` (mesh SandBoxCore) |

Per Sea Drake e Storm Raven il piano indicava i mesh `nord_king_armor` di NavalDLC.
Gli oggetti BKO vengono però registrati anche senza quel modulo: si usa il mesh
Sturgian disponibile in SandBoxCore per non lasciare riferimenti asset obbligatori
quando NavalDLC è assente. È una differenza visiva rispetto ai candidati del piano;
le due definizioni degli ordini restano condizionate al modulo navale.

## Catalogo per ordine

| Ordine / ID stabile | Arma esclusiva | Corpo esclusivo | Elmo esclusivo |
| --- | --- | --- | --- |
| Steel Lily — `order_steel_lily` | `bko_steel_lily_lance` — Steel Lily Lance (`TwoHandedPolearm`) | `bko_steel_lily_armor` | `bko_steel_lily_helmet` |
| Iron Rose — `order_iron_rose` | `bko_iron_rose_arbalest` — Iron Rose Arbalest (`Crossbow`) | `bko_iron_rose_armor` | `bko_iron_rose_helmet` |
| Verdant Oak — `order_verdant_oak` | `bko_verdant_oak_greatsword` — Verdant Oak Greatsword (`TwoHandedSword`) | `bko_verdant_oak_armor` | `bko_verdant_oak_helmet` |
| Wild Hunt — `order_wild_hunt` | `bko_wild_hunt_longbow` — Wild Hunt Longbow (`Bow`) | `bko_wild_hunt_armor` | `bko_wild_hunt_helmet` |
| Silver Wolf — `order_silver_wolf` | `bko_silver_wolf_war_axe` — Silver Wolf War Axe (`OneHandedAxe`) | `bko_silver_wolf_armor` | `bko_silver_wolf_helmet` |
| Frost Boar — `order_frost_boar` | `bko_frost_boar_lance` — Frost Boar Lance (`TwoHandedPolearm`) | `bko_frost_boar_armor` | `bko_frost_boar_helmet` |
| Solar Eagle — `order_solar_eagle` | `bko_solar_eagle_lance` — Solar Eagle Lance (`TwoHandedPolearm`) | `bko_solar_eagle_armor` | `bko_solar_eagle_helmet` |
| Golden Guard — `order_gilded_lance` | `bko_gilded_lance_spatha` — Golden Guard Spatha (`OneHandedSword`) | `bko_gilded_lance_armor` | `bko_gilded_lance_helmet` |
| Desert Scorpion — `order_desert_scorpion` | `bko_desert_scorpion_bow` — Desert Scorpion Bow (`Bow`) | `bko_desert_scorpion_armor` | `bko_desert_scorpion_helmet` |
| Dune Wind — `order_dune_wind` | `bko_dune_wind_javelins` — Dune Wind Javelins (`Javelin`) | `bko_dune_wind_armor` | `bko_dune_wind_helmet` |
| Steppe Drake — `order_steppe_drake` | `bko_steppe_drake_sabre` — Steppe Drake Sabre (`OneHandedSword`) | `bko_steppe_drake_armor` | `bko_steppe_drake_helmet` |
| Crimson Horde — `order_crimson_horde` | `bko_crimson_horde_glaive` — Crimson Horde Glaive (`TwoHandedPolearm`) | `bko_crimson_horde_armor` | `bko_crimson_horde_helmet` |
| Sea Drake — `order_sea_drake` | `bko_sea_drake_great_axe` — Sea Drake Great Axe (`TwoHandedAxe`) | `bko_sea_drake_armor` | `bko_sea_drake_helmet` |
| Storm Raven — `order_storm_raven` | `bko_storm_raven_great_axe` — Storm Raven Great Axe (`TwoHandedAxe`) | `bko_storm_raven_armor` | `bko_storm_raven_helmet` |

## Munizioni esclusive aggiuntive

| Oggetto | ID | Riferimento / composizione |
| --- | --- | --- |
| Iron Rose Bolts | `bko_iron_rose_bolts` | Dardi nativi con stack e danno definiti nell'XML BKO. |
| Wild Hunt Arrows | `bko_wild_hunt_arrows` | Frecce native con stack e danno definiti nell'XML BKO. |
| Desert Scorpion Arrows | `bko_desert_scorpion_arrows` | Frecce native con stack e danno definiti nell'XML BKO. |
| Golden Guard Heavy Javelins | `bko_gilded_lance_heavy_javelins` | Ricetta `Javelin` con `bko_golden_guard_javelin_blade`; 3 pezzi. |

La ricetta Dune Wind usa `bko_dune_wind_javelin_blade` e produce 6 giavellotti.
Entrambi i pezzi BKO sono registrati come nascosti in
[`bko_crafting_pieces.xml`](../Bannerlord.KnighthoodOrders/_Module/ModuleData/bko_crafting_pieces.xml).

## Correzione del caricamento e set unici — 15/10/2026

Segnalazione in gioco: giavellotti senza statistiche e oggetti successivi mancanti,
incluse armature e armi di Dune Wind, Steppe Drake, Crimson Horde e ordini nordici;
munizioni esclusive mancanti e Silver Wolf senza arma distintiva.

Il log `rgl_log_14532.txt` riporta `bko_dune_wind_javelin_blade is not a valid valid anymore`.
Nelle fonti locali v1.5.5, `Crafting.CraftedItemGenerationHelper.GenerateCraftedItem`
richiede appartenenza sia a `CraftingTemplate.Pieces` sia a una
`WeaponDescription.AvailablePieces`. I due pezzi nascosti non erano registrati
in queste liste. L'eccezione successiva interrompe il caricamento XML degli
oggetti: `MBObjectManager.LoadXML` intercetta l'errore senza continuare dai nodi seguenti.

Correzioni nel repository:

- Associazione dei due pezzi nascosti al template Javelin tramite il nodo nativo
  `CraftingTemplates` delle CraftingPiece.
- [Trasformazione XML additiva](../Bannerlord.KnighthoodOrders/_Module/ModuleData/bko_weapon_descriptions.xslt)
  per ammetterli nelle descrizioni di lancio e mischia del giavellotto. Registrata
  come WeaponDescriptions senza XML compagno, percorso supportato da
  `MBObjectManager.GetMergedXmlForManaged`. Non sostituisce template, flag o pezzi
  nativi/altrui; applicazioni ripetute non aggiungono duplicati.
- Un solo EquipmentRoster per ciascuno dei 28 Squire/Knight, mantenendo la prima
  dotazione e i doppi set di munizioni. Nessuna variazione alle skill o ai Precettori.
- Silver Wolf Knight equipaggia `bko_silver_wolf_war_axe` al posto dell'ascia ordinaria.
- Controllo a fine inizializzazione e comando di sola lettura `bko.validate_equipment [order_id]`.
  Con `bko.debug on` registra `equipment_validation` nel logger JSONL esistente:
  ID, slot, numero di set, componenti, danni, quantità di munizioni e problemi.
  Il controllo non ricrea oggetti già caricati male: occorre riavviare dopo l'aggiornamento.

Verifiche statiche: [script di regressione](../scripts/Test-OrderEquipment.ps1), 46
oggetti, 28 roster unici, ricette ammesse, dotazioni multiple, preservazione dei
dati preesistenti e idempotenza della trasformazione; schemi nativi Items,
CraftingPieces e NPCCharacters superati. Quattro fixture negative intercettano
template/descrizione mancanti, arma distintiva assente e roster duplicato.
Build net472 senza deploy superata, zero errori/warning; sorgente NuGet locale
in cache usata per evitare il ripristino online indisponibile.
Il ripristino visivo e delle statistiche non è ancora collaudato in gioco con
queste correzioni installate. Fusione, economia e bilanciamento non rivalidati.

## Sblocchi configurati

| Famiglia | Rango minimo | Favore | Denari |
| --- | ---: | ---: | ---: |
| Munizioni Iron Rose, Wild Hunt, Desert Scorpion | 3 | 10 | 1.500 |
| Golden Guard Heavy Javelins | 3 | 20 | 2.500 |
| Arma distintiva | 5 | 40 melee / 50 ranged | 6.000 / 9.000 |
| Elmo | 6 | 45 | 7.000 |
| Armatura | 7 | 75 | 18.000 |
| Dune Wind Javelins | 5 | 20 | 2.500 |

I valori sopra sono un indice leggibile, non una configurazione: per modificare o
verificare un prezzo usare l'offerta corrispondente in `knighthood_orders.xml`.
Gli ID delle truppe conservano i suffissi storici `*_bulwark`; nel contenuto
distribuito le relative unità sono mostrate come Squire.
