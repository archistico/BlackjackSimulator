using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Simulation;

/// <summary>
/// Decide quando rimescolare tra due round: alla carta di taglio oppure prima,
/// se le carte residue non coprono la riserva di sicurezza del round successivo.
/// </summary>
public static class PoliticaMescolamentoBlackjack
{
    public static int RiservaPartitaSingola(RegoleRoundBlackjack regole)
    {
        ArgumentNullException.ThrowIfNull(regole);
        return checked(24 + (2 * (regole.NumeroMassimoManiDopoSplit - 1)));
    }

    public static int RiservaTavolo(RegoleRoundBlackjack regole, int numeroPostazioni)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numeroPostazioni);
        return checked(2 + (numeroPostazioni * RiservaPartitaSingola(regole)));
    }

    public static bool DeveMescolare(Sabot sabot, int riserva)
    {
        ArgumentNullException.ThrowIfNull(sabot);
        return sabot.CartaDiTaglioRaggiunta || sabot.CarteRimanenti < Math.Min(sabot.CarteTotali, riserva);
    }
}

/// <summary>Accumula la penetrazione raggiunta dal sabot a ogni rimescolamento.</summary>
internal sealed class AccumulatorePenetrazione
{
    private double _somma;
    private int _rimescolamenti;

    public int Anticipati { get; private set; }

    public double? Media => _rimescolamenti == 0 ? null : _somma / _rimescolamenti;

    /// <summary>Da chiamare prima di mescolare, quando il sabot e ancora consumato.</summary>
    public void Registra(Sabot sabot)
    {
        _somma += sabot.CarteDistribuite / (double)sabot.CarteTotali;
        _rimescolamenti++;
        if (!sabot.CartaDiTaglioRaggiunta)
        {
            Anticipati++;
        }
    }
}
