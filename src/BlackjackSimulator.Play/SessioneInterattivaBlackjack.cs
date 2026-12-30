using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Play;

public sealed class SessioneInterattivaBlackjack
{
    private const int NumeroMassimoDecisioniPerRound = 1000;

    public TrascrizioneSessioneBlackjack Esegui(
        ConfigurazionePartitaInterattivaBlackjack configurazione,
        IInterfacciaPartitaBlackjack interfaccia) =>
        Esegui(configurazione, interfaccia, null);

    public TrascrizioneSessioneBlackjack Esegui(
        ConfigurazionePartitaInterattivaBlackjack configurazione,
        IInterfacciaPartitaBlackjack interfaccia,
        IProviderSupportoEvBlackjack? providerSupportoEv)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        ArgumentNullException.ThrowIfNull(interfaccia);

        var random = new Random(configurazione.Seed);
        var sabot = new Sabot(configurazione.ConfigurazioneSabot);
        var conto = new ContoGiocatoreBlackjack(configurazione.SaldoIniziale);
        var contatore = new ContatoreHiLo();
        var registroVisibili = new RegistroCarteVisibiliSessioneBlackjack();
        var osservatoreCarte = new OsservatoreCarteCompositoSessioneBlackjack(contatore, registroVisibili);
        var assistente = new MotoreAssistenteBlackjack();
        var roundTrascritti = new List<TrascrizioneRoundBlackjack>();
        int mescolamenti = 0;
        sabot.AlRimescolamentoScarti += () =>
        {
            contatore.DimenticaScarti();
            registroVisibili.DimenticaScarti();
            interfaccia.MostraRimescolamentoScarti(sabot.CarteRimanenti);
        };
        bool uscitaRichiesta = false;

        interfaccia.MostraInizioSessione(CreaInformazioniInizio(configurazione));
        Mescola(sabot, random, contatore, registroVisibili, interfaccia, ref mescolamenti);

