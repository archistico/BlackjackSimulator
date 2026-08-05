using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Cerca il punto di incrocio discreto tra due curve EV count-conditioned.
/// Il true count intero usa la stessa conversione per troncamento verso zero di M6.
/// </summary>
public sealed class CalcolatoreIndiceHiLoBlackjack
{
    private readonly IValutatorePuntoIndiceHiLoBlackjack _valutatore;

    public CalcolatoreIndiceHiLoBlackjack()
        : this(new ValutatorePuntoIndiceHiLoBlackjack())
    {
    }

    public CalcolatoreIndiceHiLoBlackjack(IValutatorePuntoIndiceHiLoBlackjack valutatore)
    {
        ArgumentNullException.ThrowIfNull(valutatore);
        _valutatore = valutatore;
    }

    public RisultatoGenerazioneIndiceHiLoBlackjack Calcola(
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
        VincoliGenerazioneIndiceHiLoBlackjack vincoli)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);

        var punti = new List<PuntoCurvaIndiceHiLoBlackjack>();
        for (int trueCount = richiesta.TrueCountMinimo;
             trueCount <= richiesta.TrueCountMassimo;
             trueCount++)
        {
            vincoli.VincoliEv.CancellationToken.ThrowIfCancellationRequested();
            if (!ConvertitoreTrueCountHiLoBlackjack.TryCreaRunningCountRappresentativo(
                    trueCount,
                    richiesta.CarteRimanenti,
                    richiesta.MetodoConversione,
                    out int runningCount))
            {
                punti.Add(new PuntoCurvaIndiceHiLoBlackjack(
                    trueCount,
                    0,
                    double.NaN,
                    StatoPuntoIndiceHiLoBlackjack.Incompatibile,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    $"TC {trueCount}: nessun running count intero rappresentativo."));
                continue;
            }

            double trueCountEffettivo = ConvertitoreTrueCountHiLoBlackjack.CalcolaTrueCountEffettivo(
                runningCount,
                richiesta.CarteRimanenti);
            int seedPunto = CreaSeedPunto(vincoli.VincoliEv.Seed, trueCount);
            ValutazionePuntoIndiceHiLoBlackjack valutazione = _valutatore.Valuta(
                richiesta,
                vincoli,
                trueCount,
                runningCount,
                seedPunto);

            if (valutazione.Stato == StatoPuntoIndiceHiLoBlackjack.Incompatibile)
            {
                punti.Add(new PuntoCurvaIndiceHiLoBlackjack(
                    trueCount,
                    runningCount,
                    trueCountEffettivo,
                    valutazione.Stato,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    null,
                    valutazione.MotivoIncompatibilita));
                continue;
            }

            if (valutazione.EvAzioneBase is null || valutazione.EvAzioneDeviazione is null)
            {
                throw new InvalidOperationException("Un punto valutato deve contenere entrambi gli EV.");
            }

            double differenza = valutazione.EvAzioneDeviazione.Value - valutazione.EvAzioneBase.Value;
            PreferenzaEvIndiceHiLoBlackjack preferenza = ClassificaPreferenza(
                differenza,
                vincoli.TolleranzaParitaEv);
            punti.Add(new PuntoCurvaIndiceHiLoBlackjack(
                trueCount,
                runningCount,
                trueCountEffettivo,
                valutazione.Stato,
                valutazione.Metodo,
                valutazione.EvAzioneBase,
                valutazione.EvAzioneDeviazione,
                differenza,
                valutazione.ErroreStandardDifferenza,
                valutazione.IntervalloConfidenza95DifferenzaInferiore,
                valutazione.IntervalloConfidenza95DifferenzaSuperiore,
                preferenza,
                null));
        }

        PuntoCurvaIndiceHiLoBlackjack[] valutati = punti
            .Where(punto => punto.Stato == StatoPuntoIndiceHiLoBlackjack.Valutato)
            .OrderBy(punto => punto.TrueCountIntero)
            .ToArray();
        if (valutati.Length < 2)
        {
            return CreaRisultato(
                richiesta,
                punti,
                StatoGenerazioneIndiceHiLoBlackjack.DatiInsufficienti,
                null,
                AffidabilitaIndiceHiLoBlackjack.NonApplicabile,
                null);
        }

        if (!AndamentoMonotono(valutati, richiesta.Direzione))
        {
            return CreaRisultato(
                richiesta,
                punti,
                StatoGenerazioneIndiceHiLoBlackjack.AndamentoNonMonotono,
                null,
                AffidabilitaIndiceHiLoBlackjack.NonApplicabile,
                null);
        }

        int? indice = TrovaIndice(valutati, richiesta.Direzione);
        bool contieneBase = valutati.Any(punto => punto.Preferenza == PreferenzaEvIndiceHiLoBlackjack.AzioneBase);
        bool contieneDeviazioneOParita = valutati.Any(
            punto => punto.Preferenza != PreferenzaEvIndiceHiLoBlackjack.AzioneBase);
        if (indice is null || !contieneBase || !contieneDeviazioneOParita)
        {
            return CreaRisultato(
                richiesta,
                punti,
                StatoGenerazioneIndiceHiLoBlackjack.NessunIncrocioNellIntervallo,
                null,
                AffidabilitaIndiceHiLoBlackjack.NonApplicabile,
                null);
        }

        AffidabilitaIndiceHiLoBlackjack affidabilita = CalcolaAffidabilita(
            valutati,
            indice.Value,
            richiesta.Direzione,
            vincoli.TolleranzaParitaEv);
        CostoArrotondamentoIndiceHiLoBlackjack costo = CalcolaCosto(
            valutati,
            indice.Value,
            richiesta.Direzione);
        return CreaRisultato(
            richiesta,
            punti,
            StatoGenerazioneIndiceHiLoBlackjack.Generato,
            indice,
            affidabilita,
            costo);
    }

    private static RisultatoGenerazioneIndiceHiLoBlackjack CreaRisultato(
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        StatoGenerazioneIndiceHiLoBlackjack stato,
        int? indice,
        AffidabilitaIndiceHiLoBlackjack affidabilita,
        CostoArrotondamentoIndiceHiLoBlackjack? costo)
    {
        ConfrontoIndiceRiferimentoHiLoBlackjack? confronto = indice is not null && richiesta.IndiceRiferimento is not null
            ? new ConfrontoIndiceRiferimentoHiLoBlackjack(
                richiesta.IndiceRiferimento.Value,
                indice.Value,
                indice.Value - richiesta.IndiceRiferimento.Value,
                richiesta.EtichettaRiferimento)
            : null;
        return new RisultatoGenerazioneIndiceHiLoBlackjack(
            richiesta,
            punti,
            stato,
            indice,
            affidabilita,
            costo,
            confronto);
    }

    private static PreferenzaEvIndiceHiLoBlackjack ClassificaPreferenza(
        double differenza,
        double tolleranza)
    {
        if (differenza > tolleranza)
        {
            return PreferenzaEvIndiceHiLoBlackjack.AzioneDeviazione;
        }

        if (differenza < -tolleranza)
        {
            return PreferenzaEvIndiceHiLoBlackjack.AzioneBase;
        }

        return PreferenzaEvIndiceHiLoBlackjack.Equivalenti;
    }

    private static bool AndamentoMonotono(
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        DirezioneIndiceHiLoBlackjack direzione)
    {
        int precedente = ValoreOrdine(punti[0].Preferenza!.Value);
        for (int indice = 1; indice < punti.Count; indice++)
        {
            int corrente = ValoreOrdine(punti[indice].Preferenza!.Value);
            if (direzione == DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu && corrente < precedente)
            {
                return false;
            }

            if (direzione == DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu && corrente > precedente)
            {
                return false;
            }

            precedente = corrente;
        }

        return true;
    }

    private static int ValoreOrdine(PreferenzaEvIndiceHiLoBlackjack preferenza) => preferenza switch
    {
        PreferenzaEvIndiceHiLoBlackjack.AzioneBase => 0,
        PreferenzaEvIndiceHiLoBlackjack.Equivalenti => 1,
        PreferenzaEvIndiceHiLoBlackjack.AzioneDeviazione => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(preferenza))
    };

    private static int? TrovaIndice(
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        DirezioneIndiceHiLoBlackjack direzione) => direzione switch
    {
        DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu => punti
            .FirstOrDefault(punto => punto.Preferenza != PreferenzaEvIndiceHiLoBlackjack.AzioneBase)
            ?.TrueCountIntero,
        DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu => punti
            .LastOrDefault(punto => punto.Preferenza != PreferenzaEvIndiceHiLoBlackjack.AzioneBase)
            ?.TrueCountIntero,
        _ => throw new ArgumentOutOfRangeException(nameof(direzione))
    };

    private static AffidabilitaIndiceHiLoBlackjack CalcolaAffidabilita(
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        int indice,
        DirezioneIndiceHiLoBlackjack direzione,
        double tolleranza)
    {
        PuntoCurvaIndiceHiLoBlackjack puntoIndice = punti.Single(punto => punto.TrueCountIntero == indice);
        PuntoCurvaIndiceHiLoBlackjack? puntoEsterno = direzione == DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu
            ? punti.LastOrDefault(punto => punto.TrueCountIntero < indice)
            : punti.FirstOrDefault(punto => punto.TrueCountIntero > indice);
        if (puntoEsterno is null || Math.Abs(puntoEsterno.TrueCountIntero - indice) != 1)
        {
            return AffidabilitaIndiceHiLoBlackjack.Incerta;
        }

        if (punti.All(punto => punto.Metodo == MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto))
        {
            return AffidabilitaIndiceHiLoBlackjack.Esatta;
        }
        if (puntoEsterno is null ||
            puntoIndice.IntervalloConfidenza95DifferenzaInferiore is null ||
            puntoEsterno.IntervalloConfidenza95DifferenzaSuperiore is null)
        {
            return AffidabilitaIndiceHiLoBlackjack.Incerta;
        }

        bool deviazioneConfermata = puntoIndice.IntervalloConfidenza95DifferenzaInferiore.Value >= -tolleranza;
        bool baseConfermata = puntoEsterno.IntervalloConfidenza95DifferenzaSuperiore.Value < tolleranza;
        return deviazioneConfermata && baseConfermata
            ? AffidabilitaIndiceHiLoBlackjack.ConfermataStatisticamente
            : AffidabilitaIndiceHiLoBlackjack.Incerta;
    }

    private static CostoArrotondamentoIndiceHiLoBlackjack CalcolaCosto(
        IReadOnlyList<PuntoCurvaIndiceHiLoBlackjack> punti,
        int indice,
        DirezioneIndiceHiLoBlackjack direzione)
    {
        double somma = 0d;
        double massimo = 0d;
        double massimoVicino = 0d;
        foreach (PuntoCurvaIndiceHiLoBlackjack punto in punti)
        {
            bool usaDeviazione = direzione == DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu
                ? punto.TrueCountIntero >= indice
                : punto.TrueCountIntero <= indice;
            double selezionato = usaDeviazione
                ? punto.EvAzioneDeviazione!.Value
                : punto.EvAzioneBase!.Value;
            double migliore = Math.Max(punto.EvAzioneBase!.Value, punto.EvAzioneDeviazione!.Value);
            double perdita = Math.Max(0d, migliore - selezionato);
            somma += perdita;
            massimo = Math.Max(massimo, perdita);
            if (Math.Abs(punto.TrueCountIntero - indice) <= 1)
            {
                massimoVicino = Math.Max(massimoVicino, perdita);
            }
        }

        return new CostoArrotondamentoIndiceHiLoBlackjack(
            punti.Count,
            somma / punti.Count,
            massimo,
            massimoVicino);
    }

    private static int CreaSeedPunto(int seedBase, int trueCount) => unchecked(
        (seedBase * 1_000_003) ^ (trueCount * 97_409) ^ 0x14_03_2026);
}
