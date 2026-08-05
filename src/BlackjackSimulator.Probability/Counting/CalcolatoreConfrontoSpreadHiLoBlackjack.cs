namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Combina frequenze, vantaggio per fascia e politiche di puntata.
/// Il risultato non definisce uno spread ottimale e non modella il rischio di rovina.
/// </summary>
public sealed class CalcolatoreConfrontoSpreadHiLoBlackjack
{
    public RisultatoConfrontoSpreadHiLoBlackjack Calcola(
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze,
        ProfiloVantaggioFasceHiLoBlackjack profiloVantaggio,
        IReadOnlyList<SpreadPuntataFasceHiLoBlackjack> spread)
    {
        ArgumentNullException.ThrowIfNull(frequenze);
        ArgumentNullException.ThrowIfNull(profiloVantaggio);
        ArgumentNullException.ThrowIfNull(spread);
        if (spread.Count == 0)
        {
            throw new ArgumentException("E richiesto almeno uno spread.", nameof(spread));
        }

        VerificaSchema(frequenze.Richiesta.SchemaFasce, profiloVantaggio.SchemaFasce);
        foreach (SpreadPuntataFasceHiLoBlackjack politica in spread)
        {
            VerificaSchema(frequenze.Richiesta.SchemaFasce, politica.SchemaFasce);
        }

        var risultati = new List<RisultatoSpreadHiLoBlackjack>(spread.Count);
        foreach (SpreadPuntataFasceHiLoBlackjack politica in spread)
        {
            double unitaMedie = 0d;
            double secondoMomento = 0d;
            double profitto = 0d;
            double varianzaStimaProfitto = 0d;
            int massimoUnita = frequenze.Fasce.Max(fascia => politica.Unita(fascia.Fascia.Id));
            double probabilitaMassimo = 0d;
            double probabilitaVantaggioPositivo = 0d;

            foreach (FrequenzaFasciaTrueCountHiLoBlackjack frequenza in frequenze.Fasce)
            {
                StimaVantaggioFasciaHiLoBlackjack vantaggio = profiloVantaggio.Trova(frequenza.Fascia.Id);
                int unita = politica.Unita(frequenza.Fascia.Id);
                double peso = frequenza.Probabilita;

                unitaMedie += peso * unita;
                secondoMomento += peso * unita * unita;
                profitto += peso * unita * vantaggio.VantaggioMedioPerUnita;
                varianzaStimaProfitto += Math.Pow(peso * unita * vantaggio.ErroreStandard, 2d);
                if (unita == massimoUnita)
                {
                    probabilitaMassimo += peso;
                }

                if (vantaggio.VantaggioMedioPerUnita > 0d)
                {
                    probabilitaVantaggioPositivo += peso;
                }
            }

            double erroreStandard = Math.Sqrt(Math.Max(0d, varianzaStimaProfitto));
            double margine = 1.959963984540054d * erroreStandard;
            risultati.Add(new RisultatoSpreadHiLoBlackjack(
                politica.Nome,
                unitaMedie,
                secondoMomento,
                Math.Sqrt(Math.Max(0d, secondoMomento - (unitaMedie * unitaMedie))),
                profitto,
                profitto / unitaMedie,
                erroreStandard,
                profitto - margine,
                profitto + margine,
                probabilitaMassimo,
                probabilitaVantaggioPositivo));
        }

        return new RisultatoConfrontoSpreadHiLoBlackjack(frequenze, profiloVantaggio, risultati);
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
