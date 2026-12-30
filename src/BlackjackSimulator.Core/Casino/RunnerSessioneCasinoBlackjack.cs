using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Casino;

public sealed class RunnerSessioneCasinoBlackjack
{
    public const int NumeroMassimoDecisioniPerRound = 1000;

    public RisultatoSessioneCasinoBlackjack Esegui(ConfigurazioneSessioneCasinoBlackjack configurazione) =>
        Esegui(configurazione, osservatore: null);

    public RisultatoSessioneCasinoBlackjack Esegui(
        ConfigurazioneSessioneCasinoBlackjack configurazione,
        IOsservatoreRoundCasinoBlackjack? osservatore)
    {
        ArgumentNullException.ThrowIfNull(configurazione);

        var random = new Random(configurazione.Seed);
        var sabot = new Sabot(configurazione.ConfigurazioneSabot);
        var contatore = new ContatoreHiLo();
        sabot.AlRimescolamentoScarti += contatore.DimenticaScarti;
        sabot.Mescola(random);
        contatore.Reset();

        var accumulatori = configurazione.Giocatori
            .Select(giocatore => new AccumulatoreGiocatore(giocatore))
            .ToArray();
        var statisticheProfittoCasino = new StatisticheOnline();
        var statisticheTrueCount = new StatisticheOnline();
        int mescolamenti = 1;
        int riserva = PoliticaMescolamentoBlackjack.Riserva(configurazione.Giocatori.Count);
        var penetrazione = new AccumulatorePenetrazione();
        int roundDaMescolamento = 0;
        decimal totalePuntateIniziali = 0m;
        decimal totalePuntatoCumulativo = 0m;
        decimal profittoCasinoCumulativo = 0m;
        double quantile = DistribuzioneNormaleStandard.Quantile(
            0.5d + (configurazione.LivelloConfidenza / 2d));

        for (int indiceRound = 0; indiceRound < configurazione.NumeroRound; indiceRound++)
        {
            if (PoliticaMescolamentoBlackjack.DeveMescolare(sabot, riserva))
            {
                penetrazione.Registra(sabot);
                sabot.Mescola(random);
                contatore.Reset();
                mescolamenti++;
                roundDaMescolamento = 0;
            }

            StatoConteggioHiLo statoPuntata = contatore.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali);
            statisticheTrueCount.Aggiungi(statoPuntata.TrueCount);
            var partecipanti = new List<PartecipanteTavoloBlackjack>(accumulatori.Length);

            for (int indice = 0; indice < accumulatori.Length; indice++)
            {
                AccumulatoreGiocatore accumulatore = accumulatori[indice];
                var contestoPuntata = new ContestoPuntataBlackjack(
                    indiceRound,
                    accumulatore.ProfittoGiocatore,
                    accumulatore.TotalePuntato,
                    roundDaMescolamento,
                    statoPuntata);
                decimal puntataPrincipale = accumulatore.Configurazione.StrategiaPuntata.DeterminaPuntata(contestoPuntata);
                if (puntataPrincipale <= 0m)
                {
                    throw new InvalidOperationException(
                        $"La strategia di puntata di {accumulatore.Configurazione.Nome} ha restituito un valore non positivo.");
                }

                totalePuntateIniziali = checked(totalePuntateIniziali + puntataPrincipale);
                decimal esposizionePrincipale = checked(
                    puntataPrincipale *
                    configurazione.Regole.RegoleRound.NumeroMassimoManiDopoSplit *
                    2m);
                decimal esposizioneAssicurazione = configurazione.Regole.AssicurazioneConsentita
                    ? checked(puntataPrincipale * configurazione.Regole.FrazioneMassimaAssicurazione)
                    : 0m;
                decimal saldoRound = checked(
                    esposizionePrincipale +
                    esposizioneAssicurazione +
                    accumulatore.Configurazione.PuntataPerfectPairs +
                    accumulatore.Configurazione.PuntataVentunoPiuTre);
                partecipanti.Add(new PartecipanteTavoloBlackjack(
                    accumulatore.Configurazione.Nome,
                    new ContoGiocatoreBlackjack(saldoRound),
                    puntataPrincipale,
                    new PuntateAggiuntiveBlackjack(
                        accumulatore.Configurazione.PuntataPerfectPairs,
                        accumulatore.Configurazione.PuntataVentunoPiuTre)));
            }

            var tavolo = new RoundTavoloBlackjack(
                sabot,
                partecipanti,
                configurazione.Regole,
                contatore);
            sabot.IniziaRound();
            contatore.IniziaRound();
            tavolo.Avvia();

            if (tavolo.AssicurazioneDisponibile)
            {
                for (int indice = 0; indice < accumulatori.Length; indice++)
                {
                    decimal massimo = tavolo.PuntataMassimaAssicurazione(indice);
                    var contesto = new ContestoAssicurazioneBlackjack(
                        tavolo.Postazioni[indice].Partecipante.PuntataPrincipale,
                        massimo,
                        tavolo.CartaScopertaBanco!,
                        contatore.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali));
                    decimal puntata = accumulatori[indice]
                        .Configurazione
                        .StrategiaAssicurazione
                        .DeterminaPuntata(contesto);
                    if (puntata < 0m || puntata > massimo)
                    {
                        throw new InvalidOperationException(
                            $"La strategia assicurativa di {accumulatori[indice].Configurazione.Nome} ha restituito una puntata non valida.");
                    }

                    if (puntata > 0m)
                    {
                        tavolo.PuntaAssicurazione(indice, puntata);
                    }
                }

                tavolo.ChiudiOffertaAssicurazione();
            }

