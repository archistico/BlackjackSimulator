using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Core.Tests;

public sealed class PartitaInterattivaBlackjackTests
{
    [Fact]
    public void ConfigurazioneStandard_EValida()
    {
        ConfigurazionePartitaInterattivaBlackjack configurazione = CreaConfigurazione(seed: 42, massimoRound: 1);

        Assert.Equal("Test", configurazione.NomeGiocatore);
        Assert.Equal(42, configurazione.Seed);
        Assert.Equal(6, configurazione.ConfigurazioneSabot.NumeroMazzi);
        Assert.Equal(100m, configurazione.SaldoIniziale);
        Assert.Equal(10m, configurazione.PuntataPredefinita);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(10)]
    public void Configurazione_RifiutaJolly(int jolly)
    {
        var sabot = new ConfigurazioneSabot
        {
            NumeroMazzi = 6,
            JollyPerMazzo = jolly,
            Penetrazione = 0.75
        };

        Assert.Throws<ArgumentException>(() => new ConfigurazionePartitaInterattivaBlackjack(
            "Test",
            1,
            sabot,
            CreaRegole(),
            100m,
            10m));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(100, 0)]
    [InlineData(100, -1)]
    [InlineData(100, 101)]
    public void Configurazione_RifiutaImportiNonValidi(int saldo, int puntata)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConfigurazionePartitaInterattivaBlackjack(
            "Test",
            1,
            ConfigurazioneSabot.BlackjackStandard(),
            CreaRegole(),
            saldo,
            puntata));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Configurazione_RifiutaLimiteRoundNonPositivo(int massimoRound)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaConfigurazione(1, massimoRound));
    }

    [Fact]
    public void Sessione_ConLimiteUnRound_ProduceUnaTrascrizione()
    {
        var interfaccia = new InterfacciaFinta();

        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 12345, massimoRound: 1),
            interfaccia);

        Assert.Single(risultato.Round);
        Assert.Single(interfaccia.EsitiMostrati);
        Assert.Equal(risultato.SaldoFinale, interfaccia.Fine!.SaldoFinale);
        Assert.True(risultato.NumeroMescolamenti >= 1);
    }

    [Fact]
    public void Sessione_StessoSeedEStesseScelte_EDeterministica()
    {
        ConfigurazionePartitaInterattivaBlackjack configurazione = CreaConfigurazione(seed: 7531, massimoRound: 5);

        TrascrizioneSessioneBlackjack prima = new SessioneInterattivaBlackjack().Esegui(
            configurazione,
            new InterfacciaFinta());
        TrascrizioneSessioneBlackjack seconda = new SessioneInterattivaBlackjack().Esegui(
            configurazione,
            new InterfacciaFinta());

        Assert.Equal(
            EsportatoreTrascrizioneJsonBlackjack.Serializza(prima),
            EsportatoreTrascrizioneJsonBlackjack.Serializza(seconda));
    }

    [Fact]
    public void Sessione_UscitaPrimaDellaPuntata_NonAvviaRound()
    {
        var interfaccia = new InterfacciaFinta { EsciAllaPrimaPuntata = true };

        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 10, massimoRound: null),
            interfaccia);

        Assert.Empty(risultato.Round);
        Assert.True(risultato.UscitaRichiesta);
        Assert.Equal(100m, risultato.SaldoFinale);
        Assert.True(interfaccia.Fine!.UscitaRichiesta);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void Sessione_RispettaIlNumeroMassimoDiRound(int massimoRound)
    {
        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 9127, massimoRound: massimoRound, saldo: 10_000m),
            new InterfacciaFinta());

        Assert.Equal(massimoRound, risultato.Round.Count);
    }

    [Fact]
    public void Sessione_PenetrazioneBassa_ProvocaNuovoMescolamento()
    {
        var configurazione = new ConfigurazionePartitaInterattivaBlackjack(
            "Test",
            77,
            ConfigurazioneSabot.BlackjackStandard(1, 0.10),
            CreaRegole(),
            1_000m,
            10m,
            numeroMassimoRound: 2);

        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            configurazione,
            new InterfacciaFinta());

        Assert.Equal(2, risultato.Round.Count);
        Assert.True(risultato.Round[1].MescolatoPrimaDelRound);
        Assert.True(risultato.NumeroMescolamenti >= 2);
    }

    [Fact]
    public void DecisioneTrascritta_ContieneSoloContestoOsservabile()
    {
        TrascrizioneSessioneBlackjack risultato = EseguiFinoAUnaDecisione();
        TrascrizioneDecisioneBlackjack decisione = risultato.Round
            .SelectMany(round => round.Decisioni)
            .First();

        Assert.NotEmpty(decisione.CarteGiocatore);
        Assert.NotNull(decisione.CartaScopertaBanco);
        Assert.Contains(decisione.AzioneScelta, decisione.AzioniConsentite);
        Assert.NotEmpty(decisione.ManiVisibili);
        Assert.Contains(decisione.ManiVisibili, mano => mano.Attiva && mano.IndiceMano == decisione.IndiceMano);
        Assert.True(decisione.CarteRimanenti >= 0);
        Assert.DoesNotContain(
            typeof(TrascrizioneDecisioneBlackjack).GetProperties(),
            proprieta => proprieta.Name.Contains("Coperta", StringComparison.OrdinalIgnoreCase) &&
                         !proprieta.Name.Contains("Scoperta", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TrascrizioneRound_ContieneCarteBancoSoloNelRisultatoFinale()
    {
        TrascrizioneSessioneBlackjack risultato = EseguiFinoAUnaDecisione();
        TrascrizioneRoundBlackjack round = risultato.Round.First(item => item.Decisioni.Count > 0);

        Assert.True(round.CarteBancoFinali.Count >= 2);
        Assert.All(round.Decisioni, decisione => Assert.NotNull(decisione.CartaScopertaBanco));
    }

    [Fact]
    public void InterfacciaCheRestituisceAzioneIllegale_VieneRifiutata()
    {
        bool trovata = false;
        for (int seed = 1; seed <= 200 && !trovata; seed++)
        {
            var interfaccia = new InterfacciaFinta { ForzaAzione = AzioneGiocatoreBlackjack.Surrender };
            try
            {
                new SessioneInterattivaBlackjack().Esegui(
                    CreaConfigurazione(seed, massimoRound: 1, resa: false),
                    interfaccia);
            }
            catch (InvalidOperationException eccezione) when (
                eccezione.Message.Contains("non consentita", StringComparison.OrdinalIgnoreCase))
            {
                trovata = true;
            }
        }

        Assert.True(trovata, "Non e stato trovato un round con una decisione attiva nei seed provati.");
    }

    [Fact]
    public void AssicurazioneSuperioreAlMassimo_VieneRifiutata()
    {
        bool trovata = false;
        for (int seed = 1; seed <= 1000 && !trovata; seed++)
        {
            var interfaccia = new InterfacciaFinta { AssicurazioneOltreMassimo = true };
            try
            {
                new SessioneInterattivaBlackjack().Esegui(
                    CreaConfigurazione(seed, massimoRound: 1),
                    interfaccia);
            }
            catch (InvalidOperationException eccezione) when (
                eccezione.Message.Contains("assicurativa", StringComparison.OrdinalIgnoreCase))
            {
                trovata = true;
            }
        }

        Assert.True(trovata, "Nessun seed provato ha prodotto un'offerta assicurativa.");
    }

    [Fact]
    public void SaldoFinale_CorrispondeAllaSommaDelleVariazioni()
    {
        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 2026, massimoRound: 10, saldo: 10_000m),
            new InterfacciaFinta());

        decimal variazioni = risultato.Round.Sum(round => round.VariazioneNetta);
        Assert.Equal(risultato.SaldoIniziale + variazioni, risultato.SaldoFinale);
        Assert.All(
            risultato.Round,
            round => Assert.True(round.CarteRimanentiDopoIlRound <= round.CarteRimanentiPrimaDelRound));
    }

    [Fact]
    public void OgniDecisioneHaIndiceProgressivoPerRound()
    {
        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 2077, massimoRound: 20, saldo: 10_000m),
            new InterfacciaFinta());

        foreach (TrascrizioneRoundBlackjack round in risultato.Round)
        {
            Assert.Equal(
                Enumerable.Range(1, round.Decisioni.Count),
                round.Decisioni.Select(decisione => decisione.NumeroDecisione));
        }
    }

    [Fact]
    public void Json_ContieneVersioneSchemaESeed()
    {
        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 31415, massimoRound: 1),
            new InterfacciaFinta());

        string json = EsportatoreTrascrizioneJsonBlackjack.Serializza(risultato);

        Assert.Contains("blackjack-session-v3", json, StringComparison.Ordinal);
        Assert.Contains("31415", json, StringComparison.Ordinal);
        Assert.Contains("regole", json, StringComparison.Ordinal);
        Assert.Equal(1.5m, risultato.Regole.MoltiplicatoreVincitaBlackjack);
        Assert.True(risultato.Regole.AssicurazioneConsentita);
        Assert.DoesNotContain("dateTime", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("timestamp", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EsportatoreJson_CreaLaCartellaDiDestinazione()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m9-{Guid.NewGuid():N}");
        string percorso = Path.Combine(cartella, "sessione.json");
        try
        {
            TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
                CreaConfigurazione(seed: 8, massimoRound: 1),
                new InterfacciaFinta());

            EsportatoreTrascrizioneJsonBlackjack.Scrivi(percorso, risultato);

            Assert.True(File.Exists(percorso));
            Assert.Contains("blackjack-session-v3", File.ReadAllText(percorso), StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(cartella))
            {
                Directory.Delete(cartella, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(5.0)]
    [InlineData(10.0)]
    [InlineData(25.0)]
    public void PuntataConfermata_VieneUsataNelRound(double importo)
    {
        var interfaccia = new InterfacciaFinta { Puntata = (decimal)importo };
        TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
            CreaConfigurazione(seed: 991, massimoRound: 1, saldo: 1000m),
            interfaccia);

        Assert.Equal((decimal)importo, risultato.Round[0].PuntataIniziale);
    }

    [Fact]
    public void SceltaPuntata_EsciImpostaIlFlag()
    {
        SceltaPuntataInterattivaBlackjack scelta = SceltaPuntataInterattivaBlackjack.Esci();

        Assert.True(scelta.UscitaRichiesta);
        Assert.Equal(0m, scelta.Puntata);
    }

    [Fact]
    public void SceltaPuntata_ConfermaConservaImporto()
    {
        SceltaPuntataInterattivaBlackjack scelta = SceltaPuntataInterattivaBlackjack.Conferma(12.5m);

        Assert.False(scelta.UscitaRichiesta);
        Assert.Equal(12.5m, scelta.Puntata);
    }

    private static TrascrizioneSessioneBlackjack EseguiFinoAUnaDecisione()
    {
        for (int seed = 1; seed <= 200; seed++)
        {
            TrascrizioneSessioneBlackjack risultato = new SessioneInterattivaBlackjack().Esegui(
                CreaConfigurazione(seed, massimoRound: 1),
                new InterfacciaFinta());
            if (risultato.Round.SelectMany(round => round.Decisioni).Any())
            {
                return risultato;
            }
        }

        throw new Xunit.Sdk.XunitException("Nessun seed ha prodotto una decisione giocatore.");
    }

    private static ConfigurazionePartitaInterattivaBlackjack CreaConfigurazione(
        int seed,
        int? massimoRound,
        decimal saldo = 100m,
        bool resa = true,
        ConfigurazioneAssistenteBlackjack? assistente = null) =>
        new(
            "Test",
            seed,
            ConfigurazioneSabot.BlackjackStandard(),
            CreaRegole(resa),
            saldo,
            Math.Min(10m, saldo),
            massimoRound,
            assistente);

    private static RegoleCasinoBlackjack CreaRegole(bool resa = true)
    {
        var round = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            resaTardivaConsentita: resa);
        return new RegoleCasinoBlackjack(round, assicurazioneConsentita: true);
    }

    private sealed class InterfacciaFinta : IInterfacciaPartitaBlackjack
    {
        public bool EsciAllaPrimaPuntata { get; init; }
        public decimal Puntata { get; init; } = 10m;
        public bool AssicurazioneOltreMassimo { get; init; }
        public AzioneGiocatoreBlackjack? ForzaAzione { get; init; }
        public List<RiepilogoRoundInterattivoBlackjack> EsitiMostrati { get; } = [];
        public RiepilogoFineSessioneBlackjack? Fine { get; private set; }

        public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni)
        {
        }

        public void MostraMescolamento(int numeroMescolamento, int carteTotali)
        {
        }

        public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto) =>
            EsciAllaPrimaPuntata
                ? SceltaPuntataInterattivaBlackjack.Esci()
                : SceltaPuntataInterattivaBlackjack.Conferma(Math.Min(Puntata, contesto.Saldo));

        public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
            ContestoAssicurazioneInterattivaBlackjack contesto,
            ContestoAssistenteAssicurazioneBlackjack assistente) =>
            new(AssicurazioneOltreMassimo ? contesto.PuntataMassima + 1m : 0m, false);

        public SceltaAzioneInterattivaBlackjack RichiediAzione(
            ContestoTurnoInterattivoBlackjack contesto,
            ContestoAssistenteDecisioneBlackjack assistente)
        {
            if (ForzaAzione.HasValue)
            {
                return new SceltaAzioneInterattivaBlackjack(ForzaAzione.Value, false);
            }

            if (contesto.TotaleGiocatore < 17 && contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Hit))
            {
                return new SceltaAzioneInterattivaBlackjack(AzioneGiocatoreBlackjack.Hit, false);
            }

            AzioneGiocatoreBlackjack azione = contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Stand)
                ? AzioneGiocatoreBlackjack.Stand
                : contesto.AzioniConsentite.First();
            return new SceltaAzioneInterattivaBlackjack(azione, false);
        }

        public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback)
        {
        }

        public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo) =>
            EsitiMostrati.Add(riepilogo);

        public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo)
        {
        }

        public bool RichiediNuovoRound(int prossimoRound, decimal saldo) => true;

        public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo) => Fine = riepilogo;
    }
}
