namespace BlackjackSimulator.Probability.Dealer;

public sealed class RisultatoCalcoloDistribuzioneBancoBlackjack
{
    internal RisultatoCalcoloDistribuzioneBancoBlackjack(
        DistribuzioneEsitiBancoBlackjack distribuzione,
        int statiMemorizzati,
        long cacheHit,
        int ramiCartaCoperta)
    {
        ArgumentNullException.ThrowIfNull(distribuzione);

        if (statiMemorizzati < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(statiMemorizzati));
        }

        if (cacheHit < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cacheHit));
        }

        if (ramiCartaCoperta < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ramiCartaCoperta));
        }

        Distribuzione = distribuzione;
        StatiMemorizzati = statiMemorizzati;
        CacheHit = cacheHit;
        RamiCartaCoperta = ramiCartaCoperta;
    }

    public DistribuzioneEsitiBancoBlackjack Distribuzione { get; }

    public int StatiMemorizzati { get; }

    public long CacheHit { get; }

    public int RamiCartaCoperta { get; }

    public bool Normalizzato =>
        Math.Abs(Distribuzione.Totale - 1.0) <=
        CalcolatoreDistribuzioneBancoBlackjack.TolleranzaNormalizzazione;
}
