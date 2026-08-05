namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Aggrega rendimenti per unita osservati o calcolati esternamente.
/// Non attribuisce al profilo un significato universale: l'origine resta obbligatoria.
/// </summary>
public sealed class StimatoreVantaggioFasceHiLoBlackjack
{
    public ProfiloVantaggioFasceHiLoBlackjack Calcola(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        IReadOnlyList<CampioneRendimentoConteggioHiLoBlackjack> campioni,
        string origine,
        int minimoCampioniPerFascia = 1)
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

        var stime = new List<StimaVantaggioFasciaHiLoBlackjack>(schemaFasce.Fasce.Count);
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
            double varianzaCampionaria = valori.Length <= 1
                ? 0d
                : valori.Sum(valore => Math.Pow(valore - media, 2d)) / (valori.Length - 1d);
            double deviazione = Math.Sqrt(Math.Max(0d, varianzaCampionaria));
            double erroreStandard = deviazione / Math.Sqrt(valori.Length);
            double margine = 1.959963984540054d * erroreStandard;
            stime.Add(new StimaVantaggioFasciaHiLoBlackjack(
                fascia,
                valori.Length,
                media,
                deviazione,
                erroreStandard,
                media - margine,
                media + margine));
        }

        return new ProfiloVantaggioFasceHiLoBlackjack(schemaFasce, stime, origine);
    }
}
