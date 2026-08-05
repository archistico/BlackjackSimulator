using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Counting;

/// <summary>
/// Riceve soltanto le carte diventate visibili al giocatore.
/// La carta coperta del banco non deve essere notificata prima della rivelazione.
/// </summary>
public interface IOsservatoreCarteBlackjack
{
    void CartaDiventataVisibile(Carta carta);
}
