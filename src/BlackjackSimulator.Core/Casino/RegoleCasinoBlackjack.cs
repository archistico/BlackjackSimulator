using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Casino;

public sealed record RegoleCasinoBlackjack
{
    public RegoleCasinoBlackjack(
        RegoleRoundBlackjack regoleRound,
        bool assicurazioneConsentita = true,
        decimal frazioneMassimaAssicurazione = 0.5m,
        decimal moltiplicatoreProfittoAssicurazione = 2m,
        PaytablePerfectPairsBlackjack? paytablePerfectPairs = null,
        PaytableVentunoPiuTreBlackjack? paytableVentunoPiuTre = null)
    {
        ArgumentNullException.ThrowIfNull(regoleRound);

        if (frazioneMassimaAssicurazione is <= 0m or > 1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(frazioneMassimaAssicurazione),
                frazioneMassimaAssicurazione,
                "La frazione massima dell'assicurazione deve essere maggiore di zero e non superiore a uno.");
        }

        if (moltiplicatoreProfittoAssicurazione <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatoreProfittoAssicurazione));
        }

        RegoleRound = regoleRound;
        AssicurazioneConsentita = assicurazioneConsentita;
        FrazioneMassimaAssicurazione = frazioneMassimaAssicurazione;
        MoltiplicatoreProfittoAssicurazione = moltiplicatoreProfittoAssicurazione;
        PaytablePerfectPairs = paytablePerfectPairs;
        PaytableVentunoPiuTre = paytableVentunoPiuTre;
    }

    public RegoleRoundBlackjack RegoleRound { get; }

    public bool AssicurazioneConsentita { get; }

    public decimal FrazioneMassimaAssicurazione { get; }

    public decimal MoltiplicatoreProfittoAssicurazione { get; }

    public PaytablePerfectPairsBlackjack? PaytablePerfectPairs { get; }

    public PaytableVentunoPiuTreBlackjack? PaytableVentunoPiuTre { get; }

    public bool PerfectPairsConsentito => PaytablePerfectPairs is not null;

    public bool VentunoPiuTreConsentito => PaytableVentunoPiuTre is not null;

    public static RegoleCasinoBlackjack DidatticheStandard(RegoleRoundBlackjack? regoleRound = null) =>
        new(
            regoleRound ?? RegoleRoundBlackjack.DidatticheS17ConResa(),
            assicurazioneConsentita: true,
            paytablePerfectPairs: PaytablePerfectPairsBlackjack.DidatticaStandard(),
            paytableVentunoPiuTre: PaytableVentunoPiuTreBlackjack.DidatticaStandard());
}
