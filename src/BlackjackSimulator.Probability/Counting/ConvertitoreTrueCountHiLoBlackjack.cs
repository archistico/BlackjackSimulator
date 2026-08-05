namespace BlackjackSimulator.Probability.Counting;

public static class ConvertitoreTrueCountHiLoBlackjack
{
    public static int CreaRunningCountRappresentativo(
        int trueCountIntero,
        int carteRimanenti,
        MetodoConversioneTrueCountBlackjack metodo = MetodoConversioneTrueCountBlackjack.TroncamentoVersoZero)
    {
        if (!TryCreaRunningCountRappresentativo(
                trueCountIntero,
                carteRimanenti,
                metodo,
                out int runningCount))
        {
            throw new InvalidOperationException(
                $"Nessun running count intero produce TC {trueCountIntero} con {carteRimanenti} carte residue.");
        }

        return runningCount;
    }

    public static bool TryCreaRunningCountRappresentativo(
        int trueCountIntero,
        int carteRimanenti,
        MetodoConversioneTrueCountBlackjack metodo,
        out int runningCount)
    {
        if (carteRimanenti <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        if (!Enum.IsDefined(metodo))
        {
            throw new ArgumentOutOfRangeException(nameof(metodo));
        }

        double divisore = Math.Max(0.25d, carteRimanenti / 52d);
        int limite = checked((int)Math.Ceiling((Math.Abs((double)trueCountIntero) + 2d) * divisore) + 2);
        int? migliore = null;
        double distanzaMigliore = double.PositiveInfinity;

        for (int candidato = -limite; candidato <= limite; candidato++)
        {
            if (CalcolaTrueCountIntero(candidato, carteRimanenti, metodo) != trueCountIntero)
            {
                continue;
            }

            double distanza = Math.Abs(CalcolaTrueCountEffettivo(candidato, carteRimanenti) - trueCountIntero);
            if (distanza < distanzaMigliore ||
                (Math.Abs(distanza - distanzaMigliore) <= 1e-12 &&
                 Math.Abs(candidato) < Math.Abs(migliore ?? int.MaxValue)))
            {
                migliore = candidato;
                distanzaMigliore = distanza;
            }
        }

        runningCount = migliore ?? 0;
        return migliore is not null;
    }

    public static double CalcolaTrueCountEffettivo(int runningCount, int carteRimanenti)
    {
        if (carteRimanenti <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        double divisore = Math.Max(0.25d, carteRimanenti / 52d);
        return runningCount / divisore;
    }

    public static int CalcolaTrueCountIntero(
        int runningCount,
        int carteRimanenti,
        MetodoConversioneTrueCountBlackjack metodo = MetodoConversioneTrueCountBlackjack.TroncamentoVersoZero)
    {
        if (!Enum.IsDefined(metodo))
        {
            throw new ArgumentOutOfRangeException(nameof(metodo));
        }

        return checked((int)Math.Truncate(CalcolaTrueCountEffettivo(runningCount, carteRimanenti)));
    }
}
