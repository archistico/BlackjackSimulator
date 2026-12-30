# Blackjack Simulator

Simulatore e ambiente didattico per il blackjack, scritto in C# su .NET 8. Include simulazione Monte Carlo, calcoli esatti di probabilità e valore atteso, strategia e coaching, conteggio Hi-Lo, analisi del rischio, side bet, report e un'interfaccia testuale interattiva.

Il software ha finalità tecniche e formative. I risultati statistici non eliminano il margine del banco e non costituiscono una promessa di vincita.

## Requisiti

- .NET SDK 8
- PowerShell su Windows oppure una shell POSIX per gli script di validazione
- terminale interattivo di almeno 90x34 per la TUI

## Avvio rapido

Interfaccia testuale:

```powershell
dotnet run --project src/BlackjackSimulator.Console -- tui
```

Partita guidata in console:

```powershell
dotnet run --project src/BlackjackSimulator.Console -- gioca
```

Durante il turno le carte sono disegnate in ASCII art e l'assistente può mostrare il consiglio con i valori attesi:

![Turno di gioco nella CLI: fante del banco e carta coperta, mano da 20 del giocatore e consiglio con i valori attesi](docs/images/cli-turno.png)

A fine round sono mostrate tutte le mani, comprese quelle nate da uno split:

![Esito di un round nella CLI: banco sballato e due mani vinte dopo lo split di una coppia di 8](docs/images/cli-split.png)

Alcuni comandi utili:

```powershell
dotnet run --project src/BlackjackSimulator.Console -- simula
dotnet run --project src/BlackjackSimulator.Console -- confronta strategie --round 5000
dotnet run --project src/BlackjackSimulator.Console -- confronta conteggio --round 5000
dotnet run --project src/BlackjackSimulator.Console -- confronta mazzi --round 5000
dotnet run --project src/BlackjackSimulator.Console -- casino --round 10000
dotnet run --project src/BlackjackSimulator.Console -- report blackjack-report --round 10000
dotnet run --project src/BlackjackSimulator.Console -- presets
dotnet run --project src/BlackjackSimulator.Console -- help preset
```

Usare `--help` per l'elenco completo delle opzioni. I preset consentono di avviare configurazioni note senza ripetere tutti i parametri.

## Validazione

Su Windows:

```powershell
.\scripts\validate.ps1
```

Su sistemi POSIX:

```bash
./scripts/validate.sh
```

Il controllo completo comprende build, test e riferimenti numerici. La procedura e il controllo manuale della TUI sono descritti in [docs/VALIDATION.md](docs/VALIDATION.md).

## Documentazione

- [Architettura](docs/ARCHITECTURE.md)
- [Validazione](docs/VALIDATION.md)
- [Riferimenti](docs/REFERENCES.md)
- [Roadmap](docs/ROADMAP.md)
- [Audit del codice](docs/AUDIT.md)

I dataset JSON in `docs/data` sono input versionati della validazione automatica e vanno modificati solo insieme ai relativi contratti e test.