        while (conto.Saldo > 0m &&
               (!configurazione.NumeroMassimoRound.HasValue ||
                roundTrascritti.Count < configurazione.NumeroMassimoRound.Value))
        {
            bool mescolatoPrimaDelRound = roundTrascritti.Count == 0;
            if (PoliticaMescolamentoBlackjack.DeveMescolare(
                    sabot,
                    PoliticaMescolamentoBlackjack.Riserva(numeroPostazioni: 1)))
            {
                Mescola(sabot, random, contatore, registroVisibili, interfaccia, ref mescolamenti);
                mescolatoPrimaDelRound = true;
            }

            int numeroRound = roundTrascritti.Count + 1;
            decimal puntataPredefinita = Math.Min(configurazione.PuntataPredefinita, conto.Saldo);
            SceltaPuntataInterattivaBlackjack scelta = interfaccia.RichiediPuntata(
                new ContestoPuntataInterattivaBlackjack(
                    numeroRound,
                    conto.Saldo,
                    puntataPredefinita,
                    sabot.CarteRimanenti,
                    mescolatoPrimaDelRound));
            if (scelta.UscitaRichiesta)
            {
                uscitaRichiesta = true;
                break;
            }

            if (!conto.PuoPuntare(scelta.Puntata))
            {
                throw new InvalidOperationException("La puntata restituita dall'interfaccia non e valida per il saldo corrente.");
            }

            decimal saldoPrimaDelRound = conto.Saldo;
            int carteRimanentiPrimaDelRound = sabot.CarteRimanenti;
            var partecipante = new PartecipanteTavoloBlackjack(
                configurazione.NomeGiocatore,
                conto,
                scelta.Puntata);
            var tavolo = new RoundTavoloBlackjack(
                sabot,
                [partecipante],
                configurazione.Regole,
                osservatoreCarte);
            sabot.IniziaRound();
            contatore.IniziaRound();
            registroVisibili.IniziaRound();
            tavolo.Avvia();

            decimal puntataAssicurazione = 0m;
            TrascrizioneDecisioneAssicurazioneBlackjack? decisioneAssicurazione = null;
            FeedbackAssicurazioneBlackjack? feedbackAssicurazione = null;
            // Senza saldo residuo non c'e una scelta da offrire ne da valutare.
            if (tavolo.AssicurazioneDisponibile && conto.Saldo <= 0m)
            {
                tavolo.ChiudiOffertaAssicurazione();
            }
            else if (tavolo.AssicurazioneDisponibile)
            {
                decimal massimoRegole = tavolo.PuntataMassimaAssicurazione(0);
                decimal massimoDisponibile = Math.Min(massimoRegole, conto.Saldo);
                var contestoAssicurazione = new ContestoAssicurazioneInterattivaBlackjack(
                    numeroRound,
                    tavolo.Postazioni[0].Mani[0].Carte.ToArray(),
                    tavolo.CartaScopertaBanco!,
                    scelta.Puntata,
                    massimoDisponibile,
                    conto.Saldo);
                StatoConteggioHiLo statoConteggio = contatore.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali);
                SuggerimentoAssicurazioneBlackjack suggerimentoAssicurazione = CreaSuggerimentoAssicurazione(
                    assistente,
                    providerSupportoEv,
                    configurazione,
                    registroVisibili,
                    sabot.CarteRimanenti,
                    contestoAssicurazione,
                    statoConteggio);
                SuggerimentoAssicurazioneBlackjack? suggerimentoVisibile =
                    configurazione.Assistente.Modalita is ModalitaAssistenteBlackjack.Suggerimento or ModalitaAssistenteBlackjack.Assistito
                        ? suggerimentoAssicurazione
                        : null;
                SceltaAssicurazioneInterattivaBlackjack richiesta = interfaccia.RichiediAssicurazione(
                    contestoAssicurazione,
                    new ContestoAssistenteAssicurazioneBlackjack(
                        configurazione.Assistente.Modalita,
                        configurazione.Assistente.Profilo,
                        suggerimentoVisibile));
                if (richiesta.Importo < 0m || richiesta.Importo > massimoDisponibile)
                {
                    throw new InvalidOperationException("La puntata assicurativa restituita dall'interfaccia non e valida.");
                }

                if (richiesta.Importo > 0m)
                {
                    tavolo.PuntaAssicurazione(0, richiesta.Importo);
                    puntataAssicurazione = richiesta.Importo;
                }

                bool suggerimentoMostrato = configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Assistito ||
                                             (configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                                              richiesta.SuggerimentoRichiesto);
                feedbackAssicurazione = new FeedbackAssicurazioneBlackjack(
                    richiesta.Importo,
                    suggerimentoAssicurazione,
                    suggerimentoMostrato);
                decisioneAssicurazione = new TrascrizioneDecisioneAssicurazioneBlackjack(
                    massimoDisponibile,
                    richiesta.Importo,
                    richiesta.SuggerimentoRichiesto,
                    suggerimentoMostrato,
                    suggerimentoAssicurazione.AssicurazioneConsigliata,
                    suggerimentoAssicurazione.ImportoConsigliato,
                    suggerimentoAssicurazione.Motivazione,
                    suggerimentoAssicurazione.RunningCount,
                    suggerimentoAssicurazione.TrueCount,
                    suggerimentoAssicurazione.TrueCountIntero,
                    feedbackAssicurazione.SceltaConforme,
                    suggerimentoAssicurazione.SupportoEv);

                tavolo.ChiudiOffertaAssicurazione();
            }

