# Caricamento delle rivalità XML

Decisione implementata il 13/10/2026, limitata al caricamento dei dati.

Il file distribuito contiene 30 `<Rival id="..." penalty="..." />`, mentre il
parser precedente leggeva soltanto `order_id`, ignorando tutte le rivalità.

Il formato canonico è `<Rival id="order_target" />`: conserva il contenuto già
distribuito e la convenzione `id` delle definizioni XML. `order_id` resta un
alias compatibile con il parser precedente. I valori vengono privati degli
spazi esterni. Se entrambi gli attributi non vuoti discordano, prevale `id` e
viene emesso un warning. I duplicati sono ignorati senza distinzione di maiuscole.
Un elemento senza identificativo valido viene ignorato con warning.

Dopo il caricamento di tutti i moduli attivi, i riferimenti assenti dal registro
producono un warning con ordine sorgente e ID bersaglio. Il riferimento viene
conservato: può indicare un modulo opzionale assente, non necessariamente un
errore di battitura. Le rivalità restano direzionali come nell'XML; non vengono
aggiunti automaticamente legami reciproci.

`penalty` resta riservato e ignorato. La possibile perdita di Favore/reputazione
per azioni contro un ordine è una proposta dell'utente, non una regola definita:
restano da scegliere evento, destinatario, metrica (Favore o relazione), segno e
cumulo con le penalità esistenti. Questa modifica non applica penalità né altera AI,
diplomazia, schema dei salvataggi o regole di combattimento.

## Verifica mirata

```powershell
dotnet run --project .\tests\RivalLoading\RivalLoading.csproj
dotnet build .\Bannerlord.KnighthoodOrders\Bannerlord.KnighthoodOrders.csproj -c Debug -p:ModuleId=
```

Il test compila direttamente il loader e i modelli di produzione, usando stub
soltanto per logging, localizzazione e inventario dei moduli. Verifica 30/30
Rival con NavalDLC presente, 26 Rival/13 ordini senza DLC, alias `order_id`,
precedenza del canonico, spazi, duplicati, ID vuoti, riferimenti tra moduli e
warning per un ID inesistente. L'eseguibile di verifica usa il runtime .NET 10
installato; la mod conserva `net472`, C# 10 e BUTR SDK 1.1.0.124.

Il test non verifica save/load o comportamento in campagna. Il combattimento tra
ordini dello stesso regno richiede una verifica distinta delle regole native.
