using System.Numerics;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Calcola la distribuzione posteriore esatta delle composizioni residue
/// compatibili con running count e profondita del sabot.
/// </summary>
public sealed class CalcolatoreDistribuzioneComposizioniHiLoBlackjack
{
    public DistribuzioneComposizioniResidueHiLoBlackjack Calcola(
        RichiestaDistribuzioneComposizioniHiLoBlackjack richiesta)
    {
        ArgumentNullException.ThrowIfNull(richiesta);

        ConteggiGruppi iniziali = CreaConteggiGruppi(richiesta.ComposizioneIniziale);
        int osservate = richiesta.CarteOsservate;
        int runningCount = richiesta.RunningCount;

        var combinazioni = new Dictionary<(int N, int K), BigInteger>();
        var statiProvvisori = new List<StatoProvvisorio>();
        BigInteger pesoTotale = BigInteger.Zero;

        for (int alteOsservate = 0; alteOsservate <= iniziali.Alte; alteOsservate++)
        {
            int basseOsservate = alteOsservate + runningCount;
            int neutreOsservate = osservate - basseOsservate - alteOsservate;

            if (basseOsservate < 0 || basseOsservate > iniziali.Basse ||
                neutreOsservate < 0 || neutreOsservate > iniziali.Neutre)
            {
                continue;
            }

            BigInteger peso = CoefficienteBinomiale(
                iniziali.Basse,
                basseOsservate,
                combinazioni);
            peso *= CoefficienteBinomiale(
                iniziali.Neutre,
                neutreOsservate,
                combinazioni);
            peso *= CoefficienteBinomiale(
                iniziali.Alte,
                alteOsservate,
                combinazioni);

            if (peso <= BigInteger.Zero)
            {
                continue;
            }

            statiProvvisori.Add(new StatoProvvisorio(
                iniziali.Basse - basseOsservate,
                iniziali.Neutre - neutreOsservate,
                iniziali.Alte - alteOsservate,
                peso));
            pesoTotale += peso;
        }

        if (statiProvvisori.Count == 0 || pesoTotale <= BigInteger.Zero)
        {
            throw new InvalidOperationException(
                "Il running count non e compatibile con la composizione iniziale e la profondita indicate.");
        }

        var stati = new List<StatoComposizioneResiduaHiLoBlackjack>(statiProvvisori.Count);
        double mediaBasse = 0d;
        double mediaNeutre = 0d;
        double mediaAlte = 0d;

        foreach (StatoProvvisorio stato in statiProvvisori)
        {
            double probabilita = Rapporto(stato.Peso, pesoTotale);
            stati.Add(new StatoComposizioneResiduaHiLoBlackjack(
                stato.Basse,
                stato.Neutre,
                stato.Alte,
                stato.Peso,
                probabilita));

            mediaBasse += probabilita * stato.Basse;
            mediaNeutre += probabilita * stato.Neutre;
            mediaAlte += probabilita * stato.Alte;
        }

        double varianzaBasse = 0d;
        double varianzaNeutre = 0d;
        double varianzaAlte = 0d;
        double covarianzaBasseAlte = 0d;

        foreach (StatoComposizioneResiduaHiLoBlackjack stato in stati)
        {
            double scartoBasse = stato.CarteBasseRimaste - mediaBasse;
            double scartoNeutre = stato.CarteNeutreRimaste - mediaNeutre;
            double scartoAlte = stato.CarteAlteRimaste - mediaAlte;

            varianzaBasse += stato.Probabilita * scartoBasse * scartoBasse;
            varianzaNeutre += stato.Probabilita * scartoNeutre * scartoNeutre;
            varianzaAlte += stato.Probabilita * scartoAlte * scartoAlte;
            covarianzaBasseAlte += stato.Probabilita * scartoBasse * scartoAlte;
        }

        BigInteger sottoinsiemiTotali = CoefficienteBinomiale(
            richiesta.ComposizioneIniziale.TotaleCarte,
            osservate,
            combinazioni);

        double probabilitaRunningCount = Rapporto(pesoTotale, sottoinsiemiTotali);
        double[] probabilitaCategorie = new double[10];
        double[] conteggiAttesiCategorie = new double[10];

        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            GruppoConteggioHiLoBlackjack gruppo = categoria.GruppoHiLo();
            int conteggioGruppoIniziale = iniziali[gruppo];
            int conteggioCategoriaIniziale = richiesta.ComposizioneIniziale[categoria];
            double conteggioGruppoAtteso = gruppo switch
            {
                GruppoConteggioHiLoBlackjack.Basse => mediaBasse,
                GruppoConteggioHiLoBlackjack.Neutre => mediaNeutre,
                GruppoConteggioHiLoBlackjack.Alte => mediaAlte,
                _ => throw new ArgumentOutOfRangeException(nameof(gruppo))
            };

            double conteggioCategoriaAtteso = conteggioGruppoIniziale == 0
                ? 0d
                : conteggioGruppoAtteso * conteggioCategoriaIniziale / conteggioGruppoIniziale;

            conteggiAttesiCategorie[categoria.Indice()] = conteggioCategoriaAtteso;
            probabilitaCategorie[categoria.Indice()] =
                conteggioCategoriaAtteso / richiesta.CarteRimanenti;
        }

        return new DistribuzioneComposizioniResidueHiLoBlackjack(
            richiesta,
            stati,
            pesoTotale,
            sottoinsiemiTotali,
            probabilitaRunningCount,
            mediaBasse,
            mediaNeutre,
            mediaAlte,
            varianzaBasse,
            varianzaNeutre,
            varianzaAlte,
            covarianzaBasseAlte,
            probabilitaCategorie,
            conteggiAttesiCategorie);
    }

    private static ConteggiGruppi CreaConteggiGruppi(
        ComposizioneSabotBlackjack composizione) => new(
            composizione.Due +
            composizione.Tre +
            composizione.Quattro +
            composizione.Cinque +
            composizione.Sei,

            composizione.Sette +
            composizione.Otto +
            composizione.Nove,

            composizione.Assi +
            composizione.CarteValoreDieci);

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

    private readonly record struct StatoProvvisorio(
        int Basse,
        int Neutre,
        int Alte,
        BigInteger Peso);

    private readonly record struct ConteggiGruppi(int Basse, int Neutre, int Alte)
    {
        public int this[GruppoConteggioHiLoBlackjack gruppo] => gruppo switch
        {
            GruppoConteggioHiLoBlackjack.Basse => Basse,
            GruppoConteggioHiLoBlackjack.Neutre => Neutre,
            GruppoConteggioHiLoBlackjack.Alte => Alte,
            _ => throw new ArgumentOutOfRangeException(nameof(gruppo))
        };
    }
}
