# Validazione

## Gate automatico

Da PowerShell:

```powershell
.\scripts\validate.ps1
```

Da una shell POSIX:

```bash
./scripts/validate.sh
```

Il gate esegue restore, build Release con warning come errori, suite xUnit, controllo della solution e verifica numerica. Controlla inoltre i contratti principali, gli snapshot testuali della console e l'integrità dei dataset di riferimento in `docs/data`.

Un'esecuzione è valida solo se termina con exit code zero e con il messaggio `BLACKJACK SIMULATOR FULL VALIDATION PASSED`.

## Riferimenti numerici

I file JSON in `docs/data` sono asset di test, non documentazione storica. Contengono casi riproducibili per:

- distribuzioni del banco e valore atteso del giocatore;
- split e peek;
- indici, frequenze e spread Hi-Lo;
- Perfect Pairs e 21+3;
- confronto e sensibilità delle side bet.

I nomi dei file e gli identificatori `schema` sono mantenuti stabili per compatibilità con strumenti e test. Un riferimento numerico può entrare nel gate solo se specifica regole, composizione, convenzione dei payout, tolleranza e metodo di riproduzione.

## Controllo manuale della TUI

Il gate automatico non sostituisce un controllo visivo. Prima di una release eseguire:

1. `dotnet run --project src/BlackjackSimulator.Console -- tui` in un terminale interattivo di almeno 90x34.
2. Verificare navigazione da tastiera, focus, scorciatoie e chiusura pulita.
3. Avviare una partita con un preset e provare hit, stand, double e split quando disponibili.
4. Aprire le dashboard e controllare allineamento, aggiornamento e leggibilità dei valori.
5. Ridimensionare il terminale e verificare che l'avviso di dimensione minima sia comprensibile.
6. Confermare che input/output rediretti vengano rifiutati con un messaggio chiaro.

## Verifica prima della distribuzione

- Eseguire il gate completo su un albero pulito.
- Eseguire il controllo manuale della TUI sui sistemi supportati.
- Verificare gli artefatti prodotti da `dotnet publish` in una directory temporanea.
- Non modificare a mano report o dataset generati per far passare i controlli.
