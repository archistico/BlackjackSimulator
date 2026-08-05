using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Core.Tests;

public sealed class IntegrazioneEvCliM13_2Tests
{
    [Fact]
    public void ProfiloValoreAttesoEsatto_EValido()
    {
        var configurazione = new ConfigurazioneAssistenteBlackjack(
            ModalitaAssistenteBlackjack.Assistito,
            ProfiloAssistenteBlackjack.ValoreAttesoEsatto);

        Assert.Equal(ProfiloAssistenteBlackjack.ValoreAttesoEsatto, configurazione.Profilo);
    }

    [Fact]
    public void SupportoEv_CalcolaLaPerditaRispettoAllaMiglioreAzione()
    {
        var supporto = CreaSupporto(
            AzioneGiocatoreBlackjack.Stand,
            new Dictionary<AzioneGiocatoreBlackjack, double>
            {
                [AzioneGiocatoreBlackjack.Stand] = 0.20,
                [AzioneGiocatoreBlackjack.Hit] = -0.15
            });

        Assert.Equal(0d, supporto.PerditaEv(AzioneGiocatoreBlackjack.Stand));
        Assert.Equal(0.35d, supporto.PerditaEv(AzioneGiocatoreBlackjack.Hit)!.Value, 12);
    }

    [Fact]
    public void SupportoEv_AzioneNonCalcolataNonProducePerditaInventata()
    {
        SupportoEvDecisioneBlackjack supporto = CreaSupporto(
            AzioneGiocatoreBlackjack.Stand,
            new Dictionary<AzioneGiocatoreBlackjack, double>
            {
                [AzioneGiocatoreBlackjack.Stand] = 0.20
            });

        Assert.Null(supporto.PerditaEv(AzioneGiocatoreBlackjack.Split));
    }

