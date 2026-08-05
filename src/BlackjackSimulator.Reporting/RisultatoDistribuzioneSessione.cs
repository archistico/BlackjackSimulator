namespace BlackjackSimulator.Reporting;

public sealed record RisultatoDistribuzioneSessione(
    int NumeroSessione,
    int Seed,
    decimal ProfittoGiocatore,
    double Rtp,
    double MargineBanco,
    double MediaProfittoPerRound);
