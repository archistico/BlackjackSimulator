using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Probability.SideBets;

public static class SimulatoreMonteCarloVentunoPiuTreBlackjack
{
    private const double QuantileNormale95 = 1.959963984540054d;

    public static RisultatoMonteCarloVentunoPiuTreBlackjack Simula(
        ComposizioneVentunoPiuTreBlackjack composizione,
        PaytableVentunoPiuTreBlackjack paytable,
        RichiestaMonteCarloVentunoPiuTreBlackjack richiesta)
    {
        ArgumentNullException.ThrowIfNull(composizione);
        ArgumentNullException.ThrowIfNull(paytable);
        ArgumentNullException.ThrowIfNull(richiesta);

        if (composizione.CarteTotali < 3)
        {
            throw new ArgumentException(
                "Sono necessarie almeno tre carte ordinarie per simulare 21+3.",
                nameof(composizione));
        }

        int[] conteggiCarte = composizione.CreaVettoreConteggi();
        Carta[] identitaCarte = Enumerable.Range(0, conteggiCarte.Length)
            .Select(ComposizioneVentunoPiuTreBlackjack.CartaDaIndice)
            .ToArray();
        var casuale = new Random(richiesta.Seed);
        var occorrenze = Enum.GetValues<EsitoVentunoPiuTreBlackjack>()
            .ToDictionary(esito => esito, _ => 0);
        double somma = 0d;
        double sommaQuadrati = 0d;

        for (int simulazione = 0; simulazione < richiesta.NumeroSimulazioni; simulazione++)
        {
            int indicePrima = EstraiIndice(conteggiCarte, composizione.CarteTotali, casuale, null, null);
            int indiceSeconda = EstraiIndice(
                conteggiCarte,
                composizione.CarteTotali - 1,
                casuale,
                indicePrima,
                null);
            int indiceTerza = EstraiIndice(
                conteggiCarte,
                composizione.CarteTotali - 2,
                casuale,
                indicePrima,
                indiceSeconda);

            EsitoVentunoPiuTreBlackjack esito =
                ValutatorePuntateAggiuntiveBlackjack.ValutaVentunoPiuTre(
                    identitaCarte[indicePrima],
                    identitaCarte[indiceSeconda],
                    identitaCarte[indiceTerza]);
            occorrenze[esito]++;

            double profitto = CalcolatoreVentunoPiuTreBlackjack.ProfittoNettoPerUnita(esito, paytable);
            somma += profitto;
            sommaQuadrati += profitto * profitto;
        }

        int n = richiesta.NumeroSimulazioni;
        double media = somma / n;
        double varianzaCampionaria = n > 1
            ? Math.Max(0d, (sommaQuadrati - n * media * media) / (n - 1))
            : 0d;
        double erroreStandardMedia = Math.Sqrt(varianzaCampionaria / n);
        var stime = new List<StimaMonteCarloEsitoVentunoPiuTreBlackjack>(occorrenze.Count);

        foreach (EsitoVentunoPiuTreBlackjack esito in Enum.GetValues<EsitoVentunoPiuTreBlackjack>())
        {
            int numero = occorrenze[esito];
            double probabilita = (double)numero / n;
            double erroreStandard = Math.Sqrt(probabilita * (1d - probabilita) / n);
            stime.Add(new StimaMonteCarloEsitoVentunoPiuTreBlackjack(
                esito,
                numero,
                probabilita,
                erroreStandard,
                Math.Max(0d, probabilita - QuantileNormale95 * erroreStandard),
                Math.Min(1d, probabilita + QuantileNormale95 * erroreStandard)));
        }

        return new RisultatoMonteCarloVentunoPiuTreBlackjack(
            composizione,
            paytable,
            richiesta,
            stime,
            media,
            varianzaCampionaria,
            erroreStandardMedia,
            media - QuantileNormale95 * erroreStandardMedia,
            media + QuantileNormale95 * erroreStandardMedia);
    }

    public static RisultatoConfrontoVentunoPiuTreBlackjack Confronta(
        ComposizioneVentunoPiuTreBlackjack composizione,
        PaytableVentunoPiuTreBlackjack paytable,
        RichiestaMonteCarloVentunoPiuTreBlackjack richiesta)
    {
        RisultatoAnalisiVentunoPiuTreBlackjack esatto =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(composizione, paytable);
        RisultatoMonteCarloVentunoPiuTreBlackjack monteCarlo = Simula(composizione, paytable, richiesta);
        double erroreMassimoProbabilita = esatto.Esiti.Max(elemento =>
            Math.Abs(elemento.Probabilita - monteCarlo.Trova(elemento.Esito).ProbabilitaStimata));

        return new RisultatoConfrontoVentunoPiuTreBlackjack(
            esatto,
            monteCarlo,
            Math.Abs(esatto.ValoreAttesoNettoPerUnita - monteCarlo.ValoreAttesoNettoPerUnita),
            erroreMassimoProbabilita);
    }

    private static int EstraiIndice(
        IReadOnlyList<int> conteggi,
        int carteDisponibili,
        Random casuale,
        int? primoEscluso,
        int? secondoEscluso)
    {
        int posizione = casuale.Next(carteDisponibili);
        for (int indice = 0; indice < conteggi.Count; indice++)
        {
            int quantita = conteggi[indice];
            if (primoEscluso == indice)
            {
                quantita--;
            }

            if (secondoEscluso == indice)
            {
                quantita--;
            }

            if (posizione < quantita)
            {
                return indice;
            }

            posizione -= quantita;
        }

        throw new InvalidOperationException("Estrazione 21+3 oltre la composizione disponibile.");
    }
}