    [Theory]
    [InlineData(AzioneGiocatoreBlackjack.Hit)]
    [InlineData(AzioneGiocatoreBlackjack.Stand)]
    [InlineData(AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(AzioneGiocatoreBlackjack.Split)]
    [InlineData(AzioneGiocatoreBlackjack.Surrender)]
    public void ProviderAssente_ConservaIlRiferimentoM10(AzioneGiocatoreBlackjack azione)
    {
        SupportoEvDecisioneBlackjack supporto = SupportoEvDecisioneBlackjack.ProviderAssente(azione);

        Assert.False(supporto.EvDisponibile);
        Assert.Equal(azione, supporto.AzioneConsigliata);
        Assert.Equal(MotivoFallbackSupportoEvBlackjack.ProviderNonDisponibile, supporto.MotivoFallback);
    }

    [Fact]
    public void SessioneEv_UsaIlProviderETrascriveGliEv()
    {
        var provider = new ProviderFinto();
        var interfaccia = new InterfacciaFintaEv();
        TrascrizioneSessioneBlackjack sessione = EseguiConUnaDecisione(provider, interfaccia);
        TrascrizioneDecisioneBlackjack decisione = sessione.Round.SelectMany(round => round.Decisioni).First();

        Assert.True(provider.DecisioniValutate > 0);
        Assert.NotNull(decisione.SupportoEv);
        Assert.True(decisione.SupportoEv!.EvDisponibile);
        Assert.Contains(decisione.AzioneConsigliata, decisione.AzioniConsentite);
        Assert.Equal("blackjack-session-v3", sessione.VersioneSchema);
    }

    [Fact]
    public void SessioneEv_PassaSoloLaComposizioneOsservabileCoerente()
    {
        var provider = new ProviderFinto();
        EseguiConUnaDecisione(provider, new InterfacciaFintaEv());

        Assert.True(provider.InvariantiOsservabiliVerificati > 0);
        Assert.Equal(0, provider.InvariantiOsservabiliFalliti);
    }

    [Fact]
    public void SessioneEv_SenzaProviderRegistraFallbackEsplicito()
    {
        ConfigurazionePartitaInterattivaBlackjack configurazione = CreaConfigurazione(seed: 1);
        for (int seed = 1; seed <= 200; seed++)
        {
            configurazione = CreaConfigurazione(seed);
            TrascrizioneSessioneBlackjack sessione = new SessioneInterattivaBlackjack().Esegui(
                configurazione,
                new InterfacciaFintaEv());
            TrascrizioneDecisioneBlackjack? decisione = sessione.Round.SelectMany(round => round.Decisioni).FirstOrDefault();
            if (decisione is null)
            {
                continue;
            }

            Assert.NotNull(decisione.SupportoEv);
            Assert.False(decisione.SupportoEv!.EvDisponibile);
            Assert.Equal(MotivoFallbackSupportoEvBlackjack.ProviderNonDisponibile, decisione.SupportoEv.MotivoFallback);
            return;
        }

        throw new Xunit.Sdk.XunitException("Nessun seed ha prodotto una decisione giocatore.");
    }

    [Fact]
    public void SessioneEv_LaSceltaConformeHaPerditaZero()
    {
        var provider = new ProviderFinto();
        TrascrizioneSessioneBlackjack sessione = EseguiConUnaDecisione(provider, new InterfacciaFintaEv());
        TrascrizioneDecisioneBlackjack decisione = sessione.Round.SelectMany(round => round.Decisioni).First();

        Assert.True(decisione.SceltaConformeAlConsiglio);
        Assert.Equal(0d, decisione.PerditaEvScelta!.Value);
    }

    [Fact]
    public void JsonV3_ContieneSupportoEvESenzaCartaCopertaDecisionale()
    {
        TrascrizioneSessioneBlackjack sessione = EseguiConUnaDecisione(
            new ProviderFinto(),
            new InterfacciaFintaEv());
        string json = EsportatoreTrascrizioneJsonBlackjack.Serializza(sessione);

        Assert.Contains("blackjack-session-v3", json, StringComparison.Ordinal);
        Assert.Contains("supportoEv", json, StringComparison.Ordinal);
        Assert.Contains("valoriAttesi", json, StringComparison.Ordinal);
        Assert.DoesNotContain("cartaCopertaBanco", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProfiloEv_NonEsponeConteggioHiLoComeSeFosseIlRiferimento()
    {
        TrascrizioneSessioneBlackjack sessione = EseguiConUnaDecisione(
            new ProviderFinto(),
            new InterfacciaFintaEv());
        TrascrizioneDecisioneBlackjack decisione = sessione.Round.SelectMany(round => round.Decisioni).First();

        Assert.Null(decisione.RunningCount);
        Assert.Null(decisione.TrueCount);
        Assert.Null(decisione.TrueCountIntero);
        Assert.False(decisione.DeviazioneHiLoApplicata);
    }

    [Fact]
    public void SupportoAssicurazioneProviderAssente_EFallbackEsplicito()
    {
        SupportoEvAssicurazioneBlackjack supporto = SupportoEvAssicurazioneBlackjack.ProviderAssente(false);

        Assert.False(supporto.EvDisponibile);
        Assert.False(supporto.AssicurazioneConsigliata);
        Assert.Equal(MotivoFallbackSupportoEvBlackjack.ProviderNonDisponibile, supporto.MotivoFallback);
    }

    [Fact]
    public void ProviderFinto_AssicurazioneTrascriveEvQuandoCompareAsso()
    {
        for (int seed = 1; seed <= 2000; seed++)
        {
            var provider = new ProviderFinto();
            TrascrizioneSessioneBlackjack sessione = new SessioneInterattivaBlackjack().Esegui(
                CreaConfigurazione(seed),
                new InterfacciaFintaEv(),
                provider);
            TrascrizioneDecisioneAssicurazioneBlackjack? assicurazione = sessione.Round[0].DecisioneAssicurazione;
            if (assicurazione is null)
            {
                continue;
            }

            Assert.True(provider.AssicurazioniValutate > 0);
            Assert.NotNull(assicurazione.SupportoEv);
            Assert.True(assicurazione.SupportoEv!.EvDisponibile);
            return;
        }

        throw new Xunit.Sdk.XunitException("Nessun seed ha prodotto l'offerta di assicurazione.");
    }

    private static TrascrizioneSessioneBlackjack EseguiConUnaDecisione(
        ProviderFinto provider,
        InterfacciaFintaEv interfaccia)
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            TrascrizioneSessioneBlackjack sessione = new SessioneInterattivaBlackjack().Esegui(
                CreaConfigurazione(seed),
                interfaccia,
                provider);
            if (sessione.Round.SelectMany(round => round.Decisioni).Any())
            {
                return sessione;
            }
        }

        throw new Xunit.Sdk.XunitException("Nessun seed ha prodotto una decisione giocatore.");
    }

    private static ConfigurazionePartitaInterattivaBlackjack CreaConfigurazione(int seed)
    {
        var regoleRound = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            raddoppioConsentito: true,
            raddoppioDopoSplitConsentito: true,
            splitConsentito: true,
            numeroMassimoManiDopoSplit: 4,
            unaCartaSuAssiDivisi: true,
            resaTardivaConsentita: true);
        return new ConfigurazionePartitaInterattivaBlackjack(
            "Test EV",
            seed,
            ConfigurazioneSabot.BlackjackStandard(1, 0.75),
            new RegoleCasinoBlackjack(regoleRound, assicurazioneConsentita: true),
            1_000m,
            10m,
            1,
            new ConfigurazioneAssistenteBlackjack(
                ModalitaAssistenteBlackjack.Assistito,
                ProfiloAssistenteBlackjack.ValoreAttesoEsatto));
    }

