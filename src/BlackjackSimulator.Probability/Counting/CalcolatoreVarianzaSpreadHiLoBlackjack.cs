namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Propaga i primi due momenti del rendimento attraverso le politiche di puntata.
/// La puntata moltiplica la media per u e la varianza condizionata per u^2.
/// </summary>
public sealed class CalcolatoreVarianzaSpreadHiLoBlackjack
{
    public RisultatoConfrontoVarianzaSpreadHiLoBlackjack Calcola(
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze,
        ProfiloMomentiRendimentoFasceHiLoBlackjack profiloMomenti,
        IReadOnlyList<SpreadPuntataFasceHiLoBlackjack> spread)
    {
        ArgumentNullException.ThrowIfNull(frequenze);
        ArgumentNullException.ThrowIfNull(profiloMomenti);
        ArgumentNullException.ThrowIfNull(spread);
        if (spread.Count == 0)
        {
            throw new ArgumentException("E richiesto almeno uno spread.", nameof(spread));
        }

        VerificaSchema(frequenze.Richiesta.SchemaFasce, profiloMomenti.SchemaFasce);
        foreach (SpreadPuntataFasceHiLoBlackjack politica in spread)
        {
            VerificaSchema(frequenze.Richiesta.SchemaFasce, politica.SchemaFasce);
        }

        var risultati = new List<RisultatoVarianzaSpreadHiLoBlackjack>(spread.Count);
        foreach (SpreadPuntataFasceHiLoBlackjack politica in spread)
        {
            double unitaMedie = 0d;
            double secondoMomentoUnita = 0d;
            double mediaProfitto = 0d;
            double secondoMomentoProfitto = 0d;

            foreach (FrequenzaFasciaTrueCountHiLoBlackjack frequenza in frequenze.Fasce)
            {
                StimaMomentiRendimentoFasciaHiLoBlackjack momenti = profiloMomenti.Trova(frequenza.Fascia.Id);
                int unita = politica.Unita(frequenza.Fascia.Id);
                double peso = frequenza.Probabilita;
                double unitaQuadrate = (double)unita * unita;

                unitaMedie += peso * unita;
                secondoMomentoUnita += peso * unitaQuadrate;
                mediaProfitto += peso * unita * momenti.MediaRendimentoPerUnita;
                secondoMomentoProfitto += peso * unitaQuadrate * momenti.SecondoMomentoRendimentoPerUnita;
            }

            double varianzaProfitto = Math.Max(0d, secondoMomentoProfitto - (mediaProfitto * mediaProfitto));
            double deviazioneProfitto = Math.Sqrt(varianzaProfitto);
            double rapporto = Math.Abs(mediaProfitto) <= 1e-15
                ? double.PositiveInfinity
                : deviazioneProfitto / Math.Abs(mediaProfitto);
            risultati.Add(new RisultatoVarianzaSpreadHiLoBlackjack(
                politica.Nome,
                unitaMedie,
                secondoMomentoUnita,
                mediaProfitto,
                secondoMomentoProfitto,
                varianzaProfitto,
                deviazioneProfitto,
                varianzaProfitto / unitaMedie,
                deviazioneProfitto / unitaMedie,
                rapporto));
        }

        return new RisultatoConfrontoVarianzaSpreadHiLoBlackjack(frequenze, profiloMomenti, risultati);
    }

    public ProiezioneMomentiSessioneHiLoBlackjack ProiettaSessione(
        RisultatoVarianzaSpreadHiLoBlackjack risultato,
        long numeroOsservazioni)
    {
        ArgumentNullException.ThrowIfNull(risultato);
        if (numeroOsservazioni <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroOsservazioni));
        }

        double media = risultato.ProfittoAttesoPerOsservazione * numeroOsservazioni;
        double varianza = risultato.VarianzaProfittoPerOsservazione * numeroOsservazioni;
        double deviazione = Math.Sqrt(varianza);
        double margine = 1.959963984540054d * deviazione;
        return new ProiezioneMomentiSessioneHiLoBlackjack(
            risultato.NomeSpread,
            numeroOsservazioni,
            media,
            varianza,
            deviazione,
            media - margine,
            media + margine,
            "Proiezione dei primi due momenti assumendo osservazioni indipendenti e distribuzione stabile; l'intervallo e una approssimazione normale, non una garanzia." );
    }

    private static void VerificaSchema(
        SchemaFasceTrueCountHiLoBlackjack atteso,
        SchemaFasceTrueCountHiLoBlackjack effettivo)
    {
        if (atteso.Fasce.Count != effettivo.Fasce.Count)
        {
            throw new ArgumentException("Gli schemi delle fasce non coincidono.");
        }

        for (int indice = 0; indice < atteso.Fasce.Count; indice++)
        {
            FasciaTrueCountHiLoBlackjack a = atteso.Fasce[indice];
            FasciaTrueCountHiLoBlackjack b = effettivo.Fasce[indice];
            if (a.Id != b.Id || a.MinimoIncluso != b.MinimoIncluso || a.MassimoIncluso != b.MassimoIncluso)
            {
                throw new ArgumentException("Gli schemi delle fasce non coincidono.");
            }
        }
    }
}