            int decisioni = 0;
            while (tavolo.Stato == StatoTavoloBlackjack.TurniGiocatori)
            {
                if (decisioni >= NumeroMassimoDecisioniPerRound)
                {
                    throw new InvalidOperationException("Superato il limite di decisioni del tavolo.");
                }

                int indicePostazione = tavolo.IndicePostazioneAttiva
                    ?? throw new InvalidOperationException("Indice della postazione attiva non disponibile.");
                AccumulatoreGiocatore accumulatore = accumulatori[indicePostazione];
                ContestoDecisioneBlackjack contesto = tavolo.CreaContestoDecisione(
                    contatore.CreaStato(sabot.CarteRimanenti, sabot.CarteTotali));
                AzioneGiocatoreBlackjack azione = accumulatore.Configurazione.StrategiaGioco.ScegliAzione(contesto);
                if (!contesto.AzioniConsentite.Contains(azione))
                {
                    throw new InvalidOperationException(
                        $"La strategia di {accumulatore.Configurazione.Nome} ha scelto l'azione non consentita {azione}.");
                }

                tavolo.Esegui(azione);
                decisioni++;
            }

            RisultatoTavoloBlackjack risultatoTavolo = tavolo.Risultato
                ?? throw new InvalidOperationException("Il tavolo non ha prodotto un risultato.");
            statisticheProfittoCasino.Aggiungi((double)risultatoTavolo.ProfittoCasino);
            totalePuntatoCumulativo = checked(totalePuntatoCumulativo + risultatoTavolo.TotalePuntato);
            profittoCasinoCumulativo = checked(profittoCasinoCumulativo + risultatoTavolo.ProfittoCasino);
            for (int indice = 0; indice < accumulatori.Length; indice++)
            {
                accumulatori[indice].Aggiungi(risultatoTavolo.RisultatiPostazioni[indice]);
            }

