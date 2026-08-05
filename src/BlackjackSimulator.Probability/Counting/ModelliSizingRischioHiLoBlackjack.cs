using System.Collections.ObjectModel;

namespace BlackjackSimulator.Probability.Counting;

public enum CriterioVincoloRischioSizingHiLoBlackjack
{
    MonteCarloNominale = 0,
    MonteCarloLimiteSuperiore95 = 1,
    BrownianoOrizzonte = 2
}

public sealed class RichiestaSizingRischioHiLoBlackjack
{
    public RichiestaSizingRischioHiLoBlackjack(
        double bankrollIniziale,
        double sogliaRovina,
        int numeroOsservazioni,
        int numeroSimulazioni,
        int seed,
        double probabilitaRovinaMassima,
        IReadOnlyList<double> moltiplicatoriSpread,
        CriterioVincoloRischioSizingHiLoBlackjack criterio =
            CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloLimiteSuperiore95)
    {
        if (!double.IsFinite(bankrollIniziale) || bankrollIniziale <= 0d)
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

        if (!double.IsFinite(probabilitaRovinaMassima) ||
            probabilitaRovinaMassima < 0d || probabilitaRovinaMassima > 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(probabilitaRovinaMassima));
        }

        ArgumentNullException.ThrowIfNull(moltiplicatoriSpread);
        if (moltiplicatoriSpread.Count == 0)
        {
            throw new ArgumentException("E richiesto almeno un moltiplicatore dello spread.", nameof(moltiplicatoriSpread));
        }

        if (!Enum.IsDefined(criterio))
        {
            throw new ArgumentOutOfRangeException(nameof(criterio));
        }

        double[] copia = moltiplicatoriSpread.ToArray();
        if (copia.Any(valore => !double.IsFinite(valore) || valore < 0d))
        {
            throw new ArgumentOutOfRangeException(
                nameof(moltiplicatoriSpread),
                "I moltiplicatori devono essere finiti e non negativi.");
        }

        if (copia.Distinct().Count() != copia.Length)
        {
            throw new ArgumentException("I moltiplicatori devono essere univoci.", nameof(moltiplicatoriSpread));
        }

        Array.Sort(copia);
        BankrollIniziale = bankrollIniziale;
        SogliaRovina = sogliaRovina;
        NumeroOsservazioni = numeroOsservazioni;
        NumeroSimulazioni = numeroSimulazioni;
        Seed = seed;
        ProbabilitaRovinaMassima = probabilitaRovinaMassima;
        MoltiplicatoriSpread = new ReadOnlyCollection<double>(copia);
        Criterio = criterio;
    }

    public double BankrollIniziale { get; }

    public double SogliaRovina { get; }

    public double CapitaleARischio => BankrollIniziale - SogliaRovina;

    public int NumeroOsservazioni { get; }

    public int NumeroSimulazioni { get; }

    public int Seed { get; }

    public double ProbabilitaRovinaMassima { get; }

    public IReadOnlyList<double> MoltiplicatoriSpread { get; }

    public CriterioVincoloRischioSizingHiLoBlackjack Criterio { get; }
}

public sealed record RisultatoCandidatoSizingRischioHiLoBlackjack(
    double MoltiplicatoreSpread,
    RisultatoVarianzaSpreadHiLoBlackjack SpreadScalato,
    RisultatoRischioBankrollHiLoBlackjack AnalisiRischio,
    double MetricaRischioUsata,
    double MargineRispettoAlVincolo,
    bool RispettaVincolo,
    double ProfittoAttesoOrizzonte,
    double EsposizioneMediaPerOsservazione,
    double EsposizioneMediaSuBankroll);

public sealed class RisultatoSizingRischioHiLoBlackjack
{
    internal RisultatoSizingRischioHiLoBlackjack(
        RisultatoVarianzaSpreadHiLoBlackjack spreadBase,
        RichiestaSizingRischioHiLoBlackjack richiesta,
        IReadOnlyList<RisultatoCandidatoSizingRischioHiLoBlackjack> candidati,
        RisultatoCandidatoSizingRischioHiLoBlackjack? candidatoSelezionato,
        double? moltiplicatoreKellyBrowniano,
        string motivazioneSelezione,
        string ipotesi)
    {
        SpreadBase = spreadBase;
        Richiesta = richiesta;
        Candidati = new ReadOnlyCollection<RisultatoCandidatoSizingRischioHiLoBlackjack>(candidati.ToArray());
        CandidatoSelezionato = candidatoSelezionato;
        MoltiplicatoreKellyBrowniano = moltiplicatoreKellyBrowniano;
        MotivazioneSelezione = motivazioneSelezione;
        Ipotesi = ipotesi;
    }

    public const string VersioneSchema = "blackjack-hilo-risk-constrained-sizing-v1";

    public RisultatoVarianzaSpreadHiLoBlackjack SpreadBase { get; }

    public RichiestaSizingRischioHiLoBlackjack Richiesta { get; }

    public IReadOnlyList<RisultatoCandidatoSizingRischioHiLoBlackjack> Candidati { get; }

    public RisultatoCandidatoSizingRischioHiLoBlackjack? CandidatoSelezionato { get; }

    public double? MoltiplicatoreKellyBrowniano { get; }

    public double? MezzoKellyBrowniano => MoltiplicatoreKellyBrowniano / 2d;

    public double? QuartoKellyBrowniano => MoltiplicatoreKellyBrowniano / 4d;

    public string MotivazioneSelezione { get; }

    public string Ipotesi { get; }

    public RisultatoCandidatoSizingRischioHiLoBlackjack Trova(double moltiplicatore) =>
        Candidati.Single(candidato => candidato.MoltiplicatoreSpread.Equals(moltiplicatore));
}
