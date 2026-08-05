# Roadmap

## Stato attuale

Il progetto dispone di motore di simulazione, calcoli probabilistici esatti, analisi Monte Carlo, Hi-Lo, rischio bankroll, side bet, coaching, allenamento, report, CLI e TUI. Il gate automatico copre build, test, contratti e dataset numerici; la TUI richiede anche il controllo manuale descritto in `VALIDATION.md`.

## Prossimo obiettivo

Rendere più efficace l'allenamento manuale del conteggio e della puntata:

- sessioni brevi configurabili per difficoltà e velocità;
- inserimento rapido del running count e della puntata scelta;
- feedback immediato con spiegazione dell'errore;
- riepilogo di accuratezza, tempi e progressione;
- integrazione coerente tra CLI, TUI e report.

Il lavoro è completo quando il flusso è usabile da tastiera, coperto da test deterministici e verificato manualmente nella TUI.

## Evoluzioni successive

- Migliorare accessibilità e adattamento della TUI a terminali diversi.
- Ampliare scenari e regole senza duplicare il dominio.
- Rafforzare benchmark e controlli di regressione numerica.
- Semplificare ulteriormente comandi, messaggi d'errore e report.

La roadmap descrive capacità e risultati attesi; cronologia e note temporanee restano fuori dalla documentazione permanente.
