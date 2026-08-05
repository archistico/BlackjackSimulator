using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

public sealed class RichiestaDistribuzioneComposizioniHiLoBlackjack
{
    public RichiestaDistribuzioneComposizioniHiLoBlackjack(
        ComposizioneSabotBlackjack composizioneIniziale,
        int carteRimanenti,
        int runningCount)
    {
        ArgumentNullException.ThrowIfNull(composizioneIniziale);

        if (composizioneIniziale.TotaleCarte <= 0)
        {
            throw new ArgumentException(
                "La composizione iniziale non puo essere vuota.",
                nameof(composizioneIniziale));
        }

        if (carteRimanenti is <= 0 || carteRimanenti > composizioneIniziale.TotaleCarte)
        {
            throw new ArgumentOutOfRangeException(
                nameof(carteRimanenti),
                carteRimanenti,
                "Le carte rimanenti devono essere comprese tra 1 e il totale iniziale.");
        }

        int carteOsservate = composizioneIniziale.TotaleCarte - carteRimanenti;
        if (Math.Abs((long)runningCount) > carteOsservate)
        {
            throw new ArgumentOutOfRangeException(
                nameof(runningCount),
                runningCount,
                "Il valore assoluto del running count non puo superare le carte osservate.");
        }

        ComposizioneIniziale = composizioneIniziale;
        CarteRimanenti = carteRimanenti;
        RunningCount = runningCount;
    }

    public ComposizioneSabotBlackjack ComposizioneIniziale { get; }

    /// <summary>
    /// Carte non ancora osservate. In una partita americana comprende anche
    /// l'eventuale carta coperta del banco, oltre alle carte ancora nel sabot.
    /// </summary>
    public int CarteRimanenti { get; }

    public int RunningCount { get; }

    public int CarteOsservate => ComposizioneIniziale.TotaleCarte - CarteRimanenti;

    public double MazziResiduiStimati => CarteRimanenti / 52d;

    public double TrueCount => RunningCount / Math.Max(0.25d, MazziResiduiStimati);

    public int TrueCountTroncato => checked((int)Math.Truncate(TrueCount));

    public double Penetrazione => CarteOsservate / (double)ComposizioneIniziale.TotaleCarte;

    public static RichiestaDistribuzioneComposizioniHiLoBlackjack CreaStandard(
        int numeroMazzi,
        int carteRimanenti,
        int runningCount) => new(
            ComposizioneSabotBlackjack.CreaStandard(numeroMazzi),
            carteRimanenti,
            runningCount);
}
