using System.Collections.ObjectModel;
using System.Numerics;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public sealed record ProbabilitaEsitoPerfectPairsBlackjack(
    EsitoPerfectPairsBlackjack Esito,
    BigInteger Combinazioni,
    double Probabilita,
    double ProfittoNettoPerUnita);

public sealed class RisultatoAnalisiPerfectPairsBlackjack
{
    internal RisultatoAnalisiPerfectPairsBlackjack(
        ComposizionePerfectPairsBlackjack composizione,
        PaytablePerfectPairsBlackjack paytable,
        BigInteger combinazioniTotali,
        IReadOnlyList<ProbabilitaEsitoPerfectPairsBlackjack> esiti,
        double valoreAttesoNettoPerUnita,
        double secondoMomentoProfittoNetto,
        double varianzaProfittoNetto)
    {
        Composizione = composizione;
        Paytable = paytable;
        CombinazioniTotali = combinazioniTotali;
        Esiti = new ReadOnlyCollection<ProbabilitaEsitoPerfectPairsBlackjack>(esiti.ToArray());
        ValoreAttesoNettoPerUnita = valoreAttesoNettoPerUnita;
        SecondoMomentoProfittoNetto = secondoMomentoProfittoNetto;
        VarianzaProfittoNetto = varianzaProfittoNetto;
    }

    public const string VersioneSchema = "blackjack-perfect-pairs-exact-v1";

    public ComposizionePerfectPairsBlackjack Composizione { get; }

    public PaytablePerfectPairsBlackjack Paytable { get; }

    public BigInteger CombinazioniTotali { get; }

    public IReadOnlyList<ProbabilitaEsitoPerfectPairsBlackjack> Esiti { get; }

    public double ProbabilitaVincita => 1d - Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Probabilita;

    public double ValoreAttesoNettoPerUnita { get; }

    public double RitornoAttesoAlGiocatore => 1d + ValoreAttesoNettoPerUnita;

    public double MargineBanco => -ValoreAttesoNettoPerUnita;

    public double SecondoMomentoProfittoNetto { get; }

    public double VarianzaProfittoNetto { get; }

    public double DeviazioneStandardProfittoNetto => Math.Sqrt(VarianzaProfittoNetto);

    public ProbabilitaEsitoPerfectPairsBlackjack Trova(EsitoPerfectPairsBlackjack esito) =>
        Esiti.Single(elemento => elemento.Esito == esito);
}

public sealed class RichiestaMonteCarloPerfectPairsBlackjack
{
    public RichiestaMonteCarloPerfectPairsBlackjack(int numeroSimulazioni, int seed)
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

public sealed record StimaMonteCarloEsitoPerfectPairsBlackjack(
    EsitoPerfectPairsBlackjack Esito,
    int Occorrenze,
    double ProbabilitaStimata,
    double ErroreStandard,
    double IntervalloConfidenza95Inferiore,
    double IntervalloConfidenza95Superiore);

public sealed class RisultatoMonteCarloPerfectPairsBlackjack
{
    internal RisultatoMonteCarloPerfectPairsBlackjack(
        ComposizionePerfectPairsBlackjack composizione,
        PaytablePerfectPairsBlackjack paytable,
        RichiestaMonteCarloPerfectPairsBlackjack richiesta,
        IReadOnlyList<StimaMonteCarloEsitoPerfectPairsBlackjack> esiti,
        double valoreAttesoNettoPerUnita,
        double varianzaCampionariaProfittoNetto,
        double erroreStandardValoreAtteso,
        double intervalloConfidenza95ValoreAttesoInferiore,
        double intervalloConfidenza95ValoreAttesoSuperiore)
    {
        Composizione = composizione;
        Paytable = paytable;
        Richiesta = richiesta;
        Esiti = new ReadOnlyCollection<StimaMonteCarloEsitoPerfectPairsBlackjack>(esiti.ToArray());
        ValoreAttesoNettoPerUnita = valoreAttesoNettoPerUnita;
        VarianzaCampionariaProfittoNetto = varianzaCampionariaProfittoNetto;
        ErroreStandardValoreAtteso = erroreStandardValoreAtteso;
        IntervalloConfidenza95ValoreAttesoInferiore = intervalloConfidenza95ValoreAttesoInferiore;
        IntervalloConfidenza95ValoreAttesoSuperiore = intervalloConfidenza95ValoreAttesoSuperiore;
    }

    public const string VersioneSchema = "blackjack-perfect-pairs-monte-carlo-v1";

    public ComposizionePerfectPairsBlackjack Composizione { get; }

    public PaytablePerfectPairsBlackjack Paytable { get; }

    public RichiestaMonteCarloPerfectPairsBlackjack Richiesta { get; }

    public IReadOnlyList<StimaMonteCarloEsitoPerfectPairsBlackjack> Esiti { get; }

    public double ValoreAttesoNettoPerUnita { get; }

    public double MargineBancoStimato => -ValoreAttesoNettoPerUnita;

    public double VarianzaCampionariaProfittoNetto { get; }

    public double DeviazioneStandardCampionariaProfittoNetto => Math.Sqrt(VarianzaCampionariaProfittoNetto);

    public double ErroreStandardValoreAtteso { get; }

    public double IntervalloConfidenza95ValoreAttesoInferiore { get; }

    public double IntervalloConfidenza95ValoreAttesoSuperiore { get; }

    public StimaMonteCarloEsitoPerfectPairsBlackjack Trova(EsitoPerfectPairsBlackjack esito) =>
        Esiti.Single(elemento => elemento.Esito == esito);
}

public sealed record RisultatoConfrontoPerfectPairsBlackjack(
    RisultatoAnalisiPerfectPairsBlackjack Esatto,
    RisultatoMonteCarloPerfectPairsBlackjack MonteCarlo,
    double ErroreAssolutoValoreAtteso,
    double ErroreAssolutoMassimoProbabilita)
{
    public const string VersioneSchema = "blackjack-perfect-pairs-comparison-v1";
}
