namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Stima i momenti empirici del rendimento per unita nelle fasce di true count.
/// Non assume normalita e non trasforma i campioni in una misura universale del gioco.
/// </summary>
public sealed class StimatoreMomentiRendimentoFasceHiLoBlackjack
{
    public ProfiloMomentiRendimentoFasceHiLoBlackjack Calcola(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        IReadOnlyList<CampioneRendimentoConteggioHiLoBlackjack> campioni,
        string origine,
        int minimoCampioniPerFascia = 2)
    {
        ArgumentNullException.ThrowIfNull(schemaFasce);
        ArgumentNullException.ThrowIfNull(campioni);
        if (campioni.Count == 0)
        {
            throw new ArgumentException("E richiesto almeno un campione.", nameof(campioni));
        }

        if (minimoCampioniPerFascia <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(minimoCampioniPerFascia));
        }

        if (campioni.Any(campione => !double.IsFinite(campione.RendimentoPerUnita)))
        {
            throw new ArgumentException("I rendimenti devono essere finiti.", nameof(campioni));
        }

        var stime = new List<StimaMomentiRendimentoFasciaHiLoBlackjack>(schemaFasce.Fasce.Count);
        foreach (FasciaTrueCountHiLoBlackjack fascia in schemaFasce.Fasce)
        {
            double[] valori = campioni
                .Where(campione => fascia.Contiene(campione.TrueCountIntero))
                .Select(campione => campione.RendimentoPerUnita)
                .ToArray();
            if (valori.Length < minimoCampioniPerFascia)
            {
                throw new InvalidOperationException(
                    $"La fascia {fascia.Id} contiene {valori.Length} campioni, meno del minimo {minimoCampioniPerFascia}.");
            }

            double media = valori.Average();
            double secondoMomento = valori.Average(valore => valore * valore);
            double varianza = Math.Max(0d, secondoMomento - (media * media));
            stime.Add(new StimaMomentiRendimentoFasciaHiLoBlackjack(
                fascia,
                valori.Length,
                media,
                secondoMomento,
                varianza,
                Math.Sqrt(varianza),
                valori.Min(),
                valori.Max()));
        }

        return new ProfiloMomentiRendimentoFasceHiLoBlackjack(schemaFasce, stime, origine);
    }
}
