using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Coaching.Ev;

public sealed class AdapterValoreAttesoOsservabileBlackjack
{
    private static readonly AzioneGiocatoreBlackjack[] PrioritaSpareggio =
    [
        AzioneGiocatoreBlackjack.Stand,
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.DoubleDown,
        AzioneGiocatoreBlackjack.Split,
        AzioneGiocatoreBlackjack.Surrender
    ];

    private readonly CalcolatoreValoreAttesoGiocatoreBlackjack _calcolatoreGiocatore = new();
    private readonly CalcolatoreValoreAttesoSplitBlackjack _calcolatoreSplit = new();
    private readonly MotoreAssistenteBlackjack _assistenteM10 = new();

    public RisultatoConsiglioEvOsservabileBlackjack ValutaDecisione(
        RichiestaConsiglioEvOsservabileBlackjack richiesta,
        ConfigurazioneAdapterEvOsservabileBlackjack? configurazione = null)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        configurazione ??= new ConfigurazioneAdapterEvOsservabileBlackjack();

        SuggerimentoDecisioneBlackjack fallback = _assistenteM10.CreaSuggerimento(
            richiesta.ContestoTurno,
            richiesta.ProfiloFallback,
            richiesta.StatoConteggio);

        if (!TryCreaComposizioneResidua(
                richiesta.NumeroMazzi,
                richiesta.CarteVisibiliDalMescolamento,
                richiesta.CarteRimanentiNelSabot,
                CarteCorrentiVisibili(richiesta.ContestoTurno),
                out ComposizioneSabotBlackjack? composizione,
                out string dettaglioComposizione))
        {
            return CreaFallback(
                fallback,
                MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente,
                dettaglioComposizione);
        }

        CategoriaCartaBlackjack cartaBanco =
            CategoriaCartaBlackjackExtensions.DaRango(richiesta.ContestoTurno.CartaScopertaBanco.Rango);
        bool richiedePeek = cartaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci;
        if (richiedePeek && !richiesta.PeekNegativoConfermato)
        {
            return CreaFallback(
                fallback,
                MotivoFallbackEvBlackjack.PeekNegativoNonConfermato,
                "Contro Asso o carta da dieci il motore esatto richiede la conferma del peek negativo.");
        }

        if (!richiedePeek && richiesta.PeekNegativoConfermato)
        {
            return CreaFallback(
                fallback,
                MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente,
                "Un peek negativo non e applicabile a questa carta scoperta del banco.");
        }

        IReadOnlyList<AzioneGiocatoreBlackjack> azioniConsentite = richiesta.ContestoTurno.AzioniConsentite;
        bool splitRichiesto = azioniConsentite.Contains(AzioneGiocatoreBlackjack.Split);
        bool splitCalcolabile = splitRichiesto &&
            SplitCalcolabileEsattamente(richiesta.ContestoTurno, richiesta.Regole);

        // Restano validi anche quando il solo Split non e calcolabile.
        var valori = new Dictionary<AzioneGiocatoreBlackjack, double>();
        long stati = 0;