            var decisioni = new List<TrascrizioneDecisioneBlackjack>();
            var feedbackDecisioni = new List<FeedbackDecisioneBlackjack>();
            int numeroDecisione = 0;
            while (tavolo.Stato == StatoTavoloBlackjack.TurniGiocatori)
            {
                if (numeroDecisione >= NumeroMassimoDecisioniPerRound)
                {
                    throw new InvalidOperationException("Superato il limite di decisioni del round interattivo.");
                }

                ContestoTurnoInterattivoBlackjack contesto = CreaContestoTurno(
                    tavolo,
                    conto,
                    numeroRound,
                    configurazione.Regole.RegoleRound);
                StatoConteggioHiLo statoConteggio = contatore.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali);
                SuggerimentoDecisioneBlackjack suggerimento = CreaSuggerimentoDecisione(
                    assistente,
                    providerSupportoEv,
                    configurazione,
                    registroVisibili,
                    sabot.CarteRimanenti,
                    contesto,
                    statoConteggio);
                SuggerimentoDecisioneBlackjack? suggerimentoVisibile =
                    configurazione.Assistente.Modalita is ModalitaAssistenteBlackjack.Suggerimento or ModalitaAssistenteBlackjack.Assistito
                        ? suggerimento
                        : null;
                SceltaAzioneInterattivaBlackjack sceltaAzione = interfaccia.RichiediAzione(
                    contesto,
                    new ContestoAssistenteDecisioneBlackjack(
                        configurazione.Assistente.Modalita,
                        configurazione.Assistente.Profilo,
                        suggerimentoVisibile));
                if (!contesto.AzioniConsentite.Contains(sceltaAzione.Azione))
                {
                    throw new InvalidOperationException(
                        $"L'interfaccia ha restituito l'azione non consentita {sceltaAzione.Azione}.");
                }

                numeroDecisione++;
                bool suggerimentoMostrato = configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Assistito ||
                                             (configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                                              sceltaAzione.SuggerimentoRichiesto);
                var feedback = new FeedbackDecisioneBlackjack(
                    numeroDecisione,
                    contesto.IndiceMano,
                    sceltaAzione.Azione,
                    suggerimento,
                    suggerimentoMostrato);
                feedbackDecisioni.Add(feedback);
                decisioni.Add(new TrascrizioneDecisioneBlackjack(
                    numeroDecisione,
                    contesto.IndiceMano,
                    contesto.CarteGiocatore,
                    contesto.TotaleGiocatore,
                    contesto.ManoSoft,
                    contesto.CartaScopertaBanco,
                    contesto.AzioniConsentite,
                    sceltaAzione.Azione,
                    contesto.PuntataMano,
                    contesto.SaldoDisponibile,
                    sabot.CarteRimanenti,
                    contesto.Mani.Select(mano => new TrascrizioneManoVisibileBlackjack(
                        mano.IndiceMano,
                        mano.Carte,
                        mano.Totale,
                        mano.IsSoft,
                        mano.Puntata,
                        mano.Attiva,
                        mano.DerivataDaSplit)),
                    configurazione.Assistente.Modalita,
                    configurazione.Assistente.Profilo,
                    sceltaAzione.SuggerimentoRichiesto,
                    suggerimentoMostrato,
                    suggerimento));

                if (configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Assistito ||
                    (configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                     sceltaAzione.SuggerimentoRichiesto))
                {
                    interfaccia.MostraFeedbackDecisione(feedback);
                }

