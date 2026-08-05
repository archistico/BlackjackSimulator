using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Blackjack;

public sealed class ManoBlackjack
{
    private readonly List<Carta> _carte = [];
    private readonly IReadOnlyList<Carta> _carteSolaLettura;

    public ManoBlackjack(bool idoneaAlBlackjackNaturale = true)
    {
        IdoneaAlBlackjackNaturale = idoneaAlBlackjackNaturale;
        _carteSolaLettura = _carte.AsReadOnly();
    }

    public IReadOnlyList<Carta> Carte => _carteSolaLettura;

    public int NumeroCarte => _carte.Count;

    public bool IdoneaAlBlackjackNaturale { get; }

    public int TotaleMinimo => _carte.Sum(carta => carta.Valore);

    public int TotaleMigliore
    {
        get
        {
            int totale = TotaleMinimo;
            bool contieneAsso = _carte.Any(carta => carta.Rango == Rango.Asso);

            return contieneAsso && totale + 10 <= 21
                ? totale + 10
                : totale;
        }
    }

    public bool IsSoft =>
        _carte.Any(carta => carta.Rango == Rango.Asso) &&
        TotaleMinimo + 10 <= 21;

    public bool IsBlackjackNaturale =>
        IdoneaAlBlackjackNaturale &&
        NumeroCarte == 2 &&
        TotaleMigliore == 21 &&
        _carte.Any(carta => carta.Rango == Rango.Asso);

    public bool IsSballata => TotaleMigliore > 21;

    public void Aggiungi(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);

        if (carta.IsJolly)
        {
            throw new ArgumentException(
                "Il jolly non e ammesso in una mano di Blackjack standard.",
                nameof(carta));
        }

        _carte.Add(carta);
    }
}
