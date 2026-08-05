using System.Text.Json;
using System.Xml.Linq;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;
using BlackjackSimulator.Reporting;

namespace BlackjackSimulator.Core.Tests;

public sealed class ReportDidatticoTests
{
    [Fact]
    public void CampionatoreMantienePrimoUltimoENonSuperaIlMassimo()
    {
        var campionatore = new CampionatoreRoundBlackjack(100, 10);
        for (int round = 1; round <= 100; round++)
        {
            campionatore.Osserva(Campione(round));
        }

        Assert.Equal(1, campionatore.Campioni[0].IndiceRound);
        Assert.Equal(100, campionatore.Campioni[^1].IndiceRound);
        Assert.Equal(10, campionatore.Campioni.Count);
    }

    [Fact]
    public void OsservatoreDelRunnerNonCambiaIlRisultatoAggregato()
    {
        ConfigurazioneSessioneBlackjack configurazione = Sessione(200, 12345);
        var runner = new RunnerSessioneBlackjack();
        var puntata = new StrategiaPuntataFissaBlackjack(10m);
        RisultatoSessioneBlackjack senza = runner.Esegui(configurazione, new StrategiaBaseBlackjack(), puntata);
        var campionatore = new CampionatoreRoundBlackjack(200, 40);
        RisultatoSessioneBlackjack con = runner.Esegui(configurazione, new StrategiaBaseBlackjack(), puntata, campionatore);

        Assert.Equal(senza.ProfittoGiocatore, con.ProfittoGiocatore);
        Assert.Equal(senza.TotalePuntato, con.TotalePuntato);
        Assert.Equal(senza.Rtp, con.Rtp);
        Assert.Equal(200, campionatore.Campioni[^1].IndiceRound);
    }

    [Fact]
    public void OsservatoreCasinoNonCambiaIlRisultatoAggregato()
    {
        ConfigurazioneReportDidattico configurazione = Report(456);
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(configurazione);
        Assert.Equal(dataset.AnalisiCasino.RoundGiocati, dataset.AndamentoCasino[^1].IndiceRound);
        Assert.Equal(dataset.AnalisiCasino.ProfittoCasino, dataset.AndamentoCasino[^1].ProfittoCasinoCumulativo);
    }

    [Fact]
    public void DatasetEReproducibileConStessaConfigurazione()
    {
        ConfigurazioneReportDidattico configurazione = Report(12345);
        var generatore = new GeneratoreDatasetReportDidattico();
        DatasetReportDidattico primo = generatore.Genera(configurazione);
        DatasetReportDidattico secondo = generatore.Genera(configurazione);

        Assert.Equal(primo.SessionePrincipale.ProfittoGiocatore, secondo.SessionePrincipale.ProfittoGiocatore);
        Assert.Equal(primo.DistribuzioneSessioni.ToArray(), secondo.DistribuzioneSessioni.ToArray());
        Assert.Equal(primo.ConfrontoNumeroMazzi.Select(r => r.ProfittoGiocatore),
            secondo.ConfrontoNumeroMazzi.Select(r => r.ProfittoGiocatore));
    }

    [Fact]
    public void EsportatoreCreaPacchettoAutosufficiente()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m8-{Guid.NewGuid():N}");
        try
        {
            DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Report(777));
            EsportatoreReportDidattico.Scrivi(cartella, dataset);

