# Contesto migrato — 13/10/2026

Origine: chat «Confronta agenti AI», ID `6acdd4c5-f21c-83eb-8348-06f74d2b0786`. Sono recuperabili cinque interventi dell'utente; le risposte precedenti appaiono come riferimenti interni senza testo. Questo documento non ricostruisce le parti mancanti.

## Dichiarato dall'utente, da verificare nel codice
- Mod ispirata alla gestione degli ordini e degli ordini custom di Prophesy of Pendor, reinterpretati per Bannerlord.
- Capitoli in città/castelli: benefici di lealtà, sicurezza e prosperità, con costi in tasse e cibo. I tier aumentano bonus e malus.
- Dal tier 3 il capitolo genera pattuglie; possono esistere pattuglie erranti senza capitolo.
- Pattuglie contro banditi e nemici del regno; rivalità tra ordini, con attacchi alle pattuglie rivali incontrate.
- Rivalità definite in XML.
- Progressione nei ranghi con ricompense come reclutamento truppe e acquisto equipaggiamento; gestione e presenza degli ordini sono la priorità espressa.

## Stato tecnico osservato
- Mod Git con remote `https://github.com/MatteNeri/Bannerlord.KnighthoodOrders.git`; stato iniziale pulito.
- Decompilati Git separati senza remote osservati; ultimo commit `f83e90c`, messaggio `bannerlord v1.5.5`; stato iniziale pulito.
- `supported-game-versions.txt`: `v1.5.5`. Versione effettiva installata ancora da verificare.
- Progetto BUTR SDK `1.1.0.124`, target effettivo `net472`; la specifica parla anche di net6, quindi va riconciliata con l'implementazione.
- Specifica esistente contiene XML estensibile, conversione di truppe elite, soft dependency e decisioni su persistenza. Sono specifiche, non prove automatiche di funzionalità.

## Continuità
All'inizio di una nuova chat leggi AGENTS.md, questo contesto e la parte pertinente di PROJECT_SPEC.md. Per una nuova decisione registra problema, alternative, scelta, conseguenze e stato (proposta/confermata/implementata). Non attribuire all'utente decisioni presenti solo in una proposta dell'assistente.