                tavolo.Esegui(sceltaAzione.Azione);
            }

            TrascrizioneRoundBlackjack trascrizioneRound = CreaTrascrizioneRound(
                tavolo,
                numeroRound,
                mescolatoPrimaDelRound,
                carteRimanentiPrimaDelRound,
                sabot.CarteRimanenti,
                saldoPrimaDelRound,
                scelta.Puntata,
                puntataAssicurazione,
                decisioneAssicurazione,
                decisioni,
                conto.Saldo,
                sabot.ScartiRimescolati);
            roundTrascritti.Add(trascrizioneRound);
            interfaccia.MostraEsitoRound(CreaRiepilogoRound(tavolo, numeroRound, conto.Saldo));

            if (configurazione.Assistente.Modalita == ModalitaAssistenteBlackjack.Esame)
            {
                interfaccia.MostraRevisioneRound(new RiepilogoCoachingRoundBlackjack(
                    numeroRound,
                    configurazione.Assistente.Modalita,
                    Array.AsReadOnly(feedbackDecisioni.ToArray()),
                    feedbackAssicurazione));
            }

            bool limiteRaggiunto = configurazione.NumeroMassimoRound.HasValue &&
                                   roundTrascritti.Count >= configurazione.NumeroMassimoRound.Value;
            if (conto.Saldo <= 0m || limiteRaggiunto)
            {
                break;
            }

            if (!interfaccia.RichiediNuovoRound(numeroRound + 1, conto.Saldo))
            {
                uscitaRichiesta = true;
                break;
            }
        }

        bool saldoEsaurito = conto.Saldo <= 0m;
        bool limiteRoundRaggiunto = configurazione.NumeroMassimoRound.HasValue &&
                                    roundTrascritti.Count >= configurazione.NumeroMassimoRound.Value;
        var riepilogoFine = new RiepilogoFineSessioneBlackjack(
            roundTrascritti.Count,
            mescolamenti,
            configurazione.SaldoIniziale,
            conto.Saldo,
            conto.VariazioneNetta,
            uscitaRichiesta,
            saldoEsaurito,
            limiteRoundRaggiunto);
        interfaccia.MostraFineSessione(riepilogoFine);

        return new TrascrizioneSessioneBlackjack(
            configurazione.NomeGiocatore,
            configurazione.Seed,
            configurazione.ConfigurazioneSabot.NumeroMazzi,
            configurazione.ConfigurazioneSabot.Penetrazione,
            CreaTrascrizioneRegole(configurazione.Regole),
            configurazione.Assistente.Modalita,
            configurazione.Assistente.Profilo,
            configurazione.SaldoIniziale,
            conto.Saldo,
            mescolamenti,
            uscitaRichiesta,
            roundTrascritti);
    }

    private static SuggerimentoDecisioneBlackjack CreaSuggerimentoDecisione(
        MotoreAssistenteBlackjack assistente,
        IProviderSupportoEvBlackjack? providerSupportoEv,
        ConfigurazionePartitaInterattivaBlackjack configurazione,
        RegistroCarteVisibiliSessioneBlackjack registroVisibili,
        int carteRimanentiNelSabot,
        ContestoTurnoInterattivoBlackjack contesto,
        StatoConteggioHiLo statoConteggio)
    {
        ProfiloAssistenteBlackjack profiloFallback = ProfiloFallback(configurazione.Assistente.Profilo);
        SuggerimentoDecisioneBlackjack riferimentoM10 = assistente.CreaSuggerimento(
            contesto,
            profiloFallback,
            statoConteggio);
        if (configurazione.Assistente.Profilo != ProfiloAssistenteBlackjack.ValoreAttesoEsatto)
        {
            return riferimentoM10;
        }

        SupportoEvDecisioneBlackjack supporto = providerSupportoEv?.ValutaDecisione(
            new RichiestaSupportoEvDecisioneBlackjack(
                configurazione.ConfigurazioneSabot.NumeroMazzi,
                registroVisibili.CreaSnapshot(),
                carteRimanentiNelSabot,
                contesto,
                configurazione.Regole.RegoleRound,
                profiloFallback,
                statoConteggio,
                RichiedePeek(contesto.CartaScopertaBanco)))
            ?? SupportoEvDecisioneBlackjack.ProviderAssente(riferimentoM10.AzioneConsigliata);

        string motivazione = supporto.EvDisponibile
            ? $"Il motore EV, sulla composizione osservabile residua, indica {supporto.AzioneConsigliata}. {supporto.Dettaglio}"
            : $"EV esatto non disponibile: {supporto.Dettaglio} Riferimento M10: {riferimentoM10.Motivazione}";
        return riferimentoM10 with
        {
            AzioneConsigliata = supporto.AzioneConsigliata,
            DeviazioneHiLoApplicata = false,
            Motivazione = motivazione,
            RunningCount = null,
            TrueCount = null,
            TrueCountIntero = null,
            SupportoEv = supporto
        };
    }

    private static SuggerimentoAssicurazioneBlackjack CreaSuggerimentoAssicurazione(
        MotoreAssistenteBlackjack assistente,
        IProviderSupportoEvBlackjack? providerSupportoEv,
        ConfigurazionePartitaInterattivaBlackjack configurazione,
        RegistroCarteVisibiliSessioneBlackjack registroVisibili,
        int carteRimanentiNelSabot,
        ContestoAssicurazioneInterattivaBlackjack contesto,
        StatoConteggioHiLo statoConteggio)
    {
        ProfiloAssistenteBlackjack profiloFallback = ProfiloFallback(configurazione.Assistente.Profilo);
        SuggerimentoAssicurazioneBlackjack riferimentoM10 = assistente.CreaSuggerimentoAssicurazione(
            contesto,
            profiloFallback,
            statoConteggio);
        if (configurazione.Assistente.Profilo != ProfiloAssistenteBlackjack.ValoreAttesoEsatto)
        {
            return riferimentoM10;
        }

        SupportoEvAssicurazioneBlackjack supporto = providerSupportoEv?.ValutaAssicurazione(
            new RichiestaSupportoEvAssicurazioneBlackjack(
                configurazione.ConfigurazioneSabot.NumeroMazzi,
                registroVisibili.CreaSnapshot(),
                carteRimanentiNelSabot,
                contesto,
                profiloFallback,
                statoConteggio))
            ?? SupportoEvAssicurazioneBlackjack.ProviderAssente(riferimentoM10.AssicurazioneConsigliata);
        string motivazione = supporto.EvDisponibile
            ? $"Il calcolo esatto pre-peek indica {(supporto.AssicurazioneConsigliata ? "di assicurarsi" : "di non assicurarsi")}. {supporto.Dettaglio}"
            : $"EV assicurazione non disponibile: {supporto.Dettaglio} Riferimento M10: {riferimentoM10.Motivazione}";
        return riferimentoM10 with
        {
            AssicurazioneConsigliata = supporto.AssicurazioneConsigliata,
            ImportoConsigliato = supporto.AssicurazioneConsigliata ? contesto.PuntataMassima : 0m,
            Motivazione = motivazione,
            RunningCount = null,
            TrueCount = null,
            TrueCountIntero = null,
            SupportoEv = supporto
        };
    }

    private static ProfiloAssistenteBlackjack ProfiloFallback(ProfiloAssistenteBlackjack profilo) =>
        profilo == ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo
            ? profilo
            : ProfiloAssistenteBlackjack.StrategiaBase;

    private static bool RichiedePeek(Carta carta) => carta.Rango is
        Rango.Asso or Rango.Dieci or Rango.Fante or Rango.Donna or Rango.Re;

    private static InformazioniInizioSessioneBlackjack CreaInformazioniInizio(
        ConfigurazionePartitaInterattivaBlackjack configurazione) =>
        new(
            configurazione.NomeGiocatore,
            configurazione.Seed,
            configurazione.ConfigurazioneSabot.NumeroMazzi,
            configurazione.ConfigurazioneSabot.Penetrazione,
            configurazione.SaldoIniziale,
            configurazione.PuntataPredefinita,
            configurazione.Regole.RegoleRound.RegoleBanco.PescaSuSoft17 ? "H17" : "S17",
            configurazione.Regole.RegoleRound.MoltiplicatoreVincitaBlackjack,
            configurazione.Regole.RegoleRound.RaddoppioConsentito,
            configurazione.Regole.RegoleRound.SplitConsentito,
            configurazione.Regole.RegoleRound.ResaTardivaConsentita,
            configurazione.Regole.RegoleRound.NumeroMassimoManiDopoSplit,
            configurazione.Assistente.Modalita,
            configurazione.Assistente.Profilo);

    private static ContestoTurnoInterattivoBlackjack CreaContestoTurno(
        RoundTavoloBlackjack tavolo,
        ContoGiocatoreBlackjack conto,
        int numeroRound,
        RegoleRoundBlackjack regole)
    {
        PostazioneTavoloBlackjack postazione = tavolo.PostazioneAttiva
            ?? throw new InvalidOperationException("Postazione attiva non disponibile.");
        ManoGiocatoreBlackjack mano = tavolo.ManoAttiva
            ?? throw new InvalidOperationException("Mano attiva non disponibile.");
        int indiceMano = tavolo.IndiceManoAttiva
            ?? throw new InvalidOperationException("Indice della mano attiva non disponibile.");
        var mani = postazione.Mani.Select((elemento, indice) =>
            new RiepilogoManoInCorsoBlackjack(
                indice,
                elemento.Carte.ToArray(),
                elemento.TotaleMigliore,
                elemento.IsSoft,
                elemento.Puntata,
                indice == indiceMano,
                elemento.DerivataDaSplit)).ToArray();

        return new ContestoTurnoInterattivoBlackjack(
            numeroRound,
            indiceMano,
            postazione.Mani.Count,
            mano.Carte.ToArray(),
            mano.TotaleMigliore,
            mano.IsSoft,
            tavolo.CartaScopertaBanco!,
            tavolo.AzioniConsentite.ToArray(),
            mano.Puntata,
            conto.Saldo,
            Array.AsReadOnly(mani),
            regole.RegoleBanco.PescaSuSoft17,
            regole.RaddoppioDopoSplitConsentito);
    }

    private static TrascrizioneRoundBlackjack CreaTrascrizioneRound(
        RoundTavoloBlackjack tavolo,
        int numeroRound,
        bool mescolatoPrimaDelRound,
        int carteRimanentiPrimaDelRound,
        int carteRimanentiDopoIlRound,
        decimal saldoPrimaDelRound,
        decimal puntataIniziale,
        decimal puntataAssicurazione,
        TrascrizioneDecisioneAssicurazioneBlackjack? decisioneAssicurazione,
        IEnumerable<TrascrizioneDecisioneBlackjack> decisioni,
        decimal saldoDopoIlRound,
        bool scartiRimescolati)
    {
        RisultatoTavoloBlackjack risultatoTavolo = tavolo.Risultato
            ?? throw new InvalidOperationException("Il tavolo interattivo non ha prodotto un risultato.");
        RisultatoPostazioneTavoloBlackjack risultato = risultatoTavolo.RisultatiPostazioni[0];
        PostazioneTavoloBlackjack postazione = tavolo.Postazioni[0];
        var mani = postazione.Mani.Select((mano, indice) =>
        {
            RisultatoManoBlackjack risultatoMano = mano.Risultato
                ?? throw new InvalidOperationException("Risultato della mano non disponibile.");
            return new TrascrizioneManoFinaleBlackjack(
                indice,
                mano.Carte.ToArray(),
                mano.TotaleMigliore,
                mano.IsSoft,
                mano.Puntata,
                risultatoMano.Esito,
                risultatoMano.Causa,
                risultatoMano.RestituzioneAlGiocatore,
                risultatoMano.VariazioneNettaGiocatore);
        }).ToArray();

        return new TrascrizioneRoundBlackjack(
            numeroRound,
            mescolatoPrimaDelRound,
            carteRimanentiPrimaDelRound,
            carteRimanentiDopoIlRound,
            saldoPrimaDelRound,
            puntataIniziale,
            puntataAssicurazione,
            decisioneAssicurazione,
            decisioni,
            mani,
            tavolo.CarteBanco.ToArray(),
            tavolo.TotaleBanco,
            CalcolaBancoSoft(tavolo.CarteBanco),
            tavolo.BancoHaBlackjack,
            tavolo.BancoSballato,
            risultato.RisultatoPrincipale.Esito,
            risultato.RisultatoPrincipale.Causa,
            risultato.TotalePuntato,
            risultato.RestituzioneTotale,
            risultato.VariazioneNettaGiocatore,
            saldoDopoIlRound,
            scartiRimescolati);
    }

    private static RiepilogoRoundInterattivoBlackjack CreaRiepilogoRound(
        RoundTavoloBlackjack tavolo,
        int numeroRound,
        decimal saldoFinale)
    {
        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato?.RisultatiPostazioni[0]
            ?? throw new InvalidOperationException("Risultato della postazione non disponibile.");
        PostazioneTavoloBlackjack postazione = tavolo.Postazioni[0];
        RisultatoPuntataCasinoBlackjack assicurazione = risultato.RisultatiAggiuntivi
            .Single(item => item.Categoria == CategoriaPuntataCasinoBlackjack.Assicurazione);
        var mani = postazione.Mani.Select((mano, indice) =>
        {
            RisultatoManoBlackjack risultatoMano = mano.Risultato
                ?? throw new InvalidOperationException("Risultato della mano non disponibile.");
            return new RiepilogoManoTerminataBlackjack(
                indice,
                mano.Carte.ToArray(),
                mano.TotaleMigliore,
                mano.IsSoft,
                mano.Puntata,
                risultatoMano.Esito,
                risultatoMano.Causa,
                risultatoMano.RestituzioneAlGiocatore,
                risultatoMano.VariazioneNettaGiocatore);
        }).ToArray();

        return new RiepilogoRoundInterattivoBlackjack(
            numeroRound,
            tavolo.CarteBanco.ToArray(),
            tavolo.TotaleBanco,
            CalcolaBancoSoft(tavolo.CarteBanco),
            tavolo.BancoHaBlackjack,
            tavolo.BancoSballato,
            Array.AsReadOnly(mani),
            assicurazione.Puntata,
            assicurazione.VariazioneNettaGiocatore,
            risultato.TotalePuntato,
            risultato.RestituzioneTotale,
            risultato.VariazioneNettaGiocatore,
            saldoFinale);
    }

    private static TrascrizioneRegoleBlackjack CreaTrascrizioneRegole(RegoleCasinoBlackjack regole) =>
        new(
            regole.RegoleRound.RegoleBanco.PescaSuSoft17,
            regole.RegoleRound.MoltiplicatoreVincitaBlackjack,
            regole.RegoleRound.RaddoppioConsentito,
            regole.RegoleRound.RaddoppioDopoSplitConsentito,
            regole.RegoleRound.SplitConsentito,
            regole.RegoleRound.NumeroMassimoManiDopoSplit,
            regole.RegoleRound.UnaCartaSuAssiDivisi,
            regole.RegoleRound.ResaTardivaConsentita,
            regole.AssicurazioneConsentita,
            regole.FrazioneMassimaAssicurazione,
            regole.MoltiplicatoreProfittoAssicurazione);

    private static bool CalcolaBancoSoft(IEnumerable<Carta> carte)
    {
        var mano = new ManoBlackjack();
        foreach (Carta carta in carte)
        {
            mano.Aggiungi(carta);
        }

        return mano.IsSoft;
    }

    private static void Mescola(
        Sabot sabot,
        Random random,
        ContatoreHiLo contatore,
        RegistroCarteVisibiliSessioneBlackjack registroVisibili,
        IInterfacciaPartitaBlackjack interfaccia,
        ref int mescolamenti)
    {
        sabot.Mescola(random);
        contatore.Reset();
        registroVisibili.Reset();
        mescolamenti++;
        interfaccia.MostraMescolamento(mescolamenti, sabot.CarteTotali);
    }

    private sealed class RegistroCarteVisibiliSessioneBlackjack : IOsservatoreCarteBlackjack
    {
        private readonly List<Carta> _carte = [];
        private int _scarti;

        public void CartaDiventataVisibile(Carta carta)
        {
            ArgumentNullException.ThrowIfNull(carta);
            _carte.Add(carta);
        }

        public IReadOnlyList<Carta> CreaSnapshot() => Array.AsReadOnly(_carte.ToArray());

        public void Reset()
        {
            _carte.Clear();
            _scarti = 0;
        }

        public void IniziaRound() => _scarti = _carte.Count;

        public void DimenticaScarti()
        {
            _carte.RemoveRange(0, _scarti);
            _scarti = 0;
        }
    }

    private sealed class OsservatoreCarteCompositoSessioneBlackjack : IOsservatoreCarteBlackjack
    {
        private readonly IOsservatoreCarteBlackjack[] _osservatori;

        public OsservatoreCarteCompositoSessioneBlackjack(params IOsservatoreCarteBlackjack[] osservatori) =>
            _osservatori = osservatori;

        public void CartaDiventataVisibile(Carta carta)
        {
            foreach (IOsservatoreCarteBlackjack osservatore in _osservatori)
            {
                osservatore.CartaDiventataVisibile(carta);
            }
        }
    }
}
