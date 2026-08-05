namespace BlackjackSimulator.Reporting;

internal static class PianificatoreCampionamentoRound
{
    public static HashSet<int> CreaIndici(int numeroRound, int massimoPunti)
    {
        if (numeroRound <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroRound));
        }

        if (massimoPunti <= 0 || (numeroRound > 1 && massimoPunti < 2))
        {
            throw new ArgumentOutOfRangeException(nameof(massimoPunti));
        }

        int numeroCampioni = Math.Min(numeroRound, massimoPunti);
        if (numeroCampioni == 1)
        {
            return [1];
        }

        var indici = new HashSet<int>();
        for (int indice = 0; indice < numeroCampioni; indice++)
        {
            double posizione = 1d + (indice * (numeroRound - 1d) / (numeroCampioni - 1d));
            indici.Add((int)Math.Round(posizione, MidpointRounding.AwayFromZero));
        }

        return indici;
    }
}
