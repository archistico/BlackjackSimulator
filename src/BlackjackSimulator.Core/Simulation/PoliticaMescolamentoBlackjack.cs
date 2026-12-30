using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Simulation;

/// <summary>
/// Decide quando rimescolare tra due round: alla carta di taglio oppure prima,
/// se le carte residue non bastano per la distribuzione iniziale del round successivo.
/// Se il sabot finisce durante il gioco ci pensa <see cref="Sabot"/>, che rimescola gli scarti.
/// </summary>
public static class PoliticaMescolamentoBlackjack
{
    /// <summary>Due carte per ogni postazione e due per il banco.</summary>
    public static int Riserva(int numeroPostazioni)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numeroPostazioni);
        return checked(2 * (numeroPostazioni + 1));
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
        _somma += sabot.PenetrazioneRaggiunta;
        _rimescolamenti++;
        if (!sabot.CartaDiTaglioRaggiunta)
        {
            Anticipati++;
        }
    }
}
