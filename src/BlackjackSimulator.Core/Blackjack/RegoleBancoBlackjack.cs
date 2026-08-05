namespace BlackjackSimulator.Core.Blackjack;

public sealed record RegoleBancoBlackjack
{
    public bool PescaSuSoft17 { get; init; }

    public static RegoleBancoBlackjack StaSuSoft17() => new()
    {
        PescaSuSoft17 = false
    };

    public static RegoleBancoBlackjack PescaSuSoft17Attivo() => new()
    {
        PescaSuSoft17 = true
    };
}
