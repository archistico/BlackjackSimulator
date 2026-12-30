using System.Globalization;
using System.Text;
using BlackjackSimulator.Coaching.Ev;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;
using BlackjackSimulator.Reporting;
using BlackjackSimulator.Play;
using BlackjackSimulator.Training;

namespace BlackjackSimulator.ConsoleApp;

internal static class Program
{
    public static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            OpzioniConsole opzioni = OpzioniConsole.Parse(args);
            if (opzioni.MostraAiuto)
            {
                string testoAiuto = opzioni.ArgomentoAiuto is null
                    ? AiutoConsole.CreaTesto(Environment.NewLine)
                    : AiutoConsole.CreaTestoArgomento(opzioni.ArgomentoAiuto, Environment.NewLine);
                Console.WriteLine(testoAiuto);
                return 0;
            }

            if (opzioni.MostraPreset)
            {
                Console.WriteLine("PRESET DIDATTICI");
                Console.WriteLine(CatalogoPresetBlackjack.CreaTesto(Environment.NewLine));
                return 0;
            }

            if (opzioni.ModalitaTui)
            {
                SceltaAvvioTui scelta = ApplicazioneTuiBlackjack.Esegui(opzioni);
                if (scelta == SceltaAvvioTui.Esci)
                {
                    return 0;
                }

                opzioni = opzioni with { ModalitaTui = false };
            }

            if (opzioni.JollyPerMazzo != 0)
            {
                throw new ArgumentException("Il Blackjack standard richiede --jolly 0.");
            }

            ConfigurazioneSabot configurazione = ConfigurazioneSabot.BlackjackStandard(
                opzioni.NumeroMazzi,
                opzioni.Penetrazione);
            configurazione.Valida();

            int seed = opzioni.Seed ?? Random.Shared.Next();
            RegoleBancoBlackjack regoleBanco = opzioni.BancoPescaSuSoft17
                ? RegoleBancoBlackjack.PescaSuSoft17Attivo()
                : RegoleBancoBlackjack.StaSuSoft17();
            var regoleRound = new RegoleRoundBlackjack(
                regoleBanco,
                opzioni.MoltiplicatoreBlackjack,
                raddoppioConsentito: opzioni.RaddoppioConsentito,
                raddoppioDopoSplitConsentito: opzioni.RaddoppioConsentito,
                splitConsentito: opzioni.SplitConsentito,
                numeroMassimoManiDopoSplit: opzioni.NumeroMassimoMani,
                unaCartaSuAssiDivisi: true,
                resaTardivaConsentita: opzioni.ResaConsentita);
            IStrategiaGiocoBlackjack strategia = CreaStrategia(opzioni.Strategia, seed);

            if (opzioni.ModalitaGioco)
            {
                EseguiPartitaInterattiva(opzioni, seed);
                return 0;
            }

            if (opzioni.CartellaReport is not null)
            {
                EseguiReportDidattico(configurazione, regoleRound, opzioni, seed);
                return 0;
            }

            if (opzioni.ModalitaCasino)
            {
                EseguiSessioneCasino(configurazione, regoleRound, opzioni, seed);
                return 0;
            }

            if (opzioni.ModalitaSessione)
            {
                EseguiSessione(configurazione, regoleRound, opzioni, seed, strategia);
                return 0;
            }

            var sabot = new Sabot(configurazione);
            sabot.Mescola(new Random(seed));
            var conto = new ContoGiocatoreBlackjack(opzioni.SaldoIniziale);
            var round = new RoundBlackjack(sabot, conto, regoleRound);

