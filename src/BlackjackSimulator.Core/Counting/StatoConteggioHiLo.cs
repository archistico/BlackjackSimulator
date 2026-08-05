namespace BlackjackSimulator.Core.Counting;

public sealed record StatoConteggioHiLo
{
    public StatoConteggioHiLo(
        int runningCount,
        double trueCount,
        int trueCountIntero,
        int carteVisibiliConteggiate,
        int carteRimanenti,
        int carteTotali,
        double mazziResiduiStimati,
        double penetrazioneEffettiva)
    {
        if (!double.IsFinite(trueCount))
        {
            throw new ArgumentOutOfRangeException(nameof(trueCount));
        }

        if (carteVisibiliConteggiate < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteVisibiliConteggiate));
        }

        if (carteTotali <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteTotali));
        }

        if (carteRimanenti is < 0 || carteRimanenti > carteTotali)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        if (!double.IsFinite(mazziResiduiStimati) || mazziResiduiStimati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(mazziResiduiStimati));
        }

        if (!double.IsFinite(penetrazioneEffettiva) ||
            penetrazioneEffettiva is < 0d or > 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(penetrazioneEffettiva));
        }

        RunningCount = runningCount;
        TrueCount = trueCount;
        TrueCountIntero = trueCountIntero;
        CarteVisibiliConteggiate = carteVisibiliConteggiate;
        CarteRimanenti = carteRimanenti;
        CarteTotali = carteTotali;
        MazziResiduiStimati = mazziResiduiStimati;
        PenetrazioneEffettiva = penetrazioneEffettiva;
    }

    public int RunningCount { get; }

    public double TrueCount { get; }

    /// <summary>True count troncato verso zero, usato da spread e deviazioni.</summary>
    public int TrueCountIntero { get; }

    public int CarteVisibiliConteggiate { get; }

    public int CarteRimanenti { get; }

    public int CarteTotali { get; }

    public double MazziResiduiStimati { get; }

    public double PenetrazioneEffettiva { get; }
}
