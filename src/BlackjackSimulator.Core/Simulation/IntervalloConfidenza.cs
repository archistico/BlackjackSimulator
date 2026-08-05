namespace BlackjackSimulator.Core.Simulation;

public sealed record IntervalloConfidenza(
    double Livello,
    double LimiteInferiore,
    double LimiteSuperiore);
