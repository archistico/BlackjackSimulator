using System.Collections.ObjectModel;

namespace BlackjackSimulator.Probability.Counting;

public sealed record RichiestaAnalisiRischioBankrollHiLoBlackjack
{
    public RichiestaAnalisiRischioBankrollHiLoBlackjack(
        double bankrollIniziale,
        int numeroOsservazioni,
        int numeroSimulazioni,
        int seed,
        double sogliaRovina = 0d)
    {
        if (!double.IsFinite(bankrollIniziale))
        {
            throw new ArgumentOutOfRangeException(nameof(bankrollIniziale));
        }

        if (!double.IsFinite(sogliaRovina) || sogliaRovina >= bankrollIniziale)
        {
            throw new ArgumentOutOfRangeException(nameof(sogliaRovina));
        }

        if (numeroOsservazioni <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroOsservazioni));
        }

        if (numeroSimulazioni <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroSimulazioni));
        }

        BankrollIniziale = bankrollIniziale;
        SogliaRovina = sogliaRovina;
        NumeroOsservazioni = numeroOsservazioni;
        NumeroSimulazioni = numeroSimulazioni;
        Seed = seed;
    }

    public double BankrollIniziale { get; }

    public double SogliaRovina { get; }

    public int NumeroOsservazioni { get; }

    public int NumeroSimulazioni { get; }

    public int Seed { get; }
}

public sealed record RisultatoRischioBankrollHiLoBlackjack(
    string NomeSpread,
    RichiestaAnalisiRischioBankrollHiLoBlackjack Richiesta,
    double ProbabilitaRovinaMonteCarlo,
    double ErroreStandardProbabilitaRovina,
    double Intervallo95ProbabilitaRovinaInferiore,
    double Intervallo95ProbabilitaRovinaSuperiore,
    double ProbabilitaRovinaBrownianaOrizzonte,
    double ProbabilitaRovinaBrownianaAsintotica,
    double ProbabilitaChiusuraInProfitto,
    double BankrollFinaleMedio,
    double BankrollFinaleMediano,
    double DrawdownMassimoMedio,
    double DrawdownMassimoMediano,
    double DrawdownMassimoPercentile95,
    double? TempoMedioRovina,
    string Ipotesi)
{
    public const string VersioneSchema = "blackjack-hilo-bankroll-risk-v1";
}

public sealed class RisultatoConfrontoRischioBankrollHiLoBlackjack
{
    internal RisultatoConfrontoRischioBankrollHiLoBlackjack(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        IReadOnlyList<RisultatoRischioBankrollHiLoBlackjack> scenari)
    {
        Spread = spread;
        Scenari = new ReadOnlyCollection<RisultatoRischioBankrollHiLoBlackjack>(scenari.ToArray());
    }

    public const string VersioneSchema = "blackjack-hilo-bankroll-risk-comparison-v1";

    public RisultatoVarianzaSpreadHiLoBlackjack Spread { get; }

    public IReadOnlyList<RisultatoRischioBankrollHiLoBlackjack> Scenari { get; }

    public RisultatoRischioBankrollHiLoBlackjack Trova(double bankrollIniziale) =>
        Scenari.Single(scenario => scenario.Richiesta.BankrollIniziale.Equals(bankrollIniziale));
}