            StampaIntestazione(configurazione, sabot, seed, regoleRound, opzioni, strategia);
            EseguiRoundDimostrativo(round, conto, opzioni.Puntata, strategia);
            StampaAnteprima(sabot, opzioni.CarteDaMostrare);
            return 0;
        }
        catch (Exception eccezione) when (
            eccezione is ArgumentException or InvalidOperationException or OverflowException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Errore: {eccezione.Message}");
            Console.Error.WriteLine("Usare --help per visualizzare le opzioni disponibili.");
            return 1;
        }
    }

    private static void EseguiPartitaInterattiva(OpzioniConsole opzioni, int seedPredefinito)
    {
        ConfigurazionePartitaInterattivaBlackjack? configurazione =
            ConfiguratorePartitaConsole.Configura(opzioni, seedPredefinito);
        if (configurazione is null)
        {
            Console.WriteLine("Partita annullata.");
            return;
        }

        var interfaccia = new ConsoleInterfacciaPartitaBlackjack();
        IProviderSupportoEvBlackjack? providerEv =
            configurazione.Assistente.Profilo == ProfiloAssistenteBlackjack.ValoreAttesoEsatto
                ? new ProviderSupportoEvOsservabileBlackjack()
                : null;
        TrascrizioneSessioneBlackjack trascrizione =
            new SessioneInterattivaBlackjack().Esegui(configurazione, interfaccia, providerEv);

        if (opzioni.PercorsoTrascrizione is not null)
        {
            EsportatoreTrascrizioneJsonBlackjack.Scrivi(opzioni.PercorsoTrascrizione, trascrizione);
            Console.WriteLine();
            Console.WriteLine($"Trascrizione JSON scritta in: {Path.GetFullPath(opzioni.PercorsoTrascrizione)}");
        }

        ValutazioneSessioneBlackjack valutazione = new ValutatoreSessioneBlackjack().Valuta(
            trascrizione,
            opzioni.MassimoEserciziAllenamento);
        ConsoleValutazioneSessioneBlackjack.Mostra(valutazione);

        if (opzioni.PercorsoValutazioneJson is not null)
        {
            EsportatoreValutazioneJsonBlackjack.Scrivi(opzioni.PercorsoValutazioneJson, valutazione);
            Console.WriteLine();
            Console.WriteLine(
                $"Valutazione JSON scritta in: {Path.GetFullPath(opzioni.PercorsoValutazioneJson)}");
        }

        if (opzioni.PercorsoValutazioneCsv is not null)
        {
            PercorsiEsportazioneCsvValutazioneBlackjack percorsi =
                EsportatoreValutazioneCsvBlackjack.Scrivi(opzioni.PercorsoValutazioneCsv, valutazione);
            Console.WriteLine();
            Console.WriteLine($"Decisioni CSV: {percorsi.Decisioni}");
            Console.WriteLine($"Riepilogo CSV: {percorsi.Riepilogo}");
        }

        if (opzioni.AllenamentoErrori)
        {
            if (valutazione.SituazioniAllenamento.Count == 0)
            {
                Console.WriteLine();
                Console.WriteLine("Nessun errore disponibile per l'allenamento mirato.");
            }
            else
            {
                new SessioneAllenamentoBlackjack().Esegui(
                    valutazione.SituazioniAllenamento,
                    new ConsoleInterfacciaAllenamentoBlackjack());
            }
        }
    }

    private static void EseguiReportDidattico(
        ConfigurazioneSabot configurazioneSabot,
        RegoleRoundBlackjack regoleRound,
        OpzioniConsole opzioni,
        int seed)
    {
        string cartellaReport = opzioni.CartellaReport
            ?? throw new InvalidOperationException("La cartella del report non e stata specificata.");
        EsportatoreReportDidattico.VerificaDestinazione(cartellaReport);

        int numeroRound = opzioni.NumeroRound == 1 ? 10_000 : opzioni.NumeroRound;
        var sessione = new ConfigurazioneSessioneBlackjack(
            numeroRound,
            seed,
            configurazioneSabot,
            regoleRound,
            opzioni.LivelloConfidenza);
        TipoStrategiaReportDidattico tipoStrategia = opzioni.Strategia switch
        {
            TipoStrategiaConsole.Base => TipoStrategiaReportDidattico.Base,
            TipoStrategiaConsole.Ingenua => TipoStrategiaReportDidattico.Ingenua,
            TipoStrategiaConsole.Casuale => TipoStrategiaReportDidattico.Casuale,
            TipoStrategiaConsole.Conteggio => TipoStrategiaReportDidattico.ConteggioHiLo,
            _ => throw new ArgumentOutOfRangeException(nameof(opzioni.Strategia))
        };
        decimal puntataPerfectPairs = opzioni.PuntataPerfectPairsSpecificata
            ? opzioni.PuntataPerfectPairs
            : 1m;
        decimal puntataVentunoPiuTre = opzioni.PuntataVentunoPiuTreSpecificata
            ? opzioni.PuntataVentunoPiuTre
            : 1m;
        var configurazione = new ConfigurazioneReportDidattico(
            sessione,
            tipoStrategia,
            opzioni.Puntata,
            opzioni.UnitaMassimeSpread,
            opzioni.NumeroSessioniReport,
            opzioni.RoundPerSessioneReport,
            opzioni.MassimoPuntiReport,
            opzioni.NumeroGiocatori,
            puntataPerfectPairs,
            puntataVentunoPiuTre);

        Console.WriteLine("BLACKJACK PROBABILITY SIMULATOR - M8 REPORT DIDATTICO");
        Console.WriteLine(new string('=', 76));
        Console.WriteLine($"Generazione dataset: {numeroRound} round principali, " +
                          $"{opzioni.NumeroSessioniReport} sessioni da {opzioni.RoundPerSessioneReport} round.");
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(configurazione);
        EsportatoreReportDidattico.Scrivi(cartellaReport, dataset);
        string percorso = Path.GetFullPath(cartellaReport);
        Console.WriteLine($"Report creato in: {percorso}");
        Console.WriteLine($"Aprire: {Path.Combine(percorso, "index.html")}");
        Console.WriteLine($"Profitto giocatore osservato: {FormattaImportoConSegno(dataset.SessionePrincipale.ProfittoGiocatore)}");
        Console.WriteLine($"RTP / margine banco sul totale puntato: {dataset.SessionePrincipale.Rtp:P4} / {dataset.SessionePrincipale.MargineBancoOsservato:P4}");
        Console.WriteLine($"Margine banco per puntata iniziale: {dataset.SessionePrincipale.MargineBancoPerPuntataIniziale:P4}");
    }

    private static void EseguiSessioneCasino(
        ConfigurazioneSabot configurazioneSabot,
        RegoleRoundBlackjack regoleRound,
        OpzioniConsole opzioni,
        int seed)
    {
        var regoleCasino = RegoleCasinoBlackjack.DidatticheStandard(regoleRound);
        IStrategiaAssicurazioneBlackjack strategiaAssicurazione = opzioni.Assicurazione switch
        {
            TipoAssicurazioneConsole.Mai => new StrategiaAssicurazioneMaiBlackjack(),
            TipoAssicurazioneConsole.Sempre => new StrategiaAssicurazioneSempreBlackjack(),
            TipoAssicurazioneConsole.Conteggio => new StrategiaAssicurazioneHiLoBlackjack(),
            _ => throw new ArgumentOutOfRangeException(nameof(opzioni.Assicurazione))
        };

        var giocatori = new List<ConfigurazioneGiocatoreCasinoBlackjack>(opzioni.NumeroGiocatori);
        for (int indice = 0; indice < opzioni.NumeroGiocatori; indice++)
        {
            IStrategiaGiocoBlackjack strategiaGioco = CreaStrategia(
                opzioni.Strategia,
                seed ^ ((indice + 1) * 7919));
            IStrategiaPuntataBlackjack strategiaPuntata = strategiaGioco is StrategiaConteggioHiLoBlackjack
                ? new StrategiaPuntataSpreadHiLoBlackjack(opzioni.Puntata, opzioni.UnitaMassimeSpread)
                : new StrategiaPuntataFissaBlackjack(opzioni.Puntata);
            giocatori.Add(new ConfigurazioneGiocatoreCasinoBlackjack(
                $"Giocatore {indice + 1}",
                strategiaGioco,
                strategiaPuntata,
                strategiaAssicurazione,
                opzioni.PuntataPerfectPairs,
                opzioni.PuntataVentunoPiuTre));
        }

        var configurazione = new ConfigurazioneSessioneCasinoBlackjack(
            opzioni.NumeroRound,
            seed,
            configurazioneSabot,
            regoleCasino,
            giocatori,
            opzioni.LivelloConfidenza);
        RisultatoSessioneCasinoBlackjack risultato =
            new RunnerSessioneCasinoBlackjack().Esegui(configurazione);

        StampaRiepilogoCasino(risultato, regoleCasino);
        if (opzioni.PercorsoCsv is not null)
        {
            EsportatoreCsvCasinoBlackjack.Scrivi(opzioni.PercorsoCsv, risultato);
            Console.WriteLine();
            Console.WriteLine($"CSV casino scritto in: {Path.GetFullPath(opzioni.PercorsoCsv)}");
        }
    }

    private static void StampaRiepilogoCasino(
        RisultatoSessioneCasinoBlackjack risultato,
        RegoleCasinoBlackjack regole)
    {
        Console.WriteLine("BLACKJACK PROBABILITY SIMULATOR - M8 CASINO E SIDE BET");
        Console.WriteLine(new string('=', 76));
        Console.WriteLine($"Tavolo: {risultato.Giocatori.Count} giocatori, {risultato.NumeroMazzi} mazzi, " +
                          $"{(regole.RegoleRound.RegoleBanco.PescaSuSoft17 ? "H17" : "S17")}");
        Console.WriteLine($"Round / mescolamenti:      {risultato.RoundGiocati} / {risultato.NumeroMescolamenti}");
        Console.WriteLine(PresentatoreDashboardTuiBlackjack.DescriviPenetrazione(
            risultato.PenetrazioneEffettivaMedia,
            risultato.MescolamentiAnticipati, risultato.RimescolamentiScarti));
        Console.WriteLine($"Totale puntato:            {FormattaImporto(risultato.TotalePuntato)}");
        Console.WriteLine($"Profitto casino:           {FormattaImportoConSegno(risultato.ProfittoCasino)}");
        Console.WriteLine("Margini riferiti al totale puntato, salvo diversa indicazione.");
        Console.WriteLine($"RTP / margine casino:      {risultato.RtpComplessivo:P4} / {risultato.MargineCasinoComplessivo:P4}");
        Console.WriteLine($"Margine principale:        {risultato.Margine(CategoriaPuntataCasinoBlackjack.Principale):P4}");
        Console.WriteLine($"  per puntata iniziale:    {risultato.MarginePrincipalePerPuntataIniziale:P4}");
        Console.WriteLine($"Margine assicurazione:     {risultato.Margine(CategoriaPuntataCasinoBlackjack.Assicurazione):P4}");
        Console.WriteLine($"Margine Perfect Pairs:     {risultato.Margine(CategoriaPuntataCasinoBlackjack.PerfectPairs):P4}");
        Console.WriteLine($"Margine 21+3:              {risultato.Margine(CategoriaPuntataCasinoBlackjack.VentunoPiuTre):P4}");
        Console.WriteLine($"Media profitto/round:       {risultato.MediaProfittoCasinoPerRound:0.0000}");
        Console.WriteLine($"Dev. std. profitto/round:  {risultato.DeviazioneStandardProfittoCasinoPerRound:0.0000}");
        Console.WriteLine($"IC {risultato.IntervalloConfidenzaMedia.Livello:P0} media casino:       " +
                          $"[{risultato.IntervalloConfidenzaMedia.LimiteInferiore:0.0000}, " +
                          $"{risultato.IntervalloConfidenzaMedia.LimiteSuperiore:0.0000}]");
        Console.WriteLine($"True count medio puntata:  {risultato.TrueCountMedioAllaPuntata:0.000}");
        Console.WriteLine($"Seed:                      {risultato.Seed}");

        foreach (RisultatoGiocatoreCasinoBlackjack giocatore in risultato.Giocatori)
        {
            Console.WriteLine();
            Console.WriteLine($"{giocatore.Nome}: {giocatore.StrategiaGioco}");
            Console.WriteLine($"  Mani vinte/perse/push:   {giocatore.Vittorie}/{giocatore.Perdite}/{giocatore.Push}");
            Console.WriteLine($"  Profitto giocatore:      {FormattaImportoConSegno(giocatore.ProfittoGiocatore)}");
            Console.WriteLine($"  RTP:                     {giocatore.Rtp:P4}");
            Console.WriteLine($"  Assicurazioni giocate/vinte: {giocatore.AssicurazioniGiocate}/{giocatore.AssicurazioniVinte}");
            Console.WriteLine($"  PP vinte / 21+3 vinte:   {giocatore.PerfectPairsVinte}/{giocatore.VentunoPiuTreVinte}");
        }
    }

    private static void EseguiSessione(
        ConfigurazioneSabot configurazioneSabot,
        RegoleRoundBlackjack regoleRound,
        OpzioniConsole opzioni,
        int seed,
        IStrategiaGiocoBlackjack strategia)
    {
        var configurazioneSessione = new ConfigurazioneSessioneBlackjack(
            opzioni.NumeroRound,
            seed,
            configurazioneSabot,
            regoleRound,
            opzioni.LivelloConfidenza);
        IStrategiaPuntataBlackjack strategiaPuntata =
            strategia is StrategiaConteggioHiLoBlackjack
                ? new StrategiaPuntataSpreadHiLoBlackjack(
                    opzioni.Puntata,
                    opzioni.UnitaMassimeSpread)
                : new StrategiaPuntataFissaBlackjack(opzioni.Puntata);

        IReadOnlyList<RisultatoSessioneBlackjack> risultati;
        if (opzioni.ConfrontaNumeroMazzi)
        {
            risultati = ConfrontoNumeroMazziBlackjack.Esegui(
                opzioni.NumeroRound,
                seed,
                configurazioneSabot.Penetrazione,
                regoleRound,
                opzioni.Puntata,
                opzioni.UnitaMassimeSpread,
                opzioni.LivelloConfidenza);
        }
        else if (opzioni.ConfrontaConteggio)
        {
            risultati = ConfrontoConteggioBlackjack.Esegui(
                configurazioneSessione,
                opzioni.Puntata,
                opzioni.UnitaMassimeSpread);
        }
        else if (opzioni.ConfrontaStrategie)
        {
            risultati = ConfrontoStrategieBlackjack.Esegui(
                configurazioneSessione,
                new StrategiaPuntataFissaBlackjack(opzioni.Puntata));
        }
        else
        {
            risultati =
            [
                new RunnerSessioneBlackjack().Esegui(
                    configurazioneSessione,
                    strategia,
                    strategiaPuntata)
            ];
        }

        StampaRiepiloghiSessione(configurazioneSabot, regoleRound, risultati);

        if (opzioni.PercorsoCsv is not null)
        {
            EsportatoreCsvSessioniBlackjack.Scrivi(opzioni.PercorsoCsv, risultati);
            Console.WriteLine();
            Console.WriteLine($"CSV scritto in: {Path.GetFullPath(opzioni.PercorsoCsv)}");
        }
    }

    private static void StampaRiepiloghiSessione(
        ConfigurazioneSabot configurazioneSabot,
        RegoleRoundBlackjack regoleRound,
        IReadOnlyList<RisultatoSessioneBlackjack> risultati)
    {
        Console.WriteLine("BLACKJACK PROBABILITY SIMULATOR - M8 CONTEGGIO E MONTE CARLO");
        Console.WriteLine(new string('=', 72));
        bool numeroMazziVariabile = risultati
            .Select(risultato => risultato.NumeroMazzi)
            .Distinct()
            .Skip(1)
            .Any();
        string descrizioneMazzi = numeroMazziVariabile
            ? "confronto 1/2/4/6/8 mazzi"
            : $"{configurazioneSabot.NumeroMazzi} mazzi";
        Console.WriteLine(
            $"Tavolo: {descrizioneMazzi}, " +
            $"{configurazioneSabot.Penetrazione:P0}, " +
            $"{(regoleRound.RegoleBanco.PescaSuSoft17 ? "H17" : "S17")}");

        foreach (RisultatoSessioneBlackjack risultato in risultati)
        {
            IntervalloConfidenza intervallo = risultato.IntervalloConfidenzaMedia;
            Console.WriteLine();
            Console.WriteLine($"STRATEGIA: {risultato.NomeStrategiaGioco}");
            Console.WriteLine($"PUNTATA:   {risultato.NomeStrategiaPuntata}");
            Console.WriteLine($"Mazzi:                     {risultato.NumeroMazzi}");
            Console.WriteLine($"Round / mani:             {risultato.RoundGiocati} / {risultato.ManiGiocate}");
            Console.WriteLine($"Vinte / perse / push:     {risultato.Vittorie} / {risultato.Perdite} / {risultato.Push}");
            Console.WriteLine($"BJ / double / split / resa: {risultato.Blackjack} / {risultato.DoubleDown} / {risultato.Split} / {risultato.Surrender}");
            Console.WriteLine($"Mescolamenti:             {risultato.NumeroMescolamenti}");
            Console.WriteLine(PresentatoreDashboardTuiBlackjack.DescriviPenetrazione(
                risultato.PenetrazioneEffettivaMedia,
                risultato.MescolamentiAnticipati, risultato.RimescolamentiScarti));
            Console.WriteLine($"Totale / media puntata:   {FormattaImporto(risultato.TotalePuntato)} / {FormattaImporto(risultato.PuntataMedia)}");
            Console.WriteLine($"Profitto giocatore:       {FormattaImportoConSegno(risultato.ProfittoGiocatore)}");
            Console.WriteLine($"Profitto banco:           {FormattaImportoConSegno(risultato.ProfittoBanco)}");
            Console.WriteLine($"RTP / margine sul puntato: {risultato.Rtp:P4} / {risultato.MargineBancoOsservato:P4}");
            Console.WriteLine($"Margine su punt. iniziale: {risultato.MargineBancoPerPuntataIniziale:P4}");
            Console.WriteLine($"EV per unita puntata:     {risultato.ValoreAttesoPerUnitaPuntata:+0.000000;-0.000000;0.000000}");
            Console.WriteLine($"Media / dev. std. round:  {risultato.MediaProfittoPerRound:0.0000} / {risultato.DeviazioneStandardProfittoPerRound:0.0000}");
            Console.WriteLine($"Errore standard:          {risultato.ErroreStandardProfittoPerRound:0.0000}");
            Console.WriteLine(
                $"True count medio/min/max:  {risultato.TrueCountMedioAllaPuntata:0.000} / " +
                $"{risultato.TrueCountMinimoAllaPuntata} / {risultato.TrueCountMassimoAllaPuntata}");
            Console.WriteLine(
                $"Round con TC positivo:     {risultato.RoundConTrueCountPositivo} " +
                $"({risultato.PercentualeRoundConTrueCountPositivo:P2})");
            Console.WriteLine(
                $"IC {intervallo.Livello:P0} media round:     " +
                $"[{intervallo.LimiteInferiore:0.0000}, {intervallo.LimiteSuperiore:0.0000}]");
            Console.WriteLine($"Seed:                     {risultato.Seed}");
        }
    }

    private static IStrategiaGiocoBlackjack CreaStrategia(
        TipoStrategiaConsole tipo,
        int seed) =>
        tipo switch
        {
            TipoStrategiaConsole.Base => new StrategiaBaseBlackjack(),
            TipoStrategiaConsole.Ingenua => new StrategiaIngenuaBlackjack(),
            TipoStrategiaConsole.Casuale => new StrategiaCasualeBlackjack(new Random(seed ^ 0x4B1AC)),
            TipoStrategiaConsole.Conteggio => new StrategiaConteggioHiLoBlackjack(),
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };

    private static void StampaIntestazione(
        ConfigurazioneSabot configurazione,
        Sabot sabot,
        int seed,
        RegoleRoundBlackjack regole,
        OpzioniConsole opzioni,
        IStrategiaGiocoBlackjack strategia)
    {
        Console.WriteLine("BLACKJACK PROBABILITY SIMULATOR - M8");
        Console.WriteLine(new string('=', 72));
        Console.WriteLine($"Mazzi:                    {configurazione.NumeroMazzi}");
        Console.WriteLine($"Carte totali:             {sabot.CarteTotali}");
        Console.WriteLine($"Penetrazione:             {configurazione.Penetrazione:P0}");
        Console.WriteLine($"Regola soft 17:           {(regole.RegoleBanco.PescaSuSoft17 ? "H17" : "S17")}");
        Console.WriteLine($"Pagamento Blackjack:      {FormattaRapporto(regole.MoltiplicatoreVincitaBlackjack)}");
        Console.WriteLine($"Double / split / resa:    {SiNo(regole.RaddoppioConsentito)} / {SiNo(regole.SplitConsentito)} / {SiNo(regole.ResaTardivaConsentita)}");
        Console.WriteLine($"Massimo mani:             {regole.NumeroMassimoManiDopoSplit}");
        Console.WriteLine($"Strategia:                {strategia.Nome}");
        Console.WriteLine($"Saldo / puntata:          {FormattaImporto(opzioni.SaldoIniziale)} / {FormattaImporto(opzioni.Puntata)}");
        Console.WriteLine($"Seed:                     {seed}");
    }

    private static void EseguiRoundDimostrativo(
        RoundBlackjack round,
        ContoGiocatoreBlackjack conto,
        decimal puntata,
        IStrategiaGiocoBlackjack strategia)
    {
        round.Avvia(puntata);

        Console.WriteLine();
        Console.WriteLine("DISTRIBUZIONE INIZIALE");
        StampaSituazione(round, mostraBancoCompleto: round.Stato == StatoRoundBlackjack.Terminato);

        EsecutoreStrategiaBlackjack.GiocaTurniGiocatore(round, strategia);

        Console.WriteLine();
        Console.WriteLine("DECISIONI");
        if (round.DecisioniGiocatore.Count == 0)
        {
            Console.WriteLine("Round concluso dai Blackjack naturali: nessuna decisione richiesta.");
        }
        else
        {
            foreach (DecisioneGiocatoreBlackjack decisione in round.DecisioniGiocatore)
            {
                Console.WriteLine($"Mano {decisione.IndiceMano + 1}: {decisione.Azione}");
            }
        }

        Console.WriteLine();
        Console.WriteLine("RISULTATO FINALE");
        StampaSituazione(round, mostraBancoCompleto: true);
        StampaRisultato(round, conto);
    }

    private static void StampaSituazione(RoundBlackjack round, bool mostraBancoCompleto)
    {
        for (int indice = 0; indice < round.ManiGiocatore.Count; indice++)
        {
            ManoGiocatoreBlackjack mano = round.ManiGiocatore[indice];
            Console.WriteLine(
                $"Giocatore {indice + 1}: totale {mano.TotaleMigliore}" +
                $" | {(mano.IsSoft ? "soft" : "hard")}" +
                $" | puntata {FormattaImporto(mano.Puntata)}" +
                $" | stato {mano.Stato}");
            ConsoleCartaWriter.WriteMano(mano.Carte);
        }

        IReadOnlyList<Carta> carteBanco = mostraBancoCompleto
            ? round.CarteBanco
            : round.CarteBancoVisibili;
        Console.WriteLine(mostraBancoCompleto
            ? $"Banco: totale {round.TotaleBanco} | {(round.BancoSoft ? "soft" : "hard")}"
            : "Banco: una carta coperta");
        ConsoleCartaWriter.WriteMano(carteBanco, conCartaCoperta: !mostraBancoCompleto);
    }

    private static void StampaRisultato(RoundBlackjack round, ContoGiocatoreBlackjack conto)
    {
        RisultatoRoundBlackjack risultato = round.Risultato
            ?? throw new InvalidOperationException("Il round non dispone di un risultato finale.");

        for (int indice = 0; indice < risultato.RisultatiMani.Count; indice++)
        {
            RisultatoManoBlackjack mano = risultato.RisultatiMani[indice];
            Console.WriteLine(
                $"Mano {indice + 1}: {mano.Esito}, {mano.Causa}, " +
                $"netto {FormattaImportoConSegno(mano.VariazioneNettaGiocatore)}");
        }

        Console.WriteLine($"Esito aggregato:          {risultato.Esito}");
        Console.WriteLine($"Puntato complessivo:      {FormattaImporto(risultato.Puntata)}");
        Console.WriteLine($"Restituzione:             {FormattaImporto(risultato.RestituzioneAlGiocatore)}");
        Console.WriteLine($"Variazione giocatore:     {FormattaImportoConSegno(risultato.VariazioneNettaGiocatore)}");
        Console.WriteLine($"Variazione banco:         {FormattaImportoConSegno(risultato.VariazioneNettaBanco)}");
        Console.WriteLine($"Saldo finale:             {FormattaImporto(conto.Saldo)}");
    }

    private static void StampaAnteprima(Sabot sabot, int quantitaRichiesta)
    {
        int quantita = Math.Min(quantitaRichiesta, sabot.CarteRimanenti);
        if (quantita == 0)
        {
            return;
        }

        Console.WriteLine();
        Console.WriteLine($"Prossime {quantita} carte senza consumarle:");
        IReadOnlyList<Carta> anteprima = sabot.Anteprima(quantita);
        for (int indice = 0; indice < anteprima.Count; indice++)
        {
            Console.Write($"{indice + 1,3}. ");
            ConsoleCartaWriter.Write(anteprima[indice]);
            Console.WriteLine();
        }
    }

    private static string SiNo(bool valore) => valore ? "si" : "no";

    private static string FormattaImporto(decimal valore) =>
        valore.ToString("0.00", CultureInfo.InvariantCulture);

    private static string FormattaImportoConSegno(decimal valore) =>
        valore.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture);

    private static string FormattaRapporto(decimal moltiplicatore) =>
        moltiplicatore == 1.5m
            ? "3:2"
            : $"{moltiplicatore.ToString("0.###", CultureInfo.InvariantCulture)}:1";
}
