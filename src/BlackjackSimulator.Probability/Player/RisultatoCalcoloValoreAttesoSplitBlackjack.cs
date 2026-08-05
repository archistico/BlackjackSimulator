namespace BlackjackSimulator.Probability.Player;

public sealed record RisultatoCalcoloValoreAttesoSplitBlackjack(
    double ValoreAttesoSplit,
    int StatiMemorizzati,
    long CacheHit,
    int DistribuzioniBancoCalcolate,
    long StatiBancoMemorizzatiTotali,
    long CacheHitBancoTotali);
