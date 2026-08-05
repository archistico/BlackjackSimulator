using System.Globalization;

namespace BlackjackSimulator.Core.Simulation;

public sealed class StrategiaPuntataFissaBlackjack : IStrategiaPuntataBlackjack
{
    public StrategiaPuntataFissaBlackjack(decimal puntata)
    {
        if (puntata <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(puntata),
                puntata,
                "La puntata deve essere positiva.");
        }

        Puntata = puntata;
    }

    public decimal Puntata { get; }

    public string Nome => $"Fissa {Puntata.ToString("0.##", CultureInfo.InvariantCulture)}";

    public decimal DeterminaPuntata(ContestoPuntataBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return Puntata;
    }
}
