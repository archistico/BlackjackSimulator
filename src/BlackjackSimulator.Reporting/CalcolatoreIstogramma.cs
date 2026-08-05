namespace BlackjackSimulator.Reporting;

public static class CalcolatoreIstogramma
{
    public static IReadOnlyList<IntervalloIstogramma> Calcola(
        IEnumerable<double> valori,
        int? numeroIntervalli = null)
    {
        ArgumentNullException.ThrowIfNull(valori);
        double[] campioni = valori.ToArray();
        if (campioni.Length == 0)
        {
            throw new ArgumentException("Servono almeno un valore.", nameof(valori));
        }

        if (campioni.Any(valore => !double.IsFinite(valore)))
        {
            throw new ArgumentException("I valori dell'istogramma devono essere finiti.", nameof(valori));
        }

        int intervalli = numeroIntervalli ?? Math.Clamp((int)Math.Ceiling(Math.Sqrt(campioni.Length)), 5, 30);
        if (intervalli <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroIntervalli));
        }

        double minimo = campioni.Min();
        double massimo = campioni.Max();
        if (minimo == massimo)
        {
            double semiAmpiezza = Math.Max(0.5d, Math.Abs(minimo) * 0.05d);
            return Array.AsReadOnly(new[]
            {
                new IntervalloIstogramma(minimo - semiAmpiezza, massimo + semiAmpiezza, campioni.Length)
            });
        }

        double ampiezza = (massimo - minimo) / intervalli;
        int[] frequenze = new int[intervalli];
        foreach (double valore in campioni)
        {
            int indice = valore == massimo
                ? intervalli - 1
                : Math.Min(intervalli - 1, (int)((valore - minimo) / ampiezza));
            frequenze[indice]++;
        }

        var risultato = new IntervalloIstogramma[intervalli];
        for (int indice = 0; indice < intervalli; indice++)
        {
            risultato[indice] = new IntervalloIstogramma(
                minimo + (indice * ampiezza),
                minimo + ((indice + 1) * ampiezza),
                frequenze[indice]);
        }

        return Array.AsReadOnly(risultato);
    }
}
