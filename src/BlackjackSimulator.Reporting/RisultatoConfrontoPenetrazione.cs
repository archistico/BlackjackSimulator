using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public sealed record RisultatoConfrontoPenetrazione(
    double Penetrazione,
    RisultatoSessioneBlackjack Risultato);
