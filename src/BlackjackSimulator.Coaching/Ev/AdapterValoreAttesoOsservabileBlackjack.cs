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
    private readonly CalcolatoreSplitApprossimatoBlackjack _calcolatoreSplitApprossimato = new();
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
            SplitValutabile(richiesta.ContestoTurno, richiesta.Regole);
        bool splitApprossimato = false;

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
                    "Il saldo non copre tutti gli split e i raddoppi possibili, quindi l'EV dello Split non e definito; viene usata la strategia M10.",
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
                (double valoreSplit, long statiSplit, splitApprossimato) = CalcolaSplit(
                    richiesta,
                    richiestaSplit,
                    configurazione,
                    (int)Math.Max(1, configurazione.MassimoStatiMemorizzati - stati));
                valori[AzioneGiocatoreBlackjack.Split] = valoreSplit;
                stati = checked(stati + statiSplit);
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
                splitApprossimato
                    ? OrigineConsiglioEvBlackjack.MotoreConSplitApprossimato
                    : OrigineConsiglioEvBlackjack.MotoreEsattoM12,
                azioneMigliore,
                fallback.AzioneConsigliata,
                valori,
                ottimali,
                MotivoFallbackEvBlackjack.Nessuno,
                splitApprossimato
                    ? "EV calcolati dalle carte osservate dopo l'ultimo mescolamento. Quello dello Split e approssimato: ogni mano e valutata senza sfruttare le carte delle altre."
                    : "EV composition-dependent calcolato esclusivamente dalle carte osservate dopo l'ultimo mescolamento.",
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

    /// <summary>Calcola lo Split in modo esatto se possibile, altrimenti con la stima per mani separate.</summary>
    private (double Valore, long Stati, bool Approssimato) CalcolaSplit(
        RichiestaConsiglioEvOsservabileBlackjack richiesta,
        RichiestaValoreAttesoSplitBlackjack richiestaSplit,
        ConfigurazioneAdapterEvOsservabileBlackjack configurazione,
        int budget)
    {
        if (SplitCalcolabileEsattamente(richiesta.ContestoTurno, richiesta.Regole))
        {
            try
            {
                RisultatoCalcoloValoreAttesoSplitBlackjack esatto = _calcolatoreSplit.Calcola(
                    richiestaSplit,
                    configurazione.CreaVincoli(Math.Min(
                        budget,
                        ConfigurazioneAdapterEvOsservabileBlackjack.BudgetMassimoStatiSplit)));
                return (
                    esatto.ValoreAttesoSplit,
                    checked(esatto.StatiMemorizzati + esatto.StatiBancoMemorizzatiTotali),
                    false);
            }
            catch (BudgetCalcoloProbabilitaSuperatoException)
            {
                // Caso normale con piu mazzi: si passa alla stima.
            }
        }

        // 10, J, Q e K valgono uguale, ma si possono dividere solo a parita di rango.
        Rango rango = richiesta.ContestoTurno.CarteGiocatore[0].Rango;
        int copieStessoRango = (4 * richiesta.NumeroMazzi) -
            richiesta.CarteVisibiliDalMescolamento.Count(carta => carta.Rango == rango);
        RisultatoSplitApprossimatoBlackjack stima = _calcolatoreSplitApprossimato.Calcola(
            richiestaSplit,
            copieStessoRango,
            richiesta.ContestoTurno.NumeroMani,
            configurazione.CreaVincoli(budget));
        return (stima.ValoreAttesoSplit, stima.StatiMemorizzati, true);
    }

    private static bool SplitCalcolabileEsattamente(
        ContestoTurnoInterattivoBlackjack contesto,
        RegoleRoundBlackjack regole) =>
        contesto.NumeroMani == 1 &&
        !ManoAttiva(contesto).DerivataDaSplit &&
        // M12 comprime 10/J/Q/K in una categoria: non puo riprodurre il resplit per rango del Core.
        (contesto.CarteGiocatore[0].Valore != 10 || regole.NumeroMassimoManiDopoSplit == 2);

    private static bool SplitValutabile(
        ContestoTurnoInterattivoBlackjack contesto,
        RegoleRoundBlackjack regole)
    {
        if (contesto.CarteGiocatore.Count != 2 ||
            contesto.CarteGiocatore[0].Rango != contesto.CarteGiocatore[1].Rango ||
            contesto.NumeroMani >= regole.NumeroMassimoManiDopoSplit)
        {
            return false;
        }

        int puntateAggiuntiveSplit = regole.NumeroMassimoManiDopoSplit - contesto.NumeroMani;
        int puntateAggiuntiveDouble = regole.RaddoppioDopoSplitConsentito
            ? puntateAggiuntiveSplit + 1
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
