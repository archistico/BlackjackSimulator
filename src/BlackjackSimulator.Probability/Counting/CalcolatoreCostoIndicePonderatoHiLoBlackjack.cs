namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Pondera il regret locale M14.3 con la frequenza teorica M14.4 dei true count.
/// </summary>
public sealed class CalcolatoreCostoIndicePonderatoHiLoBlackjack
{
    public CostoIndicePonderatoHiLoBlackjack Calcola(
        RisultatoGenerazioneIndiceHiLoBlackjack indice,
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze)
    {
        ArgumentNullException.ThrowIfNull(indice);
        ArgumentNullException.ThrowIfNull(frequenze);
        if (indice.Stato != StatoGenerazioneIndiceHiLoBlackjack.Generato ||
            indice.IndiceGenerato is null)
        {
            throw new ArgumentException("E richiesto un indice M14.3 generato.", nameof(indice));
        }

        double copertura = 0d;
        double perdita = 0d;
        double perditaMassima = 0d;
        int punti = 0;

        foreach (PuntoCurvaIndiceHiLoBlackjack punto in indice.Punti)
        {
            if (punto.Stato != StatoPuntoIndiceHiLoBlackjack.Valutato ||
                punto.DifferenzaEvDeviazioneMenoBase is null)
            {
                continue;
            }

            double frequenza = frequenze.ProbabilitaTrueCount(punto.TrueCountIntero);
            if (frequenza <= 0d)
            {
                continue;
            }

            bool usaDeviazione = indice.Richiesta.Direzione switch
            {
                DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu =>
                    punto.TrueCountIntero >= indice.IndiceGenerato.Value,
                DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu =>
                    punto.TrueCountIntero <= indice.IndiceGenerato.Value,
                _ => throw new ArgumentOutOfRangeException()
            };

            double differenza = punto.DifferenzaEvDeviazioneMenoBase.Value;
            double regret = usaDeviazione
                ? Math.Max(0d, -differenza)
                : Math.Max(0d, differenza);
            copertura += frequenza;
            perdita += frequenza * regret;
            perditaMassima = Math.Max(perditaMassima, regret);
            punti++;
        }

        return new CostoIndicePonderatoHiLoBlackjack(
            copertura,
            perdita,
            copertura <= 0d ? 0d : perdita / copertura,
            perditaMassima,
            punti);
    }
}
