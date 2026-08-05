namespace BlackjackSimulator.Core.Blackjack;

public sealed class ContoGiocatoreBlackjack
{
    public ContoGiocatoreBlackjack(decimal saldoIniziale)
    {
        if (saldoIniziale < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(saldoIniziale),
                saldoIniziale,
                "Il saldo iniziale non puo essere negativo.");
        }

        SaldoIniziale = saldoIniziale;
        Saldo = saldoIniziale;
    }

    public decimal SaldoIniziale { get; }

    public decimal Saldo { get; private set; }

    public decimal TotalePuntato { get; private set; }

    public int RoundRegolati { get; private set; }

    public decimal VariazioneNetta => Saldo - SaldoIniziale;

    public bool PuoPuntare(decimal puntata) => puntata > 0 && puntata <= Saldo;

    internal void ImpegnaPuntata(decimal puntata)
    {
        if (puntata <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(puntata),
                puntata,
                "La puntata deve essere positiva.");
        }

        if (puntata > Saldo)
        {
            throw new InvalidOperationException("Il saldo del giocatore non e sufficiente per la puntata.");
        }

        decimal nuovoSaldo = checked(Saldo - puntata);
        decimal nuovoTotalePuntato = checked(TotalePuntato + puntata);
        Saldo = nuovoSaldo;
        TotalePuntato = nuovoTotalePuntato;
    }

    internal void Regola(RisultatoRoundBlackjack risultato)
    {
        ArgumentNullException.ThrowIfNull(risultato);
        Regola(risultato.RestituzioneAlGiocatore);
    }

    internal void Regola(decimal restituzione)
    {
        if (restituzione < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(restituzione));
        }

        decimal nuovoSaldo = checked(Saldo + restituzione);
        int nuoviRoundRegolati = checked(RoundRegolati + 1);
        Saldo = nuovoSaldo;
        RoundRegolati = nuoviRoundRegolati;
    }
}
