namespace BlackjackSimulator.Core.Casino;

/// <summary>Riceve uno snapshot immutabile dopo la regolazione di ogni round del tavolo.</summary>
public interface IOsservatoreRoundCasinoBlackjack
{
    void Osserva(CampioneRoundCasinoBlackjack campione);
}
