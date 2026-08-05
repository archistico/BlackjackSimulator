using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Coaching.Ev;

/// <summary>
/// Registra esclusivamente le carte divenute visibili dopo l'ultimo mescolamento.
/// Non legge il sabot e non puo conoscere la carta coperta prima della rivelazione.
/// </summary>
public sealed class RegistroCarteVisibiliBlackjack : IOsservatoreCarteBlackjack
{
    private readonly List<Carta> _carte = [];

    public int Conteggio => _carte.Count;

    public void CartaDiventataVisibile(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);
        if (carta.IsJolly)
        {
            throw new ArgumentException("Il Blackjack standard non ammette jolly.", nameof(carta));
        }

        _carte.Add(carta);
    }

    public IReadOnlyList<Carta> CreaSnapshot() => Array.AsReadOnly(_carte.ToArray());

    public void Reset() => _carte.Clear();
}

/// <summary>Propaga la stessa carta visibile a piu osservatori senza esporre altre informazioni.</summary>
public sealed class OsservatoreCarteCompositoBlackjack : IOsservatoreCarteBlackjack
{
    private readonly IOsservatoreCarteBlackjack[] _osservatori;

    public OsservatoreCarteCompositoBlackjack(params IOsservatoreCarteBlackjack[] osservatori)
    {
        ArgumentNullException.ThrowIfNull(osservatori);
        if (osservatori.Length == 0)
        {
            throw new ArgumentException("E richiesto almeno un osservatore.", nameof(osservatori));
        }

        if (osservatori.Any(osservatore => osservatore is null))
        {
            throw new ArgumentException("Gli osservatori non possono contenere elementi null.", nameof(osservatori));
        }

        _osservatori = (IOsservatoreCarteBlackjack[])osservatori.Clone();
    }

    public void CartaDiventataVisibile(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);
        foreach (IOsservatoreCarteBlackjack osservatore in _osservatori)
        {
            osservatore.CartaDiventataVisibile(carta);
        }
    }
}
