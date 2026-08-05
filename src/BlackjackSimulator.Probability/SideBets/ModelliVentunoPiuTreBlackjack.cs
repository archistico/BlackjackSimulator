using System.Collections.ObjectModel;
using System.Numerics;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public sealed record ProbabilitaEsitoVentunoPiuTreBlackjack(
    EsitoVentunoPiuTreBlackjack Esito,
    BigInteger Combinazioni,
    double Probabilita,
    double ProfittoNettoPerUnita);

public sealed class RisultatoAnalisiVentunoPiuTreBlackjack
{
    internal RisultatoAnalisiVentunoPiuTreBlackjack(
        ComposizioneVentunoPiuTreBlackjack composizione,
        PaytableVentunoPiuTreBlackjack paytable,
        BigInteger combinazioniTotali,
        IReadOnlyList<ProbabilitaEsitoVentunoPiuTreBlackjack> esiti,
        double valoreAttesoNettoPerUnita,
        double secondoMomentoProfittoNetto,
        double varianzaProfittoNetto)
    {
        Composizione = composizione;
        Paytable = paytable;
        CombinazioniTotali = combinazioniTotali;
        Esiti = new ReadOnlyCollection<ProbabilitaEsitoVentunoPiuTreBlackjack>(esiti.ToArray());
        ValoreAttesoNettoPerUnita = valoreAttesoNettoPerUnita;
        SecondoMomentoProfittoNetto = secondoMomentoProfittoNetto;
        VarianzaProfittoNetto = varianzaProfittoNetto;
    }

    public const string VersioneSchema = "blackjack-21-plus-3-exact-v1";

    public ComposizioneVentunoPiuTreBlackjack Composizione { get; }

    public PaytableVentunoPiuTreBlackjack Paytable { get; }

    public BigInteger CombinazioniTotali { get; }

    public IReadOnlyList<ProbabilitaEsitoVentunoPiuTreBlackjack> Esiti { get; }

    public double ProbabilitaVincita => 1d - Trova(EsitoVentunoPiuTreBlackjack.NessunaCombinazione).Probabilita;

    public double ValoreAttesoNettoPerUnita { get; }

    public double RitornoAttesoAlGiocatore => 1d + ValoreAttesoNettoPerUnita;

    public double MargineBanco => -ValoreAttesoNettoPerUnita;

    public double SecondoMomentoProfittoNetto { get; }

    public double VarianzaProfittoNetto { get; }

    public double DeviazioneStandardProfittoNetto => Math.Sqrt(VarianzaProfittoNetto);

    public ProbabilitaEsitoVentunoPiuTreBlackjack Trova(EsitoVentunoPiuTreBlackjack esito) =>
        Esiti.Single(elemento => elemento.Esito == esito);
}

public sealed class RichiestaMonteCarloVentunoPiuTreBlackjack
{
    public RichiestaMonteCarloVentunoPiuTreBlackjack(int numeroSimulazioni, int seed)
    {
        if (numeroSimulazioni <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroSimulazioni));
        }

        NumeroSimulazioni = numeroSimulazioni;
        Seed = seed;
    }

    public int NumeroSimulazioni { get; }

    public int Seed { get; }
}

public sealed record StimaMonteCarloEsitoVentunoPiuTreBlackjack(
    EsitoVentunoPiuTreBlackjack Esito,
    int Occorrenze,
    double ProbabilitaStimata,
    double ErroreStandard,
    double IntervalloConfidenza95Inferiore,
    double IntervalloConfidenza95Superiore);

public sealed class RisultatoMonteCarloVentunoPiuTreBlackjack
{
    internal RisultatoMonteCarloVentunoPiuTreBlackjack(
        ComposizioneVentunoPiuTreBlackjack composizione,
        PaytableVentunoPiuTreBlackjack paytable,
        RichiestaMonteCarloVentunoPiuTreBlackjack richiesta,
        IReadOnlyList<StimaMonteCarloEsitoVentunoPiuTreBlackjack> esiti,
        double valoreAttesoNettoPerUnita,
        double varianzaCampionariaProfittoNetto,
        double erroreStandardValoreAtteso,
        double intervalloConfidenza95ValoreAttesoInferiore,
        double intervalloConfidenza95ValoreAttesoSuperiore)
    {
        Composizione = composizione;
        Paytable = paytable;
        Richiesta = richiesta;
        Esiti = new ReadOnlyCollection<StimaMonteCarloEsitoVentunoPiuTreBlackjack>(esiti.ToArray());
        ValoreAttesoNettoPerUnita = valoreAttesoNettoPerUnita;
        VarianzaCampionariaProfittoNetto = varianzaCampionariaProfittoNetto;
        ErroreStandardValoreAtteso = erroreStandardValoreAtteso;
        IntervalloConfidenza95ValoreAttesoInferiore = intervalloConfidenza95ValoreAttesoInferiore;
        IntervalloConfidenza95ValoreAttesoSuperiore = intervalloConfidenza95ValoreAttesoSuperiore;
    }

    public const string VersioneSchema = "blackjack-21-plus-3-monte-carlo-v1";

    public ComposizioneVentunoPiuTreBlackjack Composizione { get; }

    public PaytableVentunoPiuTreBlackjack Paytable { get; }

    public RichiestaMonteCarloVentunoPiuTreBlackjack Richiesta { get; }

    public IReadOnlyList<StimaMonteCarloEsitoVentunoPiuTreBlackjack> Esiti { get; }

    public double ValoreAttesoNettoPerUnita { get; }

    public double VarianzaCampionariaProfittoNetto { get; }

    public double ErroreStandardValoreAtteso { get; }

    public double IntervalloConfidenza95ValoreAttesoInferiore { get; }

    public double IntervalloConfidenza95ValoreAttesoSuperiore { get; }

    public StimaMonteCarloEsitoVentunoPiuTreBlackjack Trova(EsitoVentunoPiuTreBlackjack esito) =>
        Esiti.Single(elemento => elemento.Esito == esito);
}

public sealed record RisultatoConfrontoVentunoPiuTreBlackjack(
    RisultatoAnalisiVentunoPiuTreBlackjack Esatto,
    RisultatoMonteCarloVentunoPiuTreBlackjack MonteCarlo,
    double ErroreAssolutoValoreAtteso,
    double ErroreAssolutoMassimoProbabilita)
{
    public const string VersioneSchema = "blackjack-21-plus-3-comparison-v1";
}