    private static SupportoEvDecisioneBlackjack CreaSupporto(
        AzioneGiocatoreBlackjack azione,
        IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valori) =>
        new(
            OrigineSupportoEvBlackjack.MotoreEsattoM12,
            azione,
            azione,
            valori,
            [azione],
            MotivoFallbackSupportoEvBlackjack.Nessuno,
            "Test",
            10);

    private sealed class ProviderFinto : IProviderSupportoEvBlackjack
    {
        public int DecisioniValutate { get; private set; }
        public int AssicurazioniValutate { get; private set; }
        public int InvariantiOsservabiliVerificati { get; private set; }
        public int InvariantiOsservabiliFalliti { get; private set; }

        public SupportoEvDecisioneBlackjack ValutaDecisione(RichiestaSupportoEvDecisioneBlackjack richiesta)
        {
            DecisioniValutate++;
            VerificaInvariante(richiesta.NumeroMazzi, richiesta.CarteVisibiliDalMescolamento.Count, richiesta.CarteRimanentiNelSabot);
            AzioneGiocatoreBlackjack azione = richiesta.ContestoTurno.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Stand)
                ? AzioneGiocatoreBlackjack.Stand
                : richiesta.ContestoTurno.AzioniConsentite.First();
            Dictionary<AzioneGiocatoreBlackjack, double> valori = richiesta.ContestoTurno.AzioniConsentite
                .ToDictionary(item => item, item => item == azione ? 0.25 : -0.25);
            return CreaSupporto(azione, valori);
        }

        public SupportoEvAssicurazioneBlackjack ValutaAssicurazione(RichiestaSupportoEvAssicurazioneBlackjack richiesta)
        {
            AssicurazioniValutate++;
            VerificaInvariante(richiesta.NumeroMazzi, richiesta.CarteVisibiliDalMescolamento.Count, richiesta.CarteRimanentiNelSabot);
            return new SupportoEvAssicurazioneBlackjack(
                OrigineSupportoEvBlackjack.MotoreEsattoM12,
                false,
                false,
                0.30,
                -0.10,
                -0.05,
                MotivoFallbackSupportoEvBlackjack.Nessuno,
                "Test assicurazione");
        }

        private void VerificaInvariante(int mazzi, int visibili, int rimanenti)
        {
            if ((mazzi * 52) - rimanenti - 1 == visibili)
            {
                InvariantiOsservabiliVerificati++;
            }
            else
            {
                InvariantiOsservabiliFalliti++;
            }
        }
    }

    private sealed class InterfacciaFintaEv : IInterfacciaPartitaBlackjack
    {
        public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni) { }
        public void MostraMescolamento(int numeroMescolamento, int carteTotali) { }
        public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto) =>
            SceltaPuntataInterattivaBlackjack.Conferma(Math.Min(10m, contesto.Saldo));
        public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
            ContestoAssicurazioneInterattivaBlackjack contesto,
            ContestoAssistenteAssicurazioneBlackjack assistente) => new(0m, false);
        public SceltaAzioneInterattivaBlackjack RichiediAzione(
            ContestoTurnoInterattivoBlackjack contesto,
            ContestoAssistenteDecisioneBlackjack assistente)
        {
            AzioneGiocatoreBlackjack azione = assistente.SuggerimentoDisponibile?.AzioneConsigliata
                ?? contesto.AzioniConsentite.First();
            return new SceltaAzioneInterattivaBlackjack(azione, false);
        }
        public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback) { }
        public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo) { }
        public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo) { }
        public bool RichiediNuovoRound(int prossimoRound, decimal saldo) => false;
        public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo) { }
    }
}
