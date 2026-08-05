using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Core.Tests;

public sealed class AssistenteBlackjackTests
{
    [Theory]
    [InlineData(10, 6, 10, AzioneGiocatoreBlackjack.Hit)]
    [InlineData(10, 7, 10, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(10, 2, 6, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(6, 5, 6, AzioneGiocatoreBlackjack.DoubleDown)]
    public void StrategiaBase_ProduceLaDecisioneTabellare(
        int prima,
        int seconda,
        int banco,
        AzioneGiocatoreBlackjack attesa)
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(
            CartaNumerica(prima, Seme.Cuori),
            CartaNumerica(seconda, Seme.Picche),
            CartaNumerica(banco, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(attesa, suggerimento.AzioneConsigliata);
        Assert.False(suggerimento.DeviazioneHiLoApplicata);
        Assert.Null(suggerimento.TrueCount);
        Assert.Contains(suggerimento.AzioneConsigliata, contesto.AzioniConsentite);
    }

    [Fact]
    public void StrategiaBase_DivideGliOtto()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Picche),
            new Carta(Rango.Dieci, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Split,
            AzioneGiocatoreBlackjack.Surrender);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.Split, suggerimento.AzioneConsigliata);
        Assert.Contains("dividere", suggerimento.Motivazione, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void StrategiaBase_UsaLaResaQuandoDisponibile()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(
            new Carta(Rango.Dieci, Seme.Cuori),
            new Carta(Rango.Cinque, Seme.Picche),
            new Carta(Rango.Dieci, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Surrender);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void StrategiaBaseH17_RaddoppiaUndiciControAsso()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Sei, Seme.Cuori),
            new Carta(Rango.Cinque, Seme.Picche),
            new Carta(Rango.Asso, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, suggerimento.AzioneConsigliata);
        Assert.Contains("H17", suggerimento.Motivazione, StringComparison.Ordinal);
    }

    [Fact]
    public void StrategiaBaseH17_RaddoppiaSoftDiciottoControDue()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Asso, Seme.Cuori),
            new Carta(Rango.Sette, Seme.Picche),
            new Carta(Rango.Due, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void StrategiaBaseH17_RaddoppiaSoftDiciannoveControSei()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Asso, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Picche),
            new Carta(Rango.Sei, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void StrategiaBaseH17_ResaDiciassetteControAsso()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Dieci, Seme.Cuori),
            new Carta(Rango.Sette, Seme.Picche),
            new Carta(Rango.Asso, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Surrender);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void StrategiaBaseH17_ResaQuindiciControAsso()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Dieci, Seme.Cuori),
            new Carta(Rango.Cinque, Seme.Picche),
            new Carta(Rango.Asso, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Surrender);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void StrategiaBaseH17_ResaCoppiaDiOttoControAsso()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoH17(
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Picche),
            new Carta(Rango.Asso, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Split,
            AzioneGiocatoreBlackjack.Surrender);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(0));

        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, suggerimento.AzioneConsigliata);
    }

    [Fact]
    public void HiLo_ApplicaLaDeviazioneSediciControDieci()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(
            new Carta(Rango.Dieci, Seme.Cuori),
            new Carta(Rango.Sei, Seme.Picche),
            new Carta(Rango.Dieci, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            StatoConteggio(2));

        Assert.Equal(AzioneGiocatoreBlackjack.Hit, suggerimento.AzioneStrategiaBase);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, suggerimento.AzioneConsigliata);
        Assert.True(suggerimento.DeviazioneHiLoApplicata);
        Assert.Equal(2, suggerimento.TrueCountIntero);
    }

    [Fact]
    public void HiLo_DeviaCoppiaNonSplittabileComeTotaleHard()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Picche),
            new Carta(Rango.Dieci, Seme.Fiori),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            StatoConteggio(1));

        Assert.Equal(AzioneGiocatoreBlackjack.Stand, suggerimento.AzioneConsigliata);
        Assert.True(suggerimento.DeviazioneHiLoApplicata);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(5, true)]
    public void AssicurazioneHiLo_UsaLaSogliaTre(int trueCount, bool attesa)
    {
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [new Carta(Rango.Dieci, Seme.Cuori), new Carta(Rango.Nove, Seme.Picche)],
            new Carta(Rango.Asso, Seme.Fiori),
            10m,
            5m,
            90m);

        SuggerimentoAssicurazioneBlackjack suggerimento = new MotoreAssistenteBlackjack()
            .CreaSuggerimentoAssicurazione(
                contesto,
                ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
                StatoConteggio(trueCount));

        Assert.Equal(attesa, suggerimento.AssicurazioneConsigliata);
        Assert.Equal(attesa ? 5m : 0m, suggerimento.ImportoConsigliato);
    }

    [Fact]
    public void AssicurazioneStrategiaBase_NonVieneConsigliata()
    {
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [new Carta(Rango.Dieci, Seme.Cuori), new Carta(Rango.Nove, Seme.Picche)],
            new Carta(Rango.Asso, Seme.Fiori),
            10m,
            5m,
            90m);

        SuggerimentoAssicurazioneBlackjack suggerimento = new MotoreAssistenteBlackjack()
            .CreaSuggerimentoAssicurazione(
                contesto,
                ProfiloAssistenteBlackjack.StrategiaBase,
                StatoConteggio(10));

        Assert.False(suggerimento.AssicurazioneConsigliata);
        Assert.Null(suggerimento.TrueCount);
    }

    [Fact]
    public void ModalitaAssistita_MostraConsiglioEFeedback()
    {
        var interfaccia = new InterfacciaCoachingFinta { SegueSuggerimento = true };
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Assistito,
            ProfiloAssistenteBlackjack.StrategiaBase,
            interfaccia);

        Assert.NotEmpty(interfaccia.ContestiAssistente);
        Assert.All(interfaccia.ContestiAssistente, contesto => Assert.NotNull(contesto.SuggerimentoDisponibile));
        Assert.NotEmpty(interfaccia.FeedbackMostrati);
        Assert.Empty(interfaccia.RevisioniMostrate);
        Assert.All(
            trascrizione.Round.SelectMany(round => round.Decisioni),
            decisione => Assert.True(decisione.SuggerimentoMostratoPrimaDellaScelta));
    }

    [Fact]
    public void ModalitaSuggerimento_MostraAiutoSoloQuandoRichiesto()
    {
        var interfaccia = new InterfacciaCoachingFinta
        {
            RichiediSempreSuggerimento = true,
            SegueSuggerimento = true
        };
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Suggerimento,
            ProfiloAssistenteBlackjack.StrategiaBase,
            interfaccia);

        Assert.NotEmpty(interfaccia.FeedbackMostrati);
        Assert.All(
            trascrizione.Round.SelectMany(round => round.Decisioni),
            decisione =>
            {
                Assert.True(decisione.SuggerimentoRichiesto);
                Assert.True(decisione.SuggerimentoMostratoPrimaDellaScelta);
            });
    }

    [Fact]
    public void ModalitaSuggerimento_SenzaRichiestaNonMostraFeedback()
    {
        var interfaccia = new InterfacciaCoachingFinta { SegueSuggerimento = true };
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Suggerimento,
            ProfiloAssistenteBlackjack.StrategiaBase,
            interfaccia);

        Assert.Empty(interfaccia.FeedbackMostrati);
        Assert.All(
            trascrizione.Round.SelectMany(round => round.Decisioni),
            decisione => Assert.False(decisione.SuggerimentoMostratoPrimaDellaScelta));
    }

    [Fact]
    public void ModalitaEsame_NonMostraConsiglioPrimaMaRevisionaIlRound()
    {
        var interfaccia = new InterfacciaCoachingFinta();
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.StrategiaBase,
            interfaccia);

        Assert.All(interfaccia.ContestiAssistente, contesto => Assert.Null(contesto.SuggerimentoDisponibile));
        Assert.Empty(interfaccia.FeedbackMostrati);
        Assert.NotEmpty(interfaccia.RevisioniMostrate);
        Assert.All(
            trascrizione.Round.SelectMany(round => round.Decisioni),
            decisione => Assert.False(decisione.SuggerimentoMostratoPrimaDellaScelta));
    }

    [Fact]
    public void ModalitaDisattivata_NonMostraCoachingMaTrascriveIlRiferimento()
    {
        var interfaccia = new InterfacciaCoachingFinta();
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Disattivato,
            ProfiloAssistenteBlackjack.StrategiaBase,
            interfaccia);

        Assert.All(interfaccia.ContestiAssistente, contesto => Assert.Null(contesto.SuggerimentoDisponibile));
        Assert.Empty(interfaccia.FeedbackMostrati);
        Assert.Empty(interfaccia.RevisioniMostrate);
        Assert.All(
            trascrizione.Round.SelectMany(round => round.Decisioni),
            decisione => Assert.Contains(decisione.AzioneConsigliata, decisione.AzioniConsentite));
    }

    [Fact]
    public void TrascrizioneV2_RegistraCoachingSenzaCartaCoperta()
    {
        var interfaccia = new InterfacciaCoachingFinta { SegueSuggerimento = true };
        TrascrizioneSessioneBlackjack trascrizione = EseguiConDecisione(
            ModalitaAssistenteBlackjack.Assistito,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            interfaccia);
        string json = EsportatoreTrascrizioneJsonBlackjack.Serializza(trascrizione);

        Assert.Equal("blackjack-session-v3", trascrizione.VersioneSchema);
        Assert.Contains("azioneConsigliata", json, StringComparison.Ordinal);
        Assert.Contains("motivazione", json, StringComparison.Ordinal);
        Assert.Contains("trueCount", json, StringComparison.Ordinal);
        Assert.DoesNotContain(
            typeof(SuggerimentoDecisioneBlackjack).GetProperties(),
            proprieta => proprieta.Name.Contains("Coperta", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TuttiISuggerimentiTrascritti_SonoAzioniConsentite()
    {
        var interfaccia = new InterfacciaCoachingFinta { SegueSuggerimento = true };
        var configurazione = CreaConfigurazione(
            9417,
            100,
            ModalitaAssistenteBlackjack.Assistito,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            saldo: 10_000m);
        TrascrizioneSessioneBlackjack trascrizione = new SessioneInterattivaBlackjack().Esegui(
            configurazione,
            interfaccia);

        TrascrizioneDecisioneBlackjack[] decisioni = trascrizione.Round.SelectMany(round => round.Decisioni).ToArray();
        Assert.NotEmpty(decisioni);
        Assert.All(decisioni, decisione => Assert.Contains(decisione.AzioneConsigliata, decisione.AzioniConsentite));
    }

    [Fact]
    public void StessaSessioneConCoaching_Deterministica()
    {
        ConfigurazionePartitaInterattivaBlackjack configurazione = CreaConfigurazione(
            77123,
            20,
            ModalitaAssistenteBlackjack.Assistito,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            saldo: 10_000m);

        string prima = EsportatoreTrascrizioneJsonBlackjack.Serializza(
            new SessioneInterattivaBlackjack().Esegui(
                configurazione,
                new InterfacciaCoachingFinta { SegueSuggerimento = true }));
        string seconda = EsportatoreTrascrizioneJsonBlackjack.Serializza(
            new SessioneInterattivaBlackjack().Esegui(
                configurazione,
                new InterfacciaCoachingFinta { SegueSuggerimento = true }));

        Assert.Equal(prima, seconda);
    }

    private static TrascrizioneSessioneBlackjack EseguiConDecisione(
        ModalitaAssistenteBlackjack modalita,
        ProfiloAssistenteBlackjack profilo,
        InterfacciaCoachingFinta interfaccia)
    {
        for (int seed = 1; seed <= 300; seed++)
        {
            interfaccia.Reset();
            TrascrizioneSessioneBlackjack trascrizione = new SessioneInterattivaBlackjack().Esegui(
                CreaConfigurazione(seed, 1, modalita, profilo),
                interfaccia);
            if (trascrizione.Round.SelectMany(round => round.Decisioni).Any())
            {
                return trascrizione;
            }
        }

        throw new Xunit.Sdk.XunitException("Nessun seed ha prodotto una decisione giocatore.");
    }

    private static ConfigurazionePartitaInterattivaBlackjack CreaConfigurazione(
        int seed,
        int massimoRound,
        ModalitaAssistenteBlackjack modalita,
        ProfiloAssistenteBlackjack profilo,
        decimal saldo = 1_000m)
    {
        var regoleRound = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            resaTardivaConsentita: true);
        return new ConfigurazionePartitaInterattivaBlackjack(
            "Test coaching",
            seed,
            ConfigurazioneSabot.BlackjackStandard(),
            new RegoleCasinoBlackjack(regoleRound, assicurazioneConsentita: true),
            saldo,
            10m,
            massimoRound,
            new ConfigurazioneAssistenteBlackjack(modalita, profilo));
    }

    private static ContestoTurnoInterattivoBlackjack CreaContesto(
        Carta prima,
        Carta seconda,
        Carta banco,
        params AzioneGiocatoreBlackjack[] azioni)
    {
        var mano = new ManoBlackjack();
        mano.Aggiungi(prima);
        mano.Aggiungi(seconda);
        var riepilogo = new RiepilogoManoInCorsoBlackjack(
            0,
            [prima, seconda],
            mano.TotaleMigliore,
            mano.IsSoft,
            10m,
            true,
            false);
        return new ContestoTurnoInterattivoBlackjack(
            1,
            0,
            1,
            [prima, seconda],
            mano.TotaleMigliore,
            mano.IsSoft,
            banco,
            azioni,
            10m,
            90m,
            [riepilogo]);
    }

    private static ContestoTurnoInterattivoBlackjack CreaContestoH17(
        Carta prima,
        Carta seconda,
        Carta banco,
        params AzioneGiocatoreBlackjack[] azioni)
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContesto(prima, seconda, banco, azioni);
        return contesto with { BancoPescaSuSoft17 = true };
    }

    private static Carta CartaNumerica(int valore, Seme seme) => valore switch
    {
        1 => new Carta(Rango.Asso, seme),
        2 => new Carta(Rango.Due, seme),
        3 => new Carta(Rango.Tre, seme),
        4 => new Carta(Rango.Quattro, seme),
        5 => new Carta(Rango.Cinque, seme),
        6 => new Carta(Rango.Sei, seme),
        7 => new Carta(Rango.Sette, seme),
        8 => new Carta(Rango.Otto, seme),
        9 => new Carta(Rango.Nove, seme),
        10 => new Carta(Rango.Dieci, seme),
        _ => throw new ArgumentOutOfRangeException(nameof(valore))
    };

    private static StatoConteggioHiLo StatoConteggio(int trueCount) =>
        new(
            trueCount,
            trueCount,
            trueCount,
            10,
            260,
            312,
            5d,
            52d / 312d);

    private sealed class InterfacciaCoachingFinta : IInterfacciaPartitaBlackjack
    {
        public bool SegueSuggerimento { get; init; }
        public bool RichiediSempreSuggerimento { get; init; }
        public List<ContestoAssistenteDecisioneBlackjack> ContestiAssistente { get; } = [];
        public List<FeedbackDecisioneBlackjack> FeedbackMostrati { get; } = [];
        public List<RiepilogoCoachingRoundBlackjack> RevisioniMostrate { get; } = [];

        public void Reset()
        {
            ContestiAssistente.Clear();
            FeedbackMostrati.Clear();
            RevisioniMostrate.Clear();
        }

        public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni)
        {
        }

        public void MostraMescolamento(int numeroMescolamento, int carteTotali)
        {
        }

        public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto) =>
            SceltaPuntataInterattivaBlackjack.Conferma(Math.Min(10m, contesto.Saldo));

        public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
            ContestoAssicurazioneInterattivaBlackjack contesto,
            ContestoAssistenteAssicurazioneBlackjack assistente)
        {
            decimal importo = SegueSuggerimento && assistente.SuggerimentoDisponibile?.AssicurazioneConsigliata == true
                ? assistente.SuggerimentoDisponibile.ImportoConsigliato
                : 0m;
            return new SceltaAssicurazioneInterattivaBlackjack(importo, RichiediSempreSuggerimento);
        }

        public SceltaAzioneInterattivaBlackjack RichiediAzione(
            ContestoTurnoInterattivoBlackjack contesto,
            ContestoAssistenteDecisioneBlackjack assistente)
        {
            ContestiAssistente.Add(assistente);
            AzioneGiocatoreBlackjack azione;
            if (SegueSuggerimento && assistente.SuggerimentoDisponibile is not null)
            {
                azione = assistente.SuggerimentoDisponibile.AzioneConsigliata;
            }
            else if (contesto.TotaleGiocatore < 17 && contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Hit))
            {
                azione = AzioneGiocatoreBlackjack.Hit;
            }
            else
            {
                azione = contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Stand)
                    ? AzioneGiocatoreBlackjack.Stand
                    : contesto.AzioniConsentite.First();
            }

            return new SceltaAzioneInterattivaBlackjack(azione, RichiediSempreSuggerimento);
        }

        public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback) =>
            FeedbackMostrati.Add(feedback);

        public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo)
        {
        }

        public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo) =>
            RevisioniMostrate.Add(riepilogo);

        public bool RichiediNuovoRound(int prossimoRound, decimal saldo) => true;

        public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo)
        {
        }
    }
}