            roundDaMescolamento++;
            if (osservatore is not null)
            {
                double semiAmpiezzaCorrente = quantile * statisticheProfittoCasino.ErroreStandard;
                osservatore.Osserva(new CampioneRoundCasinoBlackjack(
                    indiceRound + 1,
                    risultatoTavolo.TotalePuntato,
                    risultatoTavolo.ProfittoCasino,
                    totalePuntatoCumulativo,
                    profittoCasinoCumulativo,
                    totalePuntatoCumulativo == 0m
                        ? 0d
                        : (double)(profittoCasinoCumulativo / totalePuntatoCumulativo),
                    statisticheProfittoCasino.Media,
                    statisticheProfittoCasino.ErroreStandard,
                    new IntervalloConfidenza(
                        configurazione.LivelloConfidenza,
                        statisticheProfittoCasino.Media - semiAmpiezzaCorrente,
                        statisticheProfittoCasino.Media + semiAmpiezzaCorrente),
                    statoPuntata,
                    sabot.CarteRimanenti));
            }
        }

        double semiAmpiezza = quantile * statisticheProfittoCasino.ErroreStandard;
        var intervallo = new IntervalloConfidenza(
            configurazione.LivelloConfidenza,
            statisticheProfittoCasino.Media - semiAmpiezza,
            statisticheProfittoCasino.Media + semiAmpiezza);

        return new RisultatoSessioneCasinoBlackjack(
            configurazione.Seed,
            configurazione.ConfigurazioneSabot.NumeroMazzi,
            configurazione.NumeroRound,
            mescolamenti,
            accumulatori.Select(accumulatore => accumulatore.CreaRisultato(configurazione.NumeroRound)),
            statisticheProfittoCasino.Media,
            statisticheProfittoCasino.VarianzaCampionaria,
            statisticheProfittoCasino.DeviazioneStandard,
            statisticheProfittoCasino.ErroreStandard,
            intervallo,
            statisticheTrueCount.Media,
            penetrazione.Media,
            penetrazione.Anticipati,
            sabot.NumeroRimescolamentiScarti,
            totalePuntateIniziali);
    }

    private sealed class AccumulatoreGiocatore
    {
        public AccumulatoreGiocatore(ConfigurazioneGiocatoreCasinoBlackjack configurazione) =>
            Configurazione = configurazione;

        public ConfigurazioneGiocatoreCasinoBlackjack Configurazione { get; }
        public int Mani { get; private set; }
        public int Vittorie { get; private set; }
        public int Perdite { get; private set; }
        public int Push { get; private set; }
        public int Blackjack { get; private set; }
        public int AssicurazioniGiocate { get; private set; }
        public int AssicurazioniVinte { get; private set; }
        public int PerfectPairsVinte { get; private set; }
        public int VentunoPiuTreVinte { get; private set; }
        public decimal PuntatoPrincipale { get; private set; }
        public decimal RestituitoPrincipale { get; private set; }
        public decimal PuntatoAssicurazione { get; private set; }
        public decimal RestituitoAssicurazione { get; private set; }
        public decimal PuntatoPerfectPairs { get; private set; }
        public decimal RestituitoPerfectPairs { get; private set; }
        public decimal PuntatoVentunoPiuTre { get; private set; }
        public decimal RestituitoVentunoPiuTre { get; private set; }

        public decimal TotalePuntato => checked(
            PuntatoPrincipale + PuntatoAssicurazione + PuntatoPerfectPairs + PuntatoVentunoPiuTre);
        public decimal RestituzioneTotale => checked(
            RestituitoPrincipale + RestituitoAssicurazione + RestituitoPerfectPairs + RestituitoVentunoPiuTre);
        public decimal ProfittoGiocatore => RestituzioneTotale - TotalePuntato;

        public void Aggiungi(RisultatoPostazioneTavoloBlackjack risultato)
        {
            PuntatoPrincipale = checked(PuntatoPrincipale + risultato.RisultatoPrincipale.Puntata);
            RestituitoPrincipale = checked(
                RestituitoPrincipale + risultato.RisultatoPrincipale.RestituzioneAlGiocatore);
            Mani = checked(Mani + risultato.RisultatoPrincipale.RisultatiMani.Count);
            foreach (RisultatoManoBlackjack mano in risultato.RisultatoPrincipale.RisultatiMani)
            {
                switch (mano.Esito)
                {
                    case EsitoRoundBlackjack.VittoriaGiocatore:
                        Vittorie++;
                        break;
                    case EsitoRoundBlackjack.VittoriaBanco:
                        Perdite++;
                        break;
                    case EsitoRoundBlackjack.Push:
                        Push++;
                        break;
                    default:
                        throw new InvalidOperationException($"Esito mano non supportato: {mano.Esito}.");
                }

                if (mano.Causa == CausaEsitoRoundBlackjack.BlackjackGiocatore)
                {
                    Blackjack++;
                }
            }

            foreach (RisultatoPuntataCasinoBlackjack aggiuntiva in risultato.RisultatiAggiuntivi)
            {
                switch (aggiuntiva.Categoria)
                {
                    case CategoriaPuntataCasinoBlackjack.Assicurazione:
                        PuntatoAssicurazione = checked(PuntatoAssicurazione + aggiuntiva.Puntata);
                        RestituitoAssicurazione = checked(RestituitoAssicurazione + aggiuntiva.RestituzioneAlGiocatore);
                        if (aggiuntiva.Puntata > 0m) AssicurazioniGiocate++;
                        if (aggiuntiva.Vincente) AssicurazioniVinte++;
                        break;
                    case CategoriaPuntataCasinoBlackjack.PerfectPairs:
                        PuntatoPerfectPairs = checked(PuntatoPerfectPairs + aggiuntiva.Puntata);
                        RestituitoPerfectPairs = checked(RestituitoPerfectPairs + aggiuntiva.RestituzioneAlGiocatore);
                        if (aggiuntiva.Vincente) PerfectPairsVinte++;
                        break;
                    case CategoriaPuntataCasinoBlackjack.VentunoPiuTre:
                        PuntatoVentunoPiuTre = checked(PuntatoVentunoPiuTre + aggiuntiva.Puntata);
                        RestituitoVentunoPiuTre = checked(RestituitoVentunoPiuTre + aggiuntiva.RestituzioneAlGiocatore);
                        if (aggiuntiva.Vincente) VentunoPiuTreVinte++;
                        break;
                    default:
                        throw new InvalidOperationException($"Categoria aggiuntiva non supportata: {aggiuntiva.Categoria}.");
                }
            }
        }

        public RisultatoGiocatoreCasinoBlackjack CreaRisultato(int round) => new(
            Configurazione.Nome,
            Configurazione.StrategiaGioco.Nome,
            Configurazione.StrategiaPuntata.Nome,
            Configurazione.StrategiaAssicurazione.Nome,
            round,
            Mani,
            Vittorie,
            Perdite,
            Push,
            Blackjack,
            AssicurazioniGiocate,
            AssicurazioniVinte,
            PerfectPairsVinte,
            VentunoPiuTreVinte,
            PuntatoPrincipale,
            RestituitoPrincipale,
            PuntatoAssicurazione,
            RestituitoAssicurazione,
            PuntatoPerfectPairs,
            RestituitoPerfectPairs,
            PuntatoVentunoPiuTre,
            RestituitoVentunoPiuTre);
    }
}
