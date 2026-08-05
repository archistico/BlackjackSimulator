using System.Globalization;

namespace BlackjackSimulator.Core.Simulation;

/// <summary>
/// Spread didattico Hi-Lo: 1 unita fino a TC +1, poi 2/4/6/8 unita.
/// Il massimo e configurabile e limita sempre la puntata.
/// </summary>
public sealed class StrategiaPuntataSpreadHiLoBlackjack : IStrategiaPuntataBlackjack
{
    public StrategiaPuntataSpreadHiLoBlackjack(decimal unitaBase, int unitaMassime = 8)
    {
        if (unitaBase <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unitaBase));
        }

        if (unitaMassime is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(unitaMassime));
        }

        UnitaBase = unitaBase;
        UnitaMassime = unitaMassime;
    }

    public decimal UnitaBase { get; }

    public int UnitaMassime { get; }

    public string Nome =>
        $"Hi-Lo 1-{UnitaMassime} (unita {UnitaBase.ToString("0.##", CultureInfo.InvariantCulture)})";

    public decimal DeterminaPuntata(ContestoPuntataBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        int trueCount = contesto.ConteggioHiLo?.TrueCountIntero ?? 0;
        int unita = CalcolaUnita(trueCount);
        return checked(UnitaBase * unita);
    }

    public int CalcolaUnita(int trueCount)
    {
        int unitaRichieste = trueCount switch
        {
            <= 1 => 1,
            2 => 2,
            3 => 4,
            4 => 6,
            _ => 8
        };

        return Math.Min(UnitaMassime, unitaRichieste);
    }
}
