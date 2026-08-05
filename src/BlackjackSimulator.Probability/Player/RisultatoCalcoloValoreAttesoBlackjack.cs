namespace BlackjackSimulator.Probability.Player;

using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Blackjack;

public sealed class RisultatoCalcoloValoreAttesoBlackjack
{
    internal RisultatoCalcoloValoreAttesoBlackjack(
        IDictionary<AzioneGiocatoreBlackjack, double> valoriAttesi,
        IReadOnlyList<AzioneGiocatoreBlackjack> azioniOttimali,
        int statiContinuazioneMemorizzati,
        long cacheHitContinuazione,
        int distribuzioniBancoCalcolate,
        long statiBancoMemorizzatiTotali,
        long cacheHitBancoTotali)
    {
        ArgumentNullException.ThrowIfNull(valoriAttesi);
        ArgumentNullException.ThrowIfNull(azioniOttimali);

        if (valoriAttesi.Count == 0)
        {
            throw new ArgumentException("Deve essere disponibile almeno un'azione.", nameof(valoriAttesi));
        }

        if (azioniOttimali.Count == 0)
        {
            throw new ArgumentException("Deve essere presente almeno un'azione ottimale.", nameof(azioniOttimali));
        }

        var copiaValori = new Dictionary<AzioneGiocatoreBlackjack, double>(valoriAttesi);
        ValoriAttesi = new ReadOnlyDictionary<AzioneGiocatoreBlackjack, double>(copiaValori);
        AzioniOttimali = Array.AsReadOnly(azioniOttimali.ToArray());
        AzioneMigliore = AzioniOttimali[0];
        ValoreAttesoMigliore = ValoriAttesi[AzioneMigliore];
        StatiContinuazioneMemorizzati = statiContinuazioneMemorizzati;
        CacheHitContinuazione = cacheHitContinuazione;
        DistribuzioniBancoCalcolate = distribuzioniBancoCalcolate;
        StatiBancoMemorizzatiTotali = statiBancoMemorizzatiTotali;
        CacheHitBancoTotali = cacheHitBancoTotali;
    }

    /// <summary>Valori netti per unita di puntata originaria. Lo Split non e incluso in M12.2.</summary>
    public IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> ValoriAttesi { get; }

    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniOttimali { get; }

    /// <summary>Primo elemento secondo la politica deterministica di spareggio documentata.</summary>
    public AzioneGiocatoreBlackjack AzioneMigliore { get; }

    public double ValoreAttesoMigliore { get; }

    public double EvStand => ValoriAttesi[AzioneGiocatoreBlackjack.Stand];

    public double? EvHit => LeggiOpzionale(AzioneGiocatoreBlackjack.Hit);

    public double? EvDoubleDown => LeggiOpzionale(AzioneGiocatoreBlackjack.DoubleDown);

    public double? EvResa => LeggiOpzionale(AzioneGiocatoreBlackjack.Surrender);

    public int StatiContinuazioneMemorizzati { get; }

    public long CacheHitContinuazione { get; }

    public int DistribuzioniBancoCalcolate { get; }

    public long StatiBancoMemorizzatiTotali { get; }

    public long CacheHitBancoTotali { get; }

    public bool Contiene(AzioneGiocatoreBlackjack azione) => ValoriAttesi.ContainsKey(azione);

    private double? LeggiOpzionale(AzioneGiocatoreBlackjack azione) =>
        ValoriAttesi.TryGetValue(azione, out double valore)
            ? valore
            : null;
}
