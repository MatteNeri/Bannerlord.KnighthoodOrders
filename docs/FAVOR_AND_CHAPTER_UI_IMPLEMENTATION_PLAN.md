# Piano di implementazione — Favore e interfaccia del capitolo

Data: 16/10/2026. Stato: piano separato per la prossima implementazione UI. Le decisioni sotto sono quelle accettate nella conversazione; i dettagli tecnici condizionati sono segnalati. La creazione del piano non esegue coding o deploy.

## 1. Base di partenza e risultato atteso

L'utente dichiara implementato il precedente `CHAPTER_MENUS_AND_ORDER_LORE_PLAN.md`. Il checkout attuale conferma staticamente voci dirette di consegna e accesso alla bacheca in `KnighthoodOrderCampaignBehavior.AddChapterhouseSubmenu`, routing del dialogo per la quest selezionata, riepilogo dei premi, dottrina da `order.Description` e spiegazioni aggiornate per esterni/membri. Questo controllo non equivale a un collaudo completo dell'implementazione precedente.

Questo nuovo intervento presenta il Favore come valuta e completa la leggibilità della sala capitolare utilizzando i percorsi già implementati. Il saldo deve essere immediatamente visibile quando serve; rango, relazione e stato della sede devono avere un significato distinto. Le regole economiche, le quest e la lore rimangono quelle di D-04/D-06 della specifica e del codice aggiornato.

## 2. Decisioni confermate

- Indicatore del Favore nella barra della campagna, accanto all'Influenza.
- Favore in alto a destra durante il dialogo con il Precettore del proprio ordine, vicino alle risorse già presenti.
- Icona definitiva scelta: **C, scudo con alloro**, comune a tutti gli ordini. Nome e stendardo identificano l'ordine.
- Sala capitolare con riepilogo compatto e azioni contestuali; nessuna schermata gestionale completa a schede in questa implementazione.
- Favore spendibile, rango/progressione e relazione con l'ordine sono informazioni distinte. Spendere Favore non abbassa il rango.
- Un esterno vede relazione e stato di esterno. Nel capitolo di un altro ordine il Favore del proprio ordine non viene presentato come spendibile presso quell'interlocutore.
- Un saldo esistente resta leggibile quando la relazione negativa sospende i servizi; il motivo della sospensione è esplicito.
- L'icona viene integrata subito come asset definitivo, senza icone temporanee nel risultato consegnato.

La consegna presso qualsiasi capitolo dello stesso ordine appartiene al precedente intervento e va conservata. La sede d'origine resta un riferimento pratico.

## 3. Presentazione prevista

### Barra della campagna

Mostrare **icona + saldo**, solo quando esiste un'appartenenza attiva valida. Non mostrare uno zero permanente al giocatore senza ordine. Usare la posizione effettiva dell'Influenza nella barra attiva: nella versione nativa analizzata è tra gli indicatori secondari, quindi non presumere che sia sempre visibile nella barra contratta. La posizione concordata segue l'Influenza anche quando si espande la barra.

Tooltip, con valori dimostrativi:

```text
Favor — Order of the Golden Guard
180 / 300 available
Weekly assignment: +15
Next assignment: in 3 days
Used for Order requisitions and armory purchases.
```

Saldo, cap e assegnazione provengono dai dati attivi dell'ordine. Se il passivo è sospeso, mostrarne il motivo al posto di promettere il prossimo accredito. Il contatore non deve lampeggiare o suggerire penalità al raggiungimento del cap. Il tooltip informa; non aggiunge un nuovo menu obbligatorio.

### Dialogo col Precettore

Il blocco in alto a destra mostra icona e Favore attuale per il proprio ordine; usa il denaro già mostrato dalla UI nativa, senza duplicarlo. Il tooltip conserva cap e dettaglio settimanale. Un riepilogo compatto del contesto indica nome dell'ordine, rango e relazione istituzionale senza inserirli tutti nel saluto parlato.

Per un esterno, o parlando con un altro ordine, mostrare la relazione con l'ordine interlocutore e lo stato di esterno; nascondere il suo contatore del Favore. Nei dialoghi estranei agli ordini non compare il pannello BKO.

La relazione nativa di `MissionConversationVM` è con il personaggio interlocutore. La relazione BKO è condivisa dall'ordine e rappresentata dal GM: etichettarla **Order relation**, con riferimento al GM nel tooltip. Non sostituire globalmente il valore della relazione personale per farlo coincidere con quella dell'ordine.

