using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Core.Casino;

public sealed record CampioneRoundCasinoBlackjack(
    int IndiceRound,
    decimal TotalePuntatoRound,
    decimal ProfittoCasinoRound,
    decimal TotalePuntatoCumulativo,
    decimal ProfittoCasinoCumulativo,
    double MargineCasinoCumulativo,
    double MediaProfittoCasinoPerRound,
    double ErroreStandardProfittoCasinoPerRound,
    IntervalloConfidenza IntervalloConfidenzaMedia,
    StatoConteggioHiLo ConteggioAllaPuntata,
    int CarteRimanenti);
