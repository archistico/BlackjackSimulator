namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Probability.Dealer;

/// <summary>
/// Rappresentazione immutabile della mano visibile del giocatore usata dal motore EV.
/// I semi non sono necessari: 10, Fante, Donna e Re appartengono alla categoria Dieci.
/// </summary>
public sealed class ManoProbabilitaBlackjack
{
    private readonly CategoriaCartaBlackjack[] _carte;
    private readonly IReadOnlyList<CategoriaCartaBlackjack> _carteSolaLettura;

    public ManoProbabilitaBlackjack(
        IEnumerable<CategoriaCartaBlackjack> carte,
        bool idoneaAlBlackjackNaturale = true)
    {
        ArgumentNullException.ThrowIfNull(carte);

        _carte = carte.ToArray();
        if (_carte.Length < 2)
        {
            throw new ArgumentException(
                "La mano del giocatore deve contenere almeno due carte visibili.",
                nameof(carte));
        }

        foreach (CategoriaCartaBlackjack carta in _carte)
        {
            if (!Enum.IsDefined(carta))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(carte),
                    carta,
                    "La mano contiene una categoria di carta non riconosciuta.");
            }
        }

        IdoneaAlBlackjackNaturale = idoneaAlBlackjackNaturale;
        _carteSolaLettura = Array.AsReadOnly(_carte);
    }

    public IReadOnlyList<CategoriaCartaBlackjack> Carte => _carteSolaLettura;

    public int NumeroCarte => _carte.Length;

    public bool IdoneaAlBlackjackNaturale { get; }

    public int TotaleMinimo => _carte.Sum(carta => (int)carta);

    public bool ContieneAsso => _carte.Contains(CategoriaCartaBlackjack.Asso);

    public int TotaleMigliore => CalcolaTotaleMigliore(TotaleMinimo, ContieneAsso);

    public bool IsSoft => ContieneAsso && TotaleMinimo + 10 <= 21;

    public bool IsBlackjackNaturale =>
        IdoneaAlBlackjackNaturale &&
        NumeroCarte == 2 &&
        TotaleMigliore == 21 &&
        ContieneAsso;

    public bool IsSballata => TotaleMigliore > 21;

    internal StatoManoEvBlackjack CreaStatoInterno(ConteggiCategorieBlackjack conteggiResidui) => new(
        conteggiResidui,
        TotaleMinimo,
        ContieneAsso,
        NumeroCarte,
        IdoneaAlBlackjackNaturale);

    internal static int CalcolaTotaleMigliore(int totaleMinimo, bool contieneAsso) =>
        contieneAsso && totaleMinimo + 10 <= 21
            ? totaleMinimo + 10
            : totaleMinimo;
}
