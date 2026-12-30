# Audit del codice

Registro dei difetti trovati nell'analisi completa del 30 dicembre 2026 (commit di partenza `2685234`) e del loro stato. Serve a riprendere il lavoro senza altro contesto: aggiornare lo stato quando un punto viene chiuso.

**Verifica**: *eseguita* = difetto riprodotto eseguendo il codice; *lettura* = dedotto dal codice, da riprodurre prima di correggere.

## Riepilogo

| ID | Gravità | Difetto | Verifica | Stato |
|---|---|---|---|---|
| A1 | Alta | Esc al tavolo TUI interrompe la partita | eseguita | **Corretto** |
| A2 | Alta | EV esatto quasi mai disponibile sulle coppie | eseguita | Parziale: manca lo split |
| A3 | Alta | Con H17 i simulatori giocano la strategia S17 | eseguita | **Corretto** |
| A4 | Alta | Indice Hi-Lo 12 contro 4 applicato fino a TC +1 | eseguita | **Corretto** |
| A5 | Alta | Penetrazione configurata ignorata senza avviso | eseguita | Parziale: riserva invariata |
| A6 | Media | "Margine banco" calcolato sul totale puntato | eseguita | **Corretto** |
| A7 | Media | Senza DAS divide coppie che non dovrebbe | eseguita su 4-4 | **Corretto** |
| A8 | Media | Assicurazione proposta senza saldo | eseguita | **Corretto** |
| A9 | Media | Il report controlla la cartella solo alla fine | lettura | **Corretto** |
| A10 | Media | Errore standard degli indici Hi-Lo non appaiato | eseguita | **Corretto** |
| A11 | Bassa | Differenze di modello e codice duplicato | lettura | Parziale: corretta la coda normale |
| A12 | Media | `validate.ps1` e `validate.sh` falliscono sul numero di test atteso | eseguita | **Corretto** |

## Corretti

I test di regressione sono in `tests/BlackjackSimulator.Core.Tests/CorrezioniAuditTests.cs`, con il prefisso dell'ID. Quelli di A10 e A11 sono in `IndiciHiLoM14_3Tests.cs` e `RischioBankrollHiLoM15_2Tests.cs`.

### A1 - Esc al tavolo TUI
Esc o Ctrl+Q durante una mano chiudevano il dialogo senza una scelta; ne seguiva un'eccezione che terminava la sessione. Ora il dialogo del tavolo ignora entrambi i tasti: come nella CLI, si esce tra un round e il successivo.

### A3 - Strategia H17
Le differenze H17 esistevano solo nell'assistente. Ora `ContestoDecisioneBlackjack.BancoPescaSuSoft17` porta la regola del tavolo alla strategia, e `StrategiaBaseBlackjack` applica le differenze per simulatori, report, dashboard e assistente. L'assistente non ha più copie proprie della tabella H17 e delle deviazioni Hi-Lo.

- Il nome della strategia è diventato `Base tabellare multi-deck` (prima conteneva `S17`): cambia anche nei CSV e nei report.
- I risultati simulati con H17 non sono confrontabili con quelli precedenti; quelli S17 della strategia base non cambiano.
- Gli indici Hi-Lo restano quelli S17 anche con H17.

### A4 - Indice Hi-Lo 12 contro 4
La regola `tc <= 0` sul true count troncato faceva pescare per ogni TC reale sotto +1. Il pareggio calcolato con l'EV esatto (3 mazzi residui, S17) è circa 0,03; a TC +0,67 l'errore costava circa 0,0095 unità. Ora si pesca solo con TC reale negativo.

- Il catalogo e `docs/data/M14_3_M6_INDEX_REFERENCE_DATASET.json` mantengono indice 0, con una nota sul true count reale.
- Il messaggio dell'assistente sulle deviazioni mostra il true count reale con due decimali.
- Residuo: 16 contro 10 (`tc >= 0`) sta già da TC reale -1, con pareggio a circa -0,14. L'effetto è piccolo; valutare insieme alla scelta generale tra troncamento e arrotondamento per difetto.

### A6 - Definizione del margine
I margini erano calcolati solo sul totale puntato, compresi raddoppi e split: circa il 12% in meno del margine per puntata iniziale, quello pubblicato di solito. Ora i risultati hanno anche `MargineBancoPerPuntataIniziale` e, per il tavolo casino, `MarginePrincipalePerPuntataIniziale`, che esclude assicurazione e side bet.

- CLI, dashboard e report mostrano entrambi e dicono a quale base si riferiscono; i CSV hanno colonne nuove in coda.
- I valori già esistenti e i grafici restano sul totale puntato.

### A7 - Coppie senza DAS
La strategia deduceva il DAS dal raddoppio offerto sulla coppia iniziale. Ora `ContestoDecisioneBlackjack.RaddoppioDopoSplitConsentito` porta la regola del tavolo a simulatori e assistente. Senza DAS non divide più 4-4 contro 5 e 6, 2-2 e 3-3 contro 2 e 3, 6-6 contro 2. CLI e TUI non espongono ancora la regola.

### A8 - Assicurazione senza saldo
Dopo una puntata pari al saldo l'assicurazione veniva proposta con massimo 0 e la scelta obbligata poteva risultare un errore. Ora non viene proposta né valutata.