I valori devono aggiornarsi dopo una consegna, donazione, requisizione, adesione o acquisto durante la stessa visita. Il saluto del Precettore torna a essere una frase breve quando il pannello espone già le statistiche. L'indicatore deve funzionare sia nella conversazione aperta dalla mappa sia parlando nella scena.

### Sala capitolare e armeria

Mantenere il menu contestuale implementato. Organizzare la presentazione in questo ordine:

1. Identità: stendardo/nome dell'ordine, sede e Precettore.
2. Sede: livello e presidio Squire/Knight con dati effettivi. Stato della pattuglia solo se disponibile e comprensibile, senza creare un nuovo pannello di controllo della simulazione.
3. Stato personale: rango e Favore per il membro; relazione e stato di esterno negli altri casi. Nessuna duplicazione necessaria dei dati già leggibili nella barra.
4. Azioni: prima incarichi pronti, poi incarichi disponibili, requisizioni, armeria, udienza e informazioni; accessi e condizioni restano quelli esistenti. Preservare decisioni feudali e investiture già gestite.

Nell'armeria riutilizzare la stessa icona nei punti in cui la UI consente di presentare saldo/costi come elementi grafici. Non introdurre una schermata custom solo per sostituire la parola Favor nelle opzioni native. I prezzi restano sempre leggibili con etichetta/tooltip: l'icona non è l'unico modo di riconoscere la risorsa.

Esempio concettuale, testi inglesi come da D-06:

```text
[Banner] GOLDEN GUARD — Epicrotea Chapter
Tier II · Preceptor Cassian · 18 Squires / 6 Knights
Rank 4                         [Favor icon] 180
Order relation: +24

> Report completion: "Convoy to …"
  Available assignments
  Requisition troops
  Order armory
  Speak with the Preceptor
  Chapter information
  Return to settlement
```

Il mockup rappresenta la gerarchia; le quantità, il nome e il numero di azioni derivano dal gioco, non da costanti di esempio.

## 4. Asset definitivo

Sorgente selezionata: `assets/ui/favor/favor-source.png`, PNG 1254×1254 con alpha, scudo con alloro. Provenienza e prompt sono documentati in `assets/ui/favor/README.md` e `artifacts/favor-icon-concepts/PROMPTS.md`. Il PNG sorgente è già presente; non è ancora uno sprite caricato dal gioco.

Durante l'implementazione:

1. Verificare dimensione effettiva degli indicatori nativi e scala UI; preparare le esportazioni da questa sorgente conservandola integra. Controllare soprattutto alloro, contorno e contrasto su sfondi scuri.
2. Validare il percorso di importazione con le risorse della versione installata: formato texture supportato, definizione sprite, eventuale atlante e caricamento dal modulo. Non assumere che basti mettere un PNG in `GUI`.
3. Inserire le risorse runtime sotto `_Module/GUI` o nell'esatta struttura richiesta dal loader verificato. Usare ID con prefisso `bko_`/`BKO.` ed evitare di sovrascrivere risorse native.
4. Definire brush/widget per la stessa icona nelle due superfici, adattandone solo la scala. Caricare e rilasciare la categoria sprite secondo il lifecycle nativo verificato.
5. Includere le risorse nella distribuzione della mod e verificare che la build con `ModuleId` vuoto non le copi nel gioco. L'eventuale deploy resta un'azione separata.

La verifica del loader e la prova di caricamento dell'icona sono il primo passo tecnico del lavoro, così il risultato non dipende da un asset lasciato per dopo. PNG finale, risorse registrate e contatore collegato costituiscono un'unica consegna UI.

## 5. Dati e struttura del codice

Creare un piccolo servizio di lettura dello stato UI, condiviso fra barra, dialogo e riepilogo del capitolo. Nome proposto: `OrderUiStateProvider`. Deve distinguere ordine di appartenenza e ordine interlocutore e leggere unicamente dati esistenti:

- `ActivePlayerOrderId`, `IsMember`, `GetOrderFavor`, `GetOrderFavorCap`;
- `GetPlayerProgressionRank`, punti e soglia successiva dalla progressione XML;
- `GetOrderRelation`, `GetDaysUntilOrderFavorPayment`, `IsOrderFavorPaymentSuspended`;
- definizione e stendardo dell'ordine, sede, tier e presidio quando pertinenti.

Usare snapshot in memoria aggiornabili, senza un secondo saldo o nuovo stato persistente. Mostrare un ordine sconosciuto come contesto indisponibile, senza scegliere Steel Lily o un altro ordine come sostituto. Per leggere il pannello non chiamare metodi `GetOrCreate*` che generano eroi, capitoli, offerte o pattuglie.

