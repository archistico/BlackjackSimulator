# Architettura

## Principi

Il simulatore è organizzato in progetti .NET 8 con responsabilità separate. Il dominio non dipende dall'interfaccia utente; la console compone i moduli applicativi e contiene l'integrazione con Terminal.Gui.

Le impostazioni comuni di compilazione sono centralizzate in `Directory.Build.props` e le versioni dei pacchetti in `Directory.Packages.props`.

## Moduli

- `BlackjackSimulator.Core`: regole, carte, mani, shoe, strategie e motore di simulazione.
- `BlackjackSimulator.Probability`: probabilità esatte, valore atteso, conteggio Hi-Lo, rischio e side bet.
- `BlackjackSimulator.Play`: sessioni di gioco e contratti usati dalle interfacce.
- `BlackjackSimulator.Coaching`: suggerimenti e valutazioni basati sullo stato osservabile.
- `BlackjackSimulator.Training`: esercizi e valutazione dell'allenamento.
- `BlackjackSimulator.Reporting`: modelli ed esportazione dei risultati.
- `BlackjackSimulator.Console`: CLI, TUI Terminal.Gui e composition root.
- `BlackjackSimulator.Probability.Validation`: verifica numerica riproducibile dei calcoli probabilistici.
- `BlackjackSimulator.Core.Tests`: test automatici trasversali.

## Dipendenze

`Core` non ha dipendenze dagli altri moduli. `Probability`, `Play` e `Reporting` dipendono da `Core`; `Coaching` usa `Core`, `Play` e `Probability`; `Training` usa `Core` e `Play`. L'eseguibile console aggrega i moduli senza spostare logica di dominio nella UI.

## Convenzioni

- C# con nullable reference types e warning trattati come errori.
- Build deterministica.
- Contratti serializzati versionati tramite il campo `schema`.
- Test deterministici quando è previsto un seed.
- Testo e comandi utente in italiano; nomi tecnici stabili nei formati esportati.

Quando si introduce una funzionalità, la logica va collocata nel modulo più interno possibile e coperta da test prima di essere esposta dalla CLI o dalla TUI.
