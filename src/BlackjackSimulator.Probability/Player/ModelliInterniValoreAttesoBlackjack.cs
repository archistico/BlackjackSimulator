namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Probability.Dealer;

internal readonly record struct StatoManoEvBlackjack(
    ConteggiCategorieBlackjack ConteggiResidui,
    int TotaleMinimo,
    bool ContieneAsso,
    int NumeroCarte,
    bool IdoneaAlBlackjackNaturale)
{
    public int TotaleMigliore =>
        ManoProbabilitaBlackjack.CalcolaTotaleMigliore(TotaleMinimo, ContieneAsso);

    public bool IsBlackjackNaturale =>
        IdoneaAlBlackjackNaturale &&
        NumeroCarte == 2 &&
        TotaleMigliore == 21 &&
        ContieneAsso;

    public bool IsSballata => TotaleMigliore > 21;

    public StatoManoEvBlackjack Aggiungi(CategoriaCartaBlackjack carta) => new(
        ConteggiResidui.Rimuovi(carta),
        checked(TotaleMinimo + (int)carta),
        ContieneAsso || carta == CategoriaCartaBlackjack.Asso,
        checked(NumeroCarte + 1),
        IdoneaAlBlackjackNaturale);
}
