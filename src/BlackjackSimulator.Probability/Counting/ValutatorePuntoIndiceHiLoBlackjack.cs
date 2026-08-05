using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Execution;

namespace BlackjackSimulator.Probability.Counting;

public sealed class ValutatorePuntoIndiceHiLoBlackjack : IValutatorePuntoIndiceHiLoBlackjack
{
    private const double Z95 = 1.959963984540054d;
    private readonly CalcolatoreValoreAttesoCondizionatoHiLoBlackjack _calcolatore = new();

    public ValutazionePuntoIndiceHiLoBlackjack Valuta(
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
        VincoliGenerazioneIndiceHiLoBlackjack vincoli,
        int trueCountIntero,
        int runningCountRappresentativo,
        int seedPunto)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        ArgumentNullException.ThrowIfNull(vincoli);

        int trueCountVerificato = ConvertitoreTrueCountHiLoBlackjack.CalcolaTrueCountIntero(
            runningCountRappresentativo,
            richiesta.CarteRimanenti,
            richiesta.MetodoConversione);
        if (trueCountVerificato != trueCountIntero)
        {
            throw new ArgumentException(
                "Il running count rappresentativo non appartiene al true count richiesto.",
                nameof(runningCountRappresentativo));
        }

        try
        {
            var posteriori = new RichiestaPosterioriRangoHiLoBlackjack(
                richiesta.ComposizioneIniziale,
                richiesta.CarteVisibiliConosciute,
                richiesta.CarteRimanenti,
                runningCountRappresentativo);
            bool usaDouble = richiesta.AzioneBase == AzioneGiocatoreBlackjack.DoubleDown ||
                richiesta.AzioneDeviazione == AzioneGiocatoreBlackjack.DoubleDown;
            bool usaResa = richiesta.AzioneBase == AzioneGiocatoreBlackjack.Surrender ||
                richiesta.AzioneDeviazione == AzioneGiocatoreBlackjack.Surrender;
            bool usaSplit = richiesta.AzioneBase == AzioneGiocatoreBlackjack.Split ||
                richiesta.AzioneDeviazione == AzioneGiocatoreBlackjack.Split;
            var richiestaEv = new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
                posteriori,
                richiesta.ManoGiocatore,
                richiesta.CartaScopertaBanco,
                richiesta.RegoleBanco,
                richiesta.CondizionamentoPeek,
                richiesta.MoltiplicatoreVincitaBlackjack,
                raddoppioConsentito: usaDouble,
                resaTardivaConsentita: usaResa,
                splitConsentito: usaSplit,
                doubleAfterSplitConsentito: richiesta.DoubleAfterSplitConsentito,
                massimoManiSplit: richiesta.MassimoManiSplit,
                resplitAssiConsentito: richiesta.ResplitAssiConsentito,
                unaCartaDopoSplitAssi: richiesta.UnaCartaDopoSplitAssi);
            VincoliValoreAttesoCondizionatoHiLoBlackjack vincoliPunto = ClonaVincoli(
                vincoli.VincoliEv,
                seedPunto);
            RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _calcolatore.Calcola(
                richiestaEv,
                vincoliPunto);

            if (!risultato.Statistiche.TryGetValue(
                    richiesta.AzioneBase,
                    out StatisticaValoreAttesoCondizionatoHiLoBlackjack? baseStat) ||
                baseStat is null ||
                !risultato.Statistiche.TryGetValue(
                    richiesta.AzioneDeviazione,
                    out StatisticaValoreAttesoCondizionatoHiLoBlackjack? deviazioneStat) ||
                deviazioneStat is null)
            {
                throw new InvalidOperationException(
                    "Il motore M14.2 non ha restituito entrambe le azioni richieste.");
            }

            double? erroreDifferenza = null;
            double? inferiore = null;
            double? superiore = null;
            if (baseStat.ErroreStandardStima is not null &&
                deviazioneStat.ErroreStandardStima is not null)
            {
                erroreDifferenza = Math.Sqrt(
                    (baseStat.ErroreStandardStima.Value * baseStat.ErroreStandardStima.Value) +
                    (deviazioneStat.ErroreStandardStima.Value * deviazioneStat.ErroreStandardStima.Value));
                double differenza = deviazioneStat.Media - baseStat.Media;
                inferiore = differenza - (Z95 * erroreDifferenza.Value);
                superiore = differenza + (Z95 * erroreDifferenza.Value);
            }

            return new ValutazionePuntoIndiceHiLoBlackjack(
                StatoPuntoIndiceHiLoBlackjack.Valutato,
                risultato.Metodo,
                baseStat.Media,
                deviazioneStat.Media,
                erroreDifferenza,
                inferiore,
                superiore,
                null);
        }
        catch (ArgumentOutOfRangeException eccezione)
            when (string.Equals(eccezione.ParamName, "runningCount", StringComparison.Ordinal))
        {
            return ValutazionePuntoIndiceHiLoBlackjack.Incompatibile(
                $"TC {trueCountIntero}: running count non compatibile con la profondita.");
        }
        catch (InvalidOperationException eccezione)
            when (eccezione is not BudgetPosterioriRangoHiLoSuperatoException &&
                  eccezione is not BudgetCalcoloProbabilitaSuperatoException &&
                  eccezione.Message.StartsWith(
                      "Il running count non e compatibile",
                      StringComparison.Ordinal))
        {
            return ValutazionePuntoIndiceHiLoBlackjack.Incompatibile(
                $"TC {trueCountIntero}: nessuna composizione posteriore compatibile.");
        }
    }

    private static VincoliValoreAttesoCondizionatoHiLoBlackjack ClonaVincoli(
        VincoliValoreAttesoCondizionatoHiLoBlackjack origine,
        int seed) => new(
            origine.Metodo,
            origine.MassimoStatiPosterioriEsatti,
            origine.NumeroCampioni,
            seed,
            origine.MassimoStatiMotorePerComposizione,
            origine.CancellationToken);
}
