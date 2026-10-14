# Catalogo degli stendardi degli ordini

Stato: configurazione statica implementata; collaudo in gioco parziale.

I codici usano il catalogo Native di Bannerlord v1.5.5 (`Modules/Native/ModuleData/banner_icons.xml`).
Gli screenshot del Modding Kit permettono di associare i simboli alla posizione
visibile; `texture_index` e ID sono stati incrociati con il file XML installato.
Tutti gli ID scelti risultano non riservati nel catalogo consultato. La texture
`custom_banner_icons_16` è visibile nel browser ma non è referenziata dalle icone
del catalogo Native; non viene usata.

Le posizioni sono indici texture nativi, non un'identità semantica dichiarata
dal gioco. Le descrizioni dei motivi sono identificazioni visive per la mod.
Le targhette e gli stemmi dei party sono stati osservati per due compagnie
erranti; le altre configurazioni e la resa a zoom ridotto restano da verificare.

| Ordine | Motivo scelto | Icon ID | Gruppo | Materiale | Texture index | Colore campo / simbolo |
| --- | --- | ---: | --- | --- | ---: | --- |
| `order_steel_lily` | Giglio/tulipano stilizzato | 218 | Flora | `custom_banner_icons_05` | 11 | 12 / 13 |
| `order_ebon_falcon` | Rapace in volo | 115 | Animal | `custom_banner_icons_02` | 2 | 116 / 15 |
| `order_iron_rose` | Fiore a più petali | 220 | Flora | `custom_banner_icons_05` | 4 | 19 / 142 |
| `order_verdant_oak` | Ramo frondoso | 203 | Flora | `custom_banner_icons_05` | 6 | 2 / 5 |
| `order_silver_wolf` | Canide in corsa | 142 | Animal | `custom_banner_icons_04` | 14 | 205 / 250 |
| `order_solar_eagle` | Aquila ad ali spiegate | 102 | Animal | `custom_banner_icons_01` | 3 | 148 / 143 |
| `order_gilded_lance` | Lancia verticale | 306 | Handmade | `custom_banner_icons_06` | 0 | 4 / 15 |
| `order_desert_scorpion` | Scorpione | 156 | Animal | `custom_banner_icons_02` | 3 | 15 / 116 |
| `order_dune_wind` | Spirale | 414 | Sign | `custom_banner_icons_09` | 3 | 72 / 228 |
| `order_steppe_drake` | Serpente/creatura avvolta | 153 | Animal | `custom_banner_icons_03` | 5 | 10 / 116 |
| `order_crimson_horde` | Ascia | 311 | Handmade | `custom_banner_icons_06` | 10 | 142 / 250 |
| `order_sea_drake` | Creatura marina/pesce | 159 | Animal | `custom_banner_icons_03` | 14 | 233 / 238 |
| `order_storm_raven` | Uccello scuro | 114 | Animal | `custom_banner_icons_03` | 13 | 239 / 100 |
| `order_wild_hunt` | Testa di cervo | 133 | Animal | `custom_banner_icons_02` | 7 | 231 / 250 |
| `order_frost_boar` | Quadrupede robusto | 144 | Animal | `custom_banner_icons_04` | 15 | 3 / 159 |

Ogni codice usa il background base nativo `11`, un solo colore di campo e un
simbolo centrato. Il secondo colore del simbolo coincide con il primo per
evitare varianti bicolori dipendenti dai canali della texture. I colori sono
ID della palette Native, non valori RGB inseriti manualmente.

Evidenze: catalogo e schermate delle texture verificati staticamente il
14/10/2026. In gioco, le compagnie erranti dell'Ebon Falcon e della Crimson
Horde mostrano stemmi distinti nei marker sulla mappa. Nello stesso test non
compaiono bandiere fisiche sui modelli 3D dei party senza capitano; il giocatore
accetta questa limitazione, quindi non viene aggiunto un capitano né una patch
al rendering nativo. Il test non copre gli altri 13 ordini, la resa a zoom
ridotto, il save/load o le trasformazioni/conquiste.