Aggiornare all'apertura, ai refresh nativi e dopo le azioni BKO pertinenti. Se non esiste un evento adeguato, una lettura leggera e limitata al contesto visibile è preferibile a un refactor di tutti i sistemi economici: confrontare i valori prima di notificare la UI e non scandire il mondo a ogni frame. Eventuali subscription, VM e layer devono essere rimossi alla chiusura della schermata e alla fine della campagna.

## 6. Fattibilità e punti di integrazione

Le fonti native lette sono nello snapshot locale `C:\code\M&B_Bannerlord_Decompiled\decompiled`, descritto dal contesto come v1.5.5. La firma degli assembly installati e il loader delle risorse devono ancora essere verificati per questo intervento.

| Punto verificato | Implicazione | Stato |
| --- | --- | --- |
| `CampaignSystem.ViewModelCollection/TaleWorlds.CampaignSystem.ViewModelCollection.Map.MapBar/MapInfoVM.cs`: `CreateItems`, `PrimaryInfoItems`, `SecondaryInfoItems`, `Refresh`, `UpdatePlayerInfo` | È presente una lista di indicatori; l'Influenza è secondaria. Inserire una sola voce BKO relativamente a quella attiva. | Supportato staticamente; registrazione e aggiornamento della voce BKO da validare. |
| Nella stessa cartella `MapInfoItemVM.cs`: `ItemId`, `VisualId`, valore e tooltip | Il contatore dispone dei dati necessari; il nuovo ID visivo deve avere una risorsa grafica effettivamente risolta. | Supportato staticamente; brush/sprite custom condizionati alla verifica del loader. |
| `Modules/NavalDLC/.../NavalMapInfoVM.cs`: override di `CreateItems` e inserimento salute nave | Esistono derivazioni e altri indicatori: non sostituire il VM attivo, non ricostruire o ordinare globalmente le liste. | Interazione da verificare in implementazione. |
| `Modules/SandBox/SandBox.GauntletUI/SandBox.GauntletUI.Map/GauntletMapBarGlobalLayer.cs`: `Initialize`, `OnMapConversationStarted/Over` | La barra è un layer dedicato sospeso nei dialoghi: il Favore in conversazione richiede un'integrazione propria. | Supportato staticamente. |
| `.../SandBox.GauntletUI.Map/GauntletMapConversationView.cs`: `CreateConversationView`; `.../SandBox.GauntletUI.Missions/MissionGauntletConversationView.cs`: movie `SPConversation` | Coprire i due ingressi senza due fonti di dati divergenti o pannelli doppi. | Condizionato a verifica dei prefab e del lifecycle. |
| `CampaignSystem.ViewModelCollection/TaleWorlds.CampaignSystem.ViewModelCollection.Conversation/MissionConversationVM.cs`: `GoldText`, `Relation`, `Refresh` | Riutilizzare l'oro e tenere distinta la relazione personale dalla relazione istituzionale BKO. | Supportato staticamente. |

UIExtenderEx è già dichiarato nelle dipendenze del modulo; `SubModule.OnSubModuleLoad` non ne registra ancora un'estensione BKO. Il progetto contiene una proprietà di versione, ma ciò non dimostra che registrazione, mixin e prefab necessari siano pronti: verificarne le API negli assembly effettivamente risolti.

Preferire estensioni limitate del VM/prefab tramite i meccanismi disponibili. Se occorre una patch Harmony, documentare prima metodo, firma/versione, necessità e interazioni: eventuale postfix aggiunge/aggiorna solo la voce BKO, senza saltare il metodo o sostituire il risultato delle altre mod. Non usare un `OverrideView` globale come scorciatoia per sostituire barra o conversazioni native. Se l'ancoraggio grafico richiede interventi estesi, registrare il costo concreto e rivedere quel punto prima di codificarlo.

**Esito:** dati e struttura a indicatori rendono il progetto fattibile; caricamento dell'asset ed estensione concreta delle due UI restano condizionati alla verifica iniziale. Nessuna compatibilità universale è deducibile dalla sola compilazione.

## 7. Ordine di implementazione

