# Riferimenti

## Fonti esterne

- [Blackjack in Color](https://www.blackjackincolor.com/index.htm): materiale divulgativo su conteggio, frequenze del true count, vantaggio e rischio. È usato per confronti qualitativi, non come fonte di valori esatti del gate.
- [Blackjack card counting probabilities — Mathematics Stack Exchange](https://math.stackexchange.com/questions/2824544/blackjack-card-counting-probabilities): discussione combinatoria utile per verificare impostazione e ordini di grandezza. Non è una golden source.
- [Terminal.Gui su GitHub](https://github.com/tui-cs/Terminal.Gui): sorgente e documentazione ufficiale della libreria TUI.
- [Terminal.Gui overview](https://gui-cs.github.io/Terminal.Gui/docs/overview.html): guida ufficiale ai concetti dell'interfaccia.
- [Terminal.Gui su NuGet](https://www.nuget.org/packages/Terminal.Gui): pacchetto e versioni pubblicate.

## Criteri d'uso

Le fonti esterne aiutano a validare definizioni, formule e tendenze. Non vengono trasformate automaticamente in valori attesi: regole del tavolo, numero di mazzi, penetrazione, payout, peek e convenzioni di conteggio devono coincidere.

I valori esatti usati dal progetto sono conservati nei dataset JSON in `docs/data` e verificati dal gate automatico. Ogni valore deve essere riproducibile tramite enumerazione, formula chiusa o simulazione deterministica documentata nel codice e nei test.

Per Perfect Pairs il calcolo combinatorio distingue coppia perfetta, colorata e mista sul totale delle combinazioni di due carte. Per 21+3 le categorie sono mutuamente esclusive e classificate con precedenza esplicita. I confronti tra side bet usano valore atteso netto per unità e mantengono il contesto della paytable.

Quando si aggiunge una fonte, annotare nel dataset o nel test quali assunzioni supporta e non copiare risultati privi di regole complete o di un metodo di riproduzione.
