namespace BlackjackSimulator.Core.Casino;

public sealed record PuntateAggiuntiveBlackjack
{
    public static PuntateAggiuntiveBlackjack Nessuna { get; } = new();

    public PuntateAggiuntiveBlackjack(
        decimal perfectPairs = 0m,
        decimal ventunoPiuTre = 0m)
    {
        if (perfectPairs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(perfectPairs));
        }

        if (ventunoPiuTre < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(ventunoPiuTre));
        }

        PerfectPairs = perfectPairs;
        VentunoPiuTre = ventunoPiuTre;
    }

    public decimal PerfectPairs { get; }

    public decimal VentunoPiuTre { get; }

    public decimal Totale => checked(PerfectPairs + VentunoPiuTre);
}
