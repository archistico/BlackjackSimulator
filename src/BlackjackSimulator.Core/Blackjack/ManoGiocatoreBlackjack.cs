using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Blackjack;

public sealed class ManoGiocatoreBlackjack
{
    private readonly ManoBlackjack _mano;

    internal ManoGiocatoreBlackjack(
        decimal puntata,
        bool idoneaAlBlackjackNaturale,
        bool derivataDaSplit,
        StatoManoGiocatoreBlackjack statoIniziale)
    {
        if (puntata <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(puntata));
        }

        Puntata = puntata;
        DerivataDaSplit = derivataDaSplit;
        Stato = statoIniziale;
        _mano = new ManoBlackjack(idoneaAlBlackjackNaturale);
    }

    public IReadOnlyList<Carta> Carte => _mano.Carte;

    public int NumeroCarte => _mano.NumeroCarte;

    public int TotaleMinimo => _mano.TotaleMinimo;

    public int TotaleMigliore => _mano.TotaleMigliore;

    public bool IsSoft => _mano.IsSoft;

    public bool IsBlackjackNaturale => _mano.IsBlackjackNaturale;

    public bool IsSballata => _mano.IsSballata;

    public bool DerivataDaSplit { get; }

    public bool Raddoppiata { get; private set; }

    public bool Resa { get; private set; }

    public decimal Puntata { get; private set; }

    public StatoManoGiocatoreBlackjack Stato { get; internal set; }

    public int NumeroDecisioni { get; private set; }

    public RisultatoManoBlackjack? Risultato { get; internal set; }

    internal ManoBlackjack Mano => _mano;

    internal void Aggiungi(Carta carta) => _mano.Aggiungi(carta);

    internal void RegistraDecisione() => NumeroDecisioni++;

    internal void RaddoppiaPuntata()
    {
        Puntata = checked(Puntata * 2m);
        Raddoppiata = true;
        NumeroDecisioni++;
    }

    internal void SegnaResa()
    {
        Resa = true;
        NumeroDecisioni++;
    }
}