### A9 - Cartella del report
La cartella non vuota era rifiutata solo dopo tutte le simulazioni. Ora `EsportatoreReportDidattico.VerificaDestinazione` la controlla prima di iniziare, e rifiuta anche un percorso che è un file.

### A10 - Errore standard degli indici
`ValutatorePuntoIndiceHiLoBlackjack` sommava in quadratura gli errori delle due azioni come se fossero indipendenti, ma le stime usano gli stessi campioni. Ora usa l'errore della differenza appaiata, `RisultatoValoreAttesoCondizionatoHiLoBlackjack.ErroreStandardDifferenza`.

Confronto con la dispersione reale su 100 ripetizioni da 40 campioni (1 mazzo, 26 carte residue, RC 0):

| Mano | Dispersione reale | Stima nuova | Stima vecchia |
|---|---|---|---|
| 16 contro 7 | 0,0185 | 0,0192 | 0,0145 |
| 16 contro 9 | 0,0120 | 0,0125 | 0,0121 |
| 12 contro 4 | 0,0127 | 0,0125 | 0,0165 |
| 11 contro 9 | 0,0148 | 0,0133 | 0,0233 |

Gli EV e gli indici trovati non cambiano; possono cambiare gli intervalli di confidenza e il giudizio `Affidabilita` degli indici generati per campionamento.

### A12 - Conteggio dei test nella validazione
`validate.ps1` e `validate.sh` pretendevano esattamente 1092 casi di test, già superati al commit di partenza. Ora richiedono un minimo: aggiungere test non rompe più la validazione, toglierne sì.

## Aperti

### A2 - EV esatto sulle coppie
`AdapterValoreAttesoOsservabileBlackjack`, `ConfigurazioneAdapterEvOsservabileBlackjack`.

Fatto:
- Se manca solo lo split, gli EV esatti delle altre azioni restano visibili in CLI e TUI come elenco incompleto. Consiglio, correttezza e perdita EV continuano a usare il riferimento tabellare.
- Le azioni normali hanno la precedenza sul budget, salito da 1 a 6 milioni di stati. Con 1 milione mancava l'EV anche per mani che non sono coppie, come da A-2 ad A-6 contro 2 con 6 mazzi. Lo split resta limitato a 1 milione.

Misura su 7 coppie contro 2, 6 e 10 con 1 e 6 mazzi (S17, DAS, massimo 4 mani): EV completo in 6 casi su 42 (prima 3), parziale negli altri 36 (prima nessun valore), al massimo circa 1 secondo per decisione.

Resta: l'EV dello split. Il calcolo esatto con mazzo condiviso cresce troppo (6 mazzi e 2 mani: oltre 200 secondi), quindi serve scegliere un metodo approssimato, da etichettare come tale. Le coppie di 10 con più di 2 mani non sono supportate.

### A5 - Penetrazione effettiva
`DeveMescolare` in `RunnerSessioneBlackjack`, `RunnerSessioneCasinoBlackjack`, `SessioneInterattivaBlackjack`. La riserva di sicurezza anticipa il mescolamento. Con taglio al 75%:

| Scenario | Penetrazione effettiva media |
|---|---|
| 1 mazzo, 1 giocatore | 49% |
| 2 mazzi, 1 giocatore | 74% |
| 2 mazzi, 3 giocatori (casino) | 19% |
| 6 mazzi, 3 giocatori (casino) | 73% |
| 6 mazzi, 5 giocatori (casino) | 54% |
| 6 mazzi, 7 giocatori (casino) | 36% |

I confronti tra numeri di mazzi mescolano quindi due effetti.

Fatto: i risultati riportano `PenetrazioneEffettivaMedia` e `MescolamentiAnticipati`, visibili in CLI, dashboard, report HTML e CSV (colonne aggiunte in coda). La regola è ora in un solo punto, `PoliticaMescolamentoBlackjack`. I risultati simulati non cambiano. La partita interattiva non mostra ancora il dato.

Resta: ridurre la riserva, oggi pari a 30 carte per postazione con 4 mani. Cambierebbe tutti i risultati a pochi mazzi e richiede di gestire l'esaurimento del sabot a metà round.

### A11 - Altri punti
- L'EV condizionato al conteggio ottimizza le scelte successive conoscendo tutta la composizione: Hit e Split risultano leggermente sopravvalutati.
- Il calcolatore dello split distribuisce la seconda carta della seconda mano più tardi del motore di gioco.
- `RoundBlackjack` e `RoundTavoloBlackjack` duplicano il motore del round.

Fatto: la distribuzione normale di `CalcolatoreRischioBankrollHiLoBlackjack` è ora precisa anche nelle code, dove prima una probabilità molto piccola poteva risultare zero o dimezzata.

## Controlli positivi

- Margine della strategia base con 6 mazzi e S17, su 28 milioni di round: 0,41% ± 0,02 per puntata iniziale, in linea con il valore atteso di circa 0,4%.
- Alla lettura risultano corretti mescolamento, pagamenti, peek, assicurazione, distribuzione del banco e side bet.

## Non coperto

Modelli di dati di rischio, sizing e varianza, testi di aiuto e alcuni file secondari della console non sono stati letti a fondo. Manca una partita completa nella TUI su terminale reale.