            Assert.True(File.Exists(Path.Combine(cartella, "index.html")));
            Assert.True(File.Exists(Path.Combine(cartella, "LEGGIMI.txt")));
            Assert.True(File.Exists(Path.Combine(cartella, "grafici", "andamento_capitale.svg")));
            Assert.True(File.Exists(Path.Combine(cartella, "grafici", "margini_casino.svg")));
            Assert.True(File.Exists(Path.Combine(cartella, "grafici", "andamento_casino.svg")));
            Assert.True(File.Exists(Path.Combine(cartella, "grafici", "confronto_penetrazione.svg")));
            Assert.True(File.Exists(Path.Combine(cartella, "dati", "andamento.csv")));
            Assert.True(File.Exists(Path.Combine(cartella, "dati", "report.json")));
            using JsonDocument documento = JsonDocument.Parse(File.ReadAllText(Path.Combine(cartella, "dati", "report.json")));
            Assert.True(documento.RootElement.TryGetProperty("SessionePrincipale", out _));
        }
        finally
        {
            if (Directory.Exists(cartella)) Directory.Delete(cartella, recursive: true);
        }
    }

    [Fact]
    public void EsportatoreRifiutaCartellaNonVuotaSenzaSovrascrittura()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m8-{Guid.NewGuid():N}");
        Directory.CreateDirectory(cartella);
        File.WriteAllText(Path.Combine(cartella, "esistente.txt"), "x");
        try
        {
            DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Report(99));
            Assert.Throws<IOException>(() => EsportatoreReportDidattico.Scrivi(cartella, dataset));
        }
        finally
        {
            Directory.Delete(cartella, recursive: true);
        }
    }

    [Fact]
    public void TuttiIGraficiSvgSonoDocumentiXmlAutonomi()
    {
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Report(321));
        string[] grafici =
        [
            GeneratoreGraficiSvg.AndamentoCapitale(dataset.Andamento),
            GeneratoreGraficiSvg.Convergenza(dataset.Andamento),
            GeneratoreGraficiSvg.Distribuzione(dataset.IstogrammaSessioni),
            GeneratoreGraficiSvg.ConfrontoStrategie(dataset.ConfrontoStrategie),
            GeneratoreGraficiSvg.ConfrontoConteggio(dataset.ConfrontoConteggio),
            GeneratoreGraficiSvg.ConfrontoMazzi(dataset.ConfrontoNumeroMazzi),
            GeneratoreGraficiSvg.ConfrontoPenetrazione(dataset.ConfrontoPenetrazione),
            GeneratoreGraficiSvg.AndamentoCasino(dataset.AndamentoCasino),
            GeneratoreGraficiSvg.MarginiCasino(dataset.AnalisiCasino)
        ];

        foreach (string svg in grafici)
        {
            XDocument documento = XDocument.Parse(svg);
            Assert.Equal("svg", documento.Root?.Name.LocalName);
            Assert.EndsWith("</svg>", svg.Trim());
        }
    }

    [Fact]
    public void IstogrammaConservaTutteLeOsservazioni()
    {
        double[] valori = [-10, -5, 0, 2, 3, 7, 11, 15, 18, 20];
        IReadOnlyList<IntervalloIstogramma> istogramma = CalcolatoreIstogramma.Calcola(valori, 5);
        Assert.Equal(valori.Length, istogramma.Sum(intervallo => intervallo.Frequenza));
        Assert.Equal(5, istogramma.Count);
    }

    [Fact]
    public void IstogrammaGestisceValoriTuttiUguali()
    {
        IReadOnlyList<IntervalloIstogramma> istogramma = CalcolatoreIstogramma.Calcola([4d, 4d, 4d]);
        IntervalloIstogramma unico = Assert.Single(istogramma);
        Assert.Equal(3, unico.Frequenza);
        Assert.True(unico.LimiteInferiore < 4d);
        Assert.True(unico.LimiteSuperiore > 4d);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CampionatoreRifiutaNumeroRoundNonPositivo(int round) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new CampionatoreRoundBlackjack(round, 10));

    [Theory]
    [InlineData(1)]
    [InlineData(10001)]
    public void ConfigurazioneRifiutaNumeroSessioniFuoriContratto(int sessioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConfigurazioneReportDidattico(
            Sessione(20, 1), TipoStrategiaReportDidattico.Base, 10m,
            numeroSessioniDistribuzione: sessioni));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10001)]
    public void ConfigurazioneRifiutaPuntiFuoriContratto(int punti)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConfigurazioneReportDidattico(
            Sessione(20, 1), TipoStrategiaReportDidattico.Base, 10m,
            massimoPuntiAndamento: punti));
    }

    private static ConfigurazioneReportDidattico Report(int seed) =>
        new(
            Sessione(80, seed),
            TipoStrategiaReportDidattico.Base,
            1m,
            numeroSessioniDistribuzione: 3,
            roundPerSessioneDistribuzione: 20,
            massimoPuntiAndamento: 20,
            numeroGiocatoriCasino: 3,
            puntataPerfectPairs: 0.25m,
            puntataVentunoPiuTre: 0.25m);

    private static ConfigurazioneSessioneBlackjack Sessione(int round, int seed) =>
        new(
            round,
            seed,
            ConfigurazioneSabot.BlackjackStandard(6, 0.75),
            RegoleRoundBlackjack.DidatticheS17ConResa());

    private static CampioneRoundBlackjack Campione(int round) =>
        new(
            round,
            1m,
            round % 2 == 0 ? 1m : -1m,
            round,
            round,
            0m,
            1d,
            0d,
            0d,
            0d,
            new IntervalloConfidenza(0.95, -1d, 1d),
            new BlackjackSimulator.Core.Counting.StatoConteggioHiLo(0, 0d, 0, 0, 312, 312, 6d, 0d),
            312 - round);
}