        try
        {
            var mano = new ManoProbabilitaBlackjack(
                richiesta.ContestoTurno.CarteGiocatore.Select(
                    carta => CategoriaCartaBlackjackExtensions.DaRango(carta.Rango)),
                idoneaAlBlackjackNaturale: !ManoAttiva(richiesta.ContestoTurno).DerivataDaSplit);
            CondizionamentoPeekBancoBlackjack peek = richiedePeek
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno;

            var richiestaStandard = new RichiestaValoreAttesoGiocatoreBlackjack(
                composizione!,
                mano,
                cartaBanco,
                richiesta.Regole.RegoleBanco,
                peek,
                richiesta.Regole.MoltiplicatoreVincitaBlackjack,
                azioniConsentite.Contains(AzioneGiocatoreBlackjack.DoubleDown),
                azioniConsentite.Contains(AzioneGiocatoreBlackjack.Surrender));
            RisultatoCalcoloValoreAttesoBlackjack standard = _calcolatoreGiocatore.Calcola(
                richiestaStandard,
                configurazione.CreaVincoli(configurazione.MassimoStatiMemorizzati));

            foreach ((AzioneGiocatoreBlackjack azione, double valore) in standard.ValoriAttesi)
            {
                if (azioniConsentite.Contains(azione))
                {
                    valori[azione] = valore;
                }
            }

            stati = standard.StatiContinuazioneMemorizzati + standard.StatiBancoMemorizzatiTotali;

            if (splitRichiesto && !splitCalcolabile)
            {
                return CreaFallback(
                    fallback,
                    MotivoFallbackEvBlackjack.SplitNonSupportatoNelContesto,
                    "Lo Split esatto non rappresenta in sicurezza il contesto corrente (multi-mano, bankroll limitato o resplit di carte valore dieci); viene usata la strategia M10.",
                    valori,
                    stati);
            }

            if (splitRichiesto)
            {
                CategoriaCartaBlackjack categoriaCoppia =
                    CategoriaCartaBlackjackExtensions.DaRango(richiesta.ContestoTurno.CarteGiocatore[0].Rango);
                var richiestaSplit = new RichiestaValoreAttesoSplitBlackjack(
                    composizione!,
                    categoriaCoppia,
                    cartaBanco,
                    richiesta.Regole.RegoleBanco,
                    peek,
                    richiesta.Regole.RaddoppioDopoSplitConsentito,
                    richiesta.Regole.NumeroMassimoManiDopoSplit,
                    resplitAssiConsentito: !richiesta.Regole.UnaCartaSuAssiDivisi,
                    unaCartaDopoSplitAssi: richiesta.Regole.UnaCartaSuAssiDivisi);
                // Le altre azioni hanno la precedenza: allo Split va il budget rimasto, entro il suo limite.
                int budgetSplit = (int)Math.Clamp(
                    configurazione.MassimoStatiMemorizzati - stati,
                    1,
                    ConfigurazioneAdapterEvOsservabileBlackjack.BudgetMassimoStatiSplit);
                RisultatoCalcoloValoreAttesoSplitBlackjack split = _calcolatoreSplit.Calcola(
                    richiestaSplit,
                    configurazione.CreaVincoli(budgetSplit));
                valori[AzioneGiocatoreBlackjack.Split] = split.ValoreAttesoSplit;
                stati = checked(stati + split.StatiMemorizzati + split.StatiBancoMemorizzatiTotali);
            }

            AzioneGiocatoreBlackjack[] mancanti = azioniConsentite
                .Where(azione => !valori.ContainsKey(azione))
                .ToArray();
            if (mancanti.Length > 0)
            {
                return CreaFallback(
                    fallback,
                    MotivoFallbackEvBlackjack.AzioneLegaleNonCalcolata,
                    $"Il motore esatto non ha prodotto EV per: {string.Join(", ", mancanti)}.",
                    valori,
                    stati);
            }

            double massimo = valori.Values.Max();
            AzioneGiocatoreBlackjack[] ottimali = PrioritaSpareggio
                .Where(azione =>
                    valori.TryGetValue(azione, out double valore) &&
                    Math.Abs(valore - massimo) <= CalcolatoreValoreAttesoGiocatoreBlackjack.TolleranzaConfronto)
                .ToArray();
            AzioneGiocatoreBlackjack azioneMigliore = ottimali[0];
            var impronta = new ImprontaInputEvOsservabileBlackjack(
                richiesta.NumeroMazzi,
                richiesta.CarteVisibiliDalMescolamento.Count,
                richiesta.CarteRimanentiNelSabot,
                composizione!.TotaleCarte,
                composizione,
                mano.Carte,
                cartaBanco,
                Array.AsReadOnly(azioniConsentite.ToArray()),
                richiesta.Regole.RegoleBanco.PescaSuSoft17,
                richiesta.PeekNegativoConfermato);

            return new RisultatoConsiglioEvOsservabileBlackjack(
                OrigineConsiglioEvBlackjack.MotoreEsattoM12,
                azioneMigliore,
                fallback.AzioneConsigliata,
                valori,
                ottimali,
                MotivoFallbackEvBlackjack.Nessuno,
                "EV composition-dependent calcolato esclusivamente dalle carte osservate dopo l'ultimo mescolamento.",
                impronta,
                stati);
        }
        catch (BudgetCalcoloProbabilitaSuperatoException eccezione)
        {
            return CreaFallback(fallback, MotivoFallbackEvBlackjack.BudgetSuperato, eccezione.Message, valori, stati);
        }
        catch (OperationCanceledException eccezione)
        {
            return CreaFallback(fallback, MotivoFallbackEvBlackjack.CalcoloAnnullato, eccezione.Message, valori, stati);
        }
        catch (InvalidOperationException eccezione)
        {
            return CreaFallback(fallback, MotivoFallbackEvBlackjack.CalcoloEsattoNonDisponibile, eccezione.Message, valori, stati);
        }
    }

    public RisultatoAssicurazioneEvOsservabileBlackjack ValutaAssicurazione(
        RichiestaAssicurazioneEvOsservabileBlackjack richiesta)
    {
        ArgumentNullException.ThrowIfNull(richiesta);

        SuggerimentoAssicurazioneBlackjack fallback = _assistenteM10.CreaSuggerimentoAssicurazione(
            richiesta.ContestoAssicurazione,
            richiesta.ProfiloFallback,
            richiesta.StatoConteggio);

        IEnumerable<Carta> correnti = richiesta.ContestoAssicurazione.CarteGiocatore
            .Append(richiesta.ContestoAssicurazione.CartaScopertaBanco);
        if (!TryCreaComposizioneResidua(
                richiesta.NumeroMazzi,
                richiesta.CarteVisibiliDalMescolamento,
                richiesta.CarteRimanentiNelSabot,
                correnti,
                out ComposizioneSabotBlackjack? composizione,
                out string dettaglio))
        {
            return new RisultatoAssicurazioneEvOsservabileBlackjack(
                OrigineConsiglioEvBlackjack.StrategiaM10Fallback,
                fallback.AssicurazioneConsigliata,
                fallback.AssicurazioneConsigliata,
                null,
                MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente,
                dettaglio,
                null);
        }

        try
        {
            CategoriaCartaBlackjack cartaBanco = CategoriaCartaBlackjackExtensions.DaRango(
                richiesta.ContestoAssicurazione.CartaScopertaBanco.Rango);
            RisultatoValoreAttesoAssicurazioneBlackjack esatto = _calcolatoreGiocatore.CalcolaAssicurazione(
                composizione!,
                cartaBanco);
            return new RisultatoAssicurazioneEvOsservabileBlackjack(
                OrigineConsiglioEvBlackjack.MotoreEsattoM12,
                esatto.IsFavorevole,
                fallback.AssicurazioneConsigliata,
                esatto,
                MotivoFallbackEvBlackjack.Nessuno,
                "EV dell'assicurazione calcolato prima del peek dalla composizione osservabile.",
                composizione);
        }
        catch (InvalidOperationException eccezione)
        {
            return new RisultatoAssicurazioneEvOsservabileBlackjack(
                OrigineConsiglioEvBlackjack.StrategiaM10Fallback,
                fallback.AssicurazioneConsigliata,
                fallback.AssicurazioneConsigliata,
                null,
                MotivoFallbackEvBlackjack.CalcoloEsattoNonDisponibile,
                eccezione.Message,
                composizione);
        }
    }

    private static RisultatoConsiglioEvOsservabileBlackjack CreaFallback(
        SuggerimentoDecisioneBlackjack fallback,
        MotivoFallbackEvBlackjack motivo,
        string dettaglio,
        IReadOnlyDictionary<AzioneGiocatoreBlackjack, double>? valoriParziali = null,
        long statiMemorizzati = 0) =>
        new(
            OrigineConsiglioEvBlackjack.StrategiaM10Fallback,
            fallback.AzioneConsigliata,
            fallback.AzioneConsigliata,
            valoriParziali ?? new Dictionary<AzioneGiocatoreBlackjack, double>(),
            [fallback.AzioneConsigliata],
            motivo,
            dettaglio,
            null,
            statiMemorizzati);

    private static bool TryCreaComposizioneResidua(
        int numeroMazzi,
        IReadOnlyList<Carta> carteVisibili,
        int carteRimanentiNelSabot,
        IEnumerable<Carta> carteCorrentiRichieste,
        out ComposizioneSabotBlackjack? composizione,
        out string dettaglio)
    {
        Carta[] correnti = carteCorrentiRichieste.ToArray();
        if (!ContieneMultinsieme(carteVisibili, correnti))
        {
            composizione = null;
            dettaglio = "Il registro osservabile non contiene tutte le carte attualmente visibili sul tavolo.";
            return false;
        }

        int totaleIniziale = checked(numeroMazzi * 52);
        int ignoteAttese = checked(carteRimanentiNelSabot + 1);
        if (carteVisibili.Count != totaleIniziale - ignoteAttese)
        {
            composizione = null;
            dettaglio = $"Conteggio osservabile incoerente: visibili={carteVisibili.Count}, attese={totaleIniziale - ignoteAttese}.";
            return false;
        }

        try
        {
            ComposizioneSabotBlackjack corrente = ComposizioneSabotBlackjack.CreaStandard(numeroMazzi);
            foreach (Carta carta in carteVisibili)
            {
                corrente = corrente.Rimuovi(CategoriaCartaBlackjackExtensions.DaRango(carta.Rango));
            }

            if (corrente.TotaleCarte != ignoteAttese)
            {
                composizione = null;
                dettaglio = "La composizione ricostruita non coincide con il numero di carte ignote atteso.";
                return false;
            }

            composizione = corrente;
            dettaglio = string.Empty;
            return true;
        }
        catch (InvalidOperationException eccezione)
        {
            composizione = null;
            dettaglio = $"Il registro contiene piu carte di una categoria di quante ne esistano nel sabot: {eccezione.Message}";
            return false;
        }
    }

    private static IEnumerable<Carta> CarteCorrentiVisibili(ContestoTurnoInterattivoBlackjack contesto) =>
        contesto.Mani.SelectMany(mano => mano.Carte).Append(contesto.CartaScopertaBanco);

    private static RiepilogoManoInCorsoBlackjack ManoAttiva(ContestoTurnoInterattivoBlackjack contesto) =>
        contesto.Mani.Single(mano => mano.Attiva);

    private static bool SplitCalcolabileEsattamente(
        ContestoTurnoInterattivoBlackjack contesto,
        RegoleRoundBlackjack regole)
    {
        bool formaSupportata =
            contesto.NumeroMani == 1 &&
            contesto.Mani.Count == 1 &&
            !ManoAttiva(contesto).DerivataDaSplit &&
            contesto.CarteGiocatore.Count == 2 &&
            contesto.CarteGiocatore[0].Rango == contesto.CarteGiocatore[1].Rango;
        if (!formaSupportata)
        {
            return false;
        }

        bool coppiaValoreDieci = contesto.CarteGiocatore[0].Valore == 10;
        if (coppiaValoreDieci && regole.NumeroMassimoManiDopoSplit > 2)
        {
            // M12 comprime 10/J/Q/K in una categoria: non puo riprodurre il resplit per rango del Core.
            return false;
        }

        int puntateAggiuntiveSplit = regole.NumeroMassimoManiDopoSplit - 1;
        int puntateAggiuntiveDouble = regole.RaddoppioDopoSplitConsentito
            ? regole.NumeroMassimoManiDopoSplit
            : 0;
        decimal esposizioneMassima = checked(
            (puntateAggiuntiveSplit + puntateAggiuntiveDouble) * contesto.PuntataMano);
        return contesto.SaldoDisponibile >= esposizioneMassima;
    }

    private static bool ContieneMultinsieme(
        IReadOnlyList<Carta> contenitore,
        IReadOnlyList<Carta> richieste)
    {
        var conteggi = contenitore
            .GroupBy(carta => carta)
            .ToDictionary(gruppo => gruppo.Key, gruppo => gruppo.Count());

        foreach (Carta carta in richieste)
        {
            if (!conteggi.TryGetValue(carta, out int disponibili) || disponibili == 0)
            {
                return false;
            }

            conteggi[carta] = disponibili - 1;
        }

        return true;
    }
}
