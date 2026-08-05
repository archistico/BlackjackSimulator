using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Simulation;

/// <summary>
/// Snapshot didattico prodotto al termine di un round Monte Carlo.
/// Tutti i valori cumulativi includono il round indicato da <see cref="IndiceRound"/>.
/// </summary>
public sealed record CampioneRoundBlackjack(
    int IndiceRound,
    decimal PuntataRound,
    decimal ProfittoRound,
    decimal TotalePuntatoCumulativo,
    decimal RestituzioneCumulativa,
    decimal ProfittoCumulativo,
    double RtpCumulativo,
    double MargineBancoCumulativo,
    double MediaProfittoPerRound,
    double ErroreStandardProfittoPerRound,
    IntervalloConfidenza IntervalloConfidenzaMedia,
    StatoConteggioHiLo ConteggioAllaPuntata,
    int CarteRimanenti);
