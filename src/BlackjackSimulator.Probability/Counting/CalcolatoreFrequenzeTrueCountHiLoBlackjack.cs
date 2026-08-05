using System.Numerics;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Calcola la distribuzione teorica del true count a profondita selezionate.
/// I pesi delle profondita sono uniformi per default oppure forniti dal chiamante.
/// </summary>
public sealed class CalcolatoreFrequenzeTrueCountHiLoBlackjack
{
    public RisultatoFrequenzeTrueCountHiLoBlackjack Calcola(
        RichiestaFrequenzeTrueCountHiLoBlackjack richiesta,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        int basse = richiesta.ComposizioneIniziale.Due +
            richiesta.ComposizioneIniziale.Tre +
            richiesta.ComposizioneIniziale.Quattro +
            richiesta.ComposizioneIniziale.Cinque +
            richiesta.ComposizioneIniziale.Sei;
        int neutre = richiesta.ComposizioneIniziale.Sette +
            richiesta.ComposizioneIniziale.Otto +
            richiesta.ComposizioneIniziale.Nove;
        int alte = richiesta.ComposizioneIniziale.Assi +
            richiesta.ComposizioneIniziale.CarteValoreDieci;
        int totale = richiesta.ComposizioneIniziale.TotaleCarte;

        IReadOnlyDictionary<int, double> pesi = CreaPesiProfondita(richiesta);
        var cacheCombinazioni = new Dictionary<(int N, int K), BigInteger>();
        var profondita = new List<DistribuzioneTrueCountAllaProfonditaBlackjack>(pesi.Count);
        var aggregate = new Dictionary<int, double>();

        foreach ((int osservate, double pesoProfondita) in pesi.OrderBy(coppia => coppia.Key))
        {
            cancellationToken.ThrowIfCancellationRequested();
            int rimanenti = totale - osservate;
            BigInteger denominatore = CoefficienteBinomiale(totale, osservate, cacheCombinazioni);
            var pesiTrueCount = new Dictionary<int, BigInteger>();

            for (int basseOsservate = 0; basseOsservate <= Math.Min(basse, osservate); basseOsservate++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int massimoAlte = Math.Min(alte, osservate - basseOsservate);
                for (int alteOsservate = 0; alteOsservate <= massimoAlte; alteOsservate++)
                {
                    int neutreOsservate = osservate - basseOsservate - alteOsservate;
                    if (neutreOsservate < 0 || neutreOsservate > neutre)
                    {
                        continue;
                    }

                    BigInteger peso = CoefficienteBinomiale(basse, basseOsservate, cacheCombinazioni) *
                        CoefficienteBinomiale(neutre, neutreOsservate, cacheCombinazioni) *
                        CoefficienteBinomiale(alte, alteOsservate, cacheCombinazioni);
                    if (peso <= BigInteger.Zero)
                    {
                        continue;
                    }

                    int runningCount = basseOsservate - alteOsservate;
                    int trueCount = ConvertitoreTrueCountHiLoBlackjack.CalcolaTrueCountIntero(
                        runningCount,
                        rimanenti,
                        richiesta.MetodoConversione);
                    pesiTrueCount[trueCount] = pesiTrueCount.GetValueOrDefault(trueCount) + peso;
                }
            }

            var frequenzeProfondita = pesiTrueCount
                .OrderBy(coppia => coppia.Key)
                .Select(coppia => new FrequenzaTrueCountHiLoBlackjack(
                    coppia.Key,
                    Rapporto(coppia.Value, denominatore)))
                .ToArray();

            double somma = frequenzeProfondita.Sum(voce => voce.Probabilita);
            if (Math.Abs(somma - 1d) > 1e-10)
            {
                throw new InvalidOperationException("La distribuzione del true count non e normalizzata.");
            }

            profondita.Add(new DistribuzioneTrueCountAllaProfonditaBlackjack(
                osservate,
                rimanenti,
                pesoProfondita,
                frequenzeProfondita));

            foreach (FrequenzaTrueCountHiLoBlackjack frequenza in frequenzeProfondita)
            {
                aggregate[frequenza.TrueCountIntero] =
                    aggregate.GetValueOrDefault(frequenza.TrueCountIntero) +
                    (pesoProfondita * frequenza.Probabilita);
            }
        }

        FrequenzaTrueCountHiLoBlackjack[] frequenze = aggregate
            .OrderBy(coppia => coppia.Key)
            .Select(coppia => new FrequenzaTrueCountHiLoBlackjack(coppia.Key, coppia.Value))
            .ToArray();
        double sommaAggregata = frequenze.Sum(voce => voce.Probabilita);
        if (Math.Abs(sommaAggregata - 1d) > 1e-10)
        {
            throw new InvalidOperationException("La distribuzione aggregata del true count non e normalizzata.");
        }

        FrequenzaFasciaTrueCountHiLoBlackjack[] fasce = richiesta.SchemaFasce.Fasce
            .Select(fascia => new FrequenzaFasciaTrueCountHiLoBlackjack(
                fascia,
                frequenze.Where(voce => fascia.Contiene(voce.TrueCountIntero)).Sum(voce => voce.Probabilita)))
            .ToArray();

        return new RisultatoFrequenzeTrueCountHiLoBlackjack(
            richiesta,
            profondita,
            frequenze,
            fasce);
    }

    private static IReadOnlyDictionary<int, double> CreaPesiProfondita(
        RichiestaFrequenzeTrueCountHiLoBlackjack richiesta)
    {
        if (richiesta.PesiProfondita is not null)
        {
            double totalePesi = richiesta.PesiProfondita.Values.Sum();
            if (!double.IsFinite(totalePesi) || totalePesi <= 0d)
            {
                throw new InvalidOperationException("La somma dei pesi delle profondita deve essere finita e positiva.");
            }

            return richiesta.PesiProfondita.ToDictionary(
                coppia => coppia.Key,
                coppia => coppia.Value / totalePesi);
        }

        var profondita = new List<int>();
        for (int osservate = 0;
             osservate <= richiesta.MassimoCarteOsservate;
             osservate += richiesta.PassoCarteOsservate)
        {
            profondita.Add(osservate);
        }

        if (profondita[^1] != richiesta.MassimoCarteOsservate)
        {
            profondita.Add(richiesta.MassimoCarteOsservate);
        }

        double peso = 1d / profondita.Count;
        return profondita.ToDictionary(valore => valore, _ => peso);
    }

    private static BigInteger CoefficienteBinomiale(
        int n,
        int k,
        IDictionary<(int N, int K), BigInteger> cache)
    {
        if (k < 0 || k > n)
        {
            return BigInteger.Zero;
        }

        int simmetrico = Math.Min(k, n - k);
        var chiave = (n, simmetrico);
        if (cache.TryGetValue(chiave, out BigInteger valore))
        {
            return valore;
        }

        BigInteger risultato = BigInteger.One;
        for (int indice = 1; indice <= simmetrico; indice++)
        {
            risultato *= n - simmetrico + indice;
            risultato /= indice;
        }

        cache[chiave] = risultato;
        return risultato;
    }

    private static double Rapporto(BigInteger numeratore, BigInteger denominatore)
    {
        if (denominatore <= BigInteger.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(denominatore));
        }

        return (double)numeratore / (double)denominatore;
    }
}