1. Ricontrollare checkout, versione e risorse/API effettive. Annotare metodi, prefab, percorso sprite e strategia di estensione verificati. Preservare l'implementazione del piano precedente.
2. Completare il caricamento dell'asset C e il servizio di lettura dati. Non consegnare la UI con un'icona provvisoria.
3. Integrare indicatore e tooltip nella barra; inserimento idempotente, comportamento corretto senza appartenenza, refresh dopo accrediti/spese e compatibilità con la barra attiva.
4. Integrare il pannello del Precettore nei due tipi di conversazione; applicare visibilità per ordine, aggiornamento immediato e gestione del focus. Il pannello informativo non deve rubare i comandi del dialogo.
5. Snellire il saluto e organizzare il riepilogo della sala secondo la gerarchia concordata. Riutilizzare l'icona nell'armeria dove tecnicamente appropriato. Conservare percorsi di consegna, investiture e decisioni feudali implementati.
6. Build di verifica con `dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=`; leggere errori/warning. Deploy solo quando richiesto. Aggiornare esclusivamente questo piano e la documentazione dell'asset con esito e limiti.

## 8. Collaudo condiviso breve

Una sessione su salvataggio di prova basta per il primo giro: l'utente osserva il gioco, Codex confronta log e valori.

- **Da esterno a membro:** entra nel capitolo, leggi il rapporto con l'ordine, aderisci e riapri barra/dialogo. L'icona appare con saldo corretto, una sola volta. Visita poi un altro ordine: nessun portafoglio spendibile attribuito a quell'ordine.
- **Guadagna e spendi:** consegna una quest pronta, compra un oggetto e richiedi truppe. Guarda il saldo nelle tre superfici senza dover chiudere e riaprire tutto; verifica che il rango non scenda dopo la spesa e che il tooltip al cap o col passivo sospeso sia veritiero.
- **Leggibilità e ritorno:** prova barra contratta/espansa, almeno due scale UI disponibili e i dialoghi da menu/scena; controlla alloro, numeri e sovrapposizioni. Salva, ricarica e ripeti un'apertura/chiusura; eventuale verifica DLC navale o altra UI mod si fa quando presente, senza dichiararla superata se non provata.

Log mirati solo su inizializzazione, mancata risoluzione risorsa/contesto ed errori; niente dump per frame. In caso di problema distinguere saldo reale, dato letto dal VM e valore mostrato. Una build riuscita verifica il codice, il playtest verifica presenza e leggibilità della UI, e il giudizio dell'utente verifica se la nuova presentazione aiuta davvero.

**Completamento:** icona C distribuita e visibile, Favore corretto accanto all'Influenza e col Precettore, visibilità coerente per membro/esterno, informazioni personali tolte dal saluto ridondante, menu del capitolo leggibile e nessuna regressione nei percorsi già implementati. Nessuna migrazione dei salvataggi o nuova economia necessaria.

## 9. Esito dell'implementazione e verifiche

- **Stato implementativo:** Completato e verificato staticamente (build `Debug` net472 con 0 errori e 0 avvisi).
- **Asset e Sprite runtime:** sorgente `assets/ui/favor/favor-source.png` esportata con antialiasing bicubico ad alta qualità a 128×128 in `Bannerlord.KnighthoodOrders/_Module/GUI/bko_favor_icon.png`. Caricamento texture e registrazione sprite `bko_favor_icon` implementati in `OrderUiAssetLoader`. Brush nativo `MapBar.Right.Icons` esteso dinamicamente con il layer `bko_favor` e registrato brush autonomo `BKO.Favor.Icon`.
- **Servizio snapshot:** `OrderUiStateProvider` implementato per la lettura unificata dello stato senza invocare metodi generatori `GetOrCreate*`.
- **Barra della campagna:** patch Harmony `OrderMapBarPatches` su `MapInfoVM.UpdatePlayerInfo` per inserimento idempotente dell'item `bko_favor` accanto a `influence` con tooltip dettagliato (saldo, cap, accredito settimanale, sospensioni) e rimozione dinamica quando il giocatore non è membro (nessuno zero permanente).
- **Dialogo col Precettore:** overlay Gauntlet `PreceptorConversationPanel` gestito da `OrderConversationOverlayManager` e bindato a `PreceptorConversationPanelVM`, attivato via patch su `MissionConversationVM`. Mostra contesto istituzionale, rango e Favore spendibile per i membri; mostra solo relazione istituzionale e stato di esterno per gli altri ordini o non membri.
- **Menu capitolare e armeria:** riepilogo in `AddChapterhouseSubmenu` riorganizzato secondo la gerarchia concordata (Identità ordine/sede, Sede con tier romano e presidio, Stato personale con Favore e relazione GM, Avvisi). Saluto parlato del Precettore snellito rimuovendo le statistiche ridondanti.
- **Limiti residui:** la verifica visiva in-game dell'allineamento grafico a diverse scale UI e del rendering del layer in missione/mappa richiede collaudo sul client con salvataggio di prova come da sezione 8. Deploy non eseguito (disabilitato via `ModuleId=`).
