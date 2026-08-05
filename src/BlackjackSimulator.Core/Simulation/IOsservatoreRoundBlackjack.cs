namespace BlackjackSimulator.Core.Simulation;

/// <summary>
/// Riceve un campione immutabile dopo la regolazione di ogni round simulato.
/// Non puo modificare le regole, il sabot o il risultato del motore.
/// </summary>
public interface IOsservatoreRoundBlackjack
{
    void Osserva(CampioneRoundBlackjack campione);
}
