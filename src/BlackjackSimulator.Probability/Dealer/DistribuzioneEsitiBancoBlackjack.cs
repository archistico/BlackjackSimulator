namespace BlackjackSimulator.Probability.Dealer;

public sealed class DistribuzioneEsitiBancoBlackjack
{
    internal DistribuzioneEsitiBancoBlackjack(VettoreProbabilitaBancoBlackjack probabilita)
    {
        BlackjackNaturale = probabilita.BlackjackNaturale;
        Diciassette = probabilita.Diciassette;
        Diciotto = probabilita.Diciotto;
        Diciannove = probabilita.Diciannove;
        Venti = probabilita.Venti;
        VentunoNonNaturale = probabilita.VentunoNonNaturale;
        Sballamento = probabilita.Sballamento;
        SabotEsaurito = probabilita.SabotEsaurito;
    }

    public double BlackjackNaturale { get; }

    public double Diciassette { get; }

    public double Diciotto { get; }

    public double Diciannove { get; }

    public double Venti { get; }

    public double VentunoNonNaturale { get; }

    public double Sballamento { get; }

    public double SabotEsaurito { get; }

    public double Totale =>
        BlackjackNaturale +
        Diciassette +
        Diciotto +
        Diciannove +
        Venti +
        VentunoNonNaturale +
        Sballamento +
        SabotEsaurito;

    public bool IsCompleta => SabotEsaurito <= CalcolatoreDistribuzioneBancoBlackjack.TolleranzaNormalizzazione;

    public double this[EsitoFinaleBancoBlackjack esito] => esito switch
    {
        EsitoFinaleBancoBlackjack.BlackjackNaturale => BlackjackNaturale,
        EsitoFinaleBancoBlackjack.Diciassette => Diciassette,
        EsitoFinaleBancoBlackjack.Diciotto => Diciotto,
        EsitoFinaleBancoBlackjack.Diciannove => Diciannove,
        EsitoFinaleBancoBlackjack.Venti => Venti,
        EsitoFinaleBancoBlackjack.VentunoNonNaturale => VentunoNonNaturale,
        EsitoFinaleBancoBlackjack.Sballamento => Sballamento,
        EsitoFinaleBancoBlackjack.SabotEsaurito => SabotEsaurito,
        _ => throw new ArgumentOutOfRangeException(nameof(esito), esito, "Esito non riconosciuto.")
    };
}
