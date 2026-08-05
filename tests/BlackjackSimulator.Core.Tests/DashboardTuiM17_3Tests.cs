using BlackjackSimulator.ConsoleApp;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Core.Tests;

public sealed class DashboardTuiM17_3Tests
{
    [Fact]
    public void CatalogoDashboard_EsponeLeCinqueModalitaPianificate()
    {
        Assert.Equal(5, CatalogoDashboardTuiBlackjack.Tutte.Count);
        Assert.Equal(
            [
                TipoDashboardTuiBlackjack.Sessione,
                TipoDashboardTuiBlackjack.ConfrontoStrategie,
                TipoDashboardTuiBlackjack.ConfrontoConteggio,
                TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi,
                TipoDashboardTuiBlackjack.Casino
            ],
            CatalogoDashboardTuiBlackjack.Tutte.Select(voce => voce.Tipo).ToArray());
    }

    [Fact]
    public void CatalogoDashboard_UsaIdentificatoriUnivoci()
    {
        string[] identificatori = CatalogoDashboardTuiBlackjack.Tutte.Select(voce => voce.Id).ToArray();

        Assert.Equal(identificatori.Length, identificatori.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void CatalogoDashboard_CorrispondeAlloSnapshotM17_3()
    {
        Assert.Equal(
            LeggiSnapshot("M17_3_TUI_DASHBOARDS.txt"),
            CatalogoDashboardTuiBlackjack.CreaSnapshot());
    }

    [Fact]
    public void Presentatore_ColonneCorrispondonoAlloSnapshotM17_3()
    {
        Assert.Equal(
            LeggiSnapshot("M17_3_TUI_COLUMNS.txt"),
            PresentatoreDashboardTuiBlackjack.CreaSnapshotColonne());
    }

    [Fact]
    public void Configurazione_DefaultCliDiUnRoundDiventaDiecimilaRoundDidattici()
    {
        CampiConfigurazioneDashboardTuiBlackjack campi =
            ModelloConfigurazioneDashboardTuiBlackjack.CreaPredefiniti(OpzioniConsole.Parse([]), 12345);

        Assert.Equal("10000", campi.NumeroRound);
        Assert.Equal("12345", campi.Seed);
    }

    [Fact]
    public void Configurazione_PredefinitiDerivanoDalleOpzioniCli()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse([]) with
        {
            NumeroRound = 2500,
            NumeroMazzi = 8,
            Penetrazione = 0.825,
            Puntata = 12.5m,
            LivelloConfidenza = 0.99,
            Strategia = TipoStrategiaConsole.Conteggio,
            UnitaMassimeSpread = 12,
            NumeroGiocatori = 4,
            PuntataPerfectPairs = 2m,
            PuntataVentunoPiuTre = 3m,
            BancoPescaSuSoft17 = true
        };

        CampiConfigurazioneDashboardTuiBlackjack campi =
            ModelloConfigurazioneDashboardTuiBlackjack.CreaPredefiniti(opzioni, 77);

        Assert.Equal("2500", campi.NumeroRound);
        Assert.Equal("8", campi.NumeroMazzi);
        Assert.Equal("82.5", campi.PenetrazionePercentuale);
        Assert.Equal("12.50", campi.Puntata);
        Assert.Equal("99", campi.LivelloConfidenzaPercentuale);
        Assert.Equal("3", campi.Strategia);
        Assert.Equal("12", campi.UnitaMassimeSpread);
        Assert.Equal("4", campi.NumeroGiocatori);
        Assert.True(campi.BancoPescaSuSoft17);
    }

    [Fact]
    public void Configurazione_ValidaAccettaVirgolaDecimaleEUsaContrattiEsistenti()
    {
        CampiConfigurazioneDashboardTuiBlackjack campi = CreaCampiValidi() with
        {
            TipoDashboard = "4",
            PenetrazionePercentuale = "72,5",
            Puntata = "10,50",
            LivelloConfidenzaPercentuale = "95,0",
            PuntataPerfectPairs = "1,25",
            PuntataVentunoPiuTre = "2,50",
            BancoPescaSuSoft17 = true
        };

        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            campi,
            OpzioniConsole.Parse([]),
            out ConfigurazioneDashboardTuiBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        Assert.NotNull(configurazione);
        Assert.Equal(TipoDashboardTuiBlackjack.Casino, configurazione.Tipo);
        Assert.Equal(0.725, configurazione.ConfigurazioneSabot.Penetrazione, 12);
        Assert.Equal(10.50m, configurazione.Puntata);
        Assert.Equal(0.95, configurazione.LivelloConfidenza, 12);
        Assert.True(configurazione.RegoleRound.RegoleBanco.PescaSuSoft17);
    }

    [Fact]
    public void Configurazione_RiepilogoEsplicitaDashboardSabotEProspettiva()
    {
        ConfigurazioneDashboardTuiBlackjack configurazione = CreaConfigurazione(
            TipoDashboardTuiBlackjack.ConfrontoConteggio);

        string riepilogo = ModelloConfigurazioneDashboardTuiBlackjack.CreaRiepilogo(configurazione);

        Assert.Contains("Confronto conteggio", riepilogo, StringComparison.Ordinal);
        Assert.Contains("6 mazzi", riepilogo, StringComparison.Ordinal);
        Assert.Contains("Puntata / confidenza", riepilogo, StringComparison.Ordinal);
        Assert.Contains("spread max", riepilogo, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_FormattaUnaRigaConColonneStabiliEInvariant()
    {
        var riga = new RigaDashboardTuiBlackjack(
            "test",
            "Strategia base",
            1000,
            10000m,
            -50m,
            -0.005,
            0.995,
            0.005,
            102.25,
            new IntervalloConfidenza(0.95, -0.75, 0.65),
            "Dettaglio");

        string testo = PresentatoreDashboardTuiBlackjack.FormattaRiga(riga);

        Assert.StartsWith("Strategia base", testo, StringComparison.Ordinal);
        Assert.Contains("10000.00", testo, StringComparison.Ordinal);
        Assert.Contains("-50.00", testo, StringComparison.Ordinal);
        Assert.Contains("-0.0050", testo, StringComparison.Ordinal);
        Assert.Contains("102.250", testo, StringComparison.Ordinal);
        Assert.Contains("[-0.750;0.650]", testo, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_TroncaSoloLaColonnaVoce()
    {
        var riga = new RigaDashboardTuiBlackjack(
            "test",
            "Etichetta estremamente lunga oltre la colonna",
            1,
            10m,
            0m,
            0d,
            1d,
            0d,
            null,
            null,
            "Dettaglio completo non troncato");

        string testo = PresentatoreDashboardTuiBlackjack.FormattaRiga(riga);

        Assert.StartsWith("Etichetta estremame…", testo, StringComparison.Ordinal);
        Assert.Equal("Dettaglio completo non troncato", riga.Dettaglio);
    }

    [Fact]
    public void RisultatoVuoto_NonAbilitaLEsportazione()
    {
        ConfigurazioneDashboardTuiBlackjack configurazione =
            CreaConfigurazione(TipoDashboardTuiBlackjack.Sessione);
        var risultato = new RisultatoDashboardTuiBlackjack(
            configurazione,
            Array.Empty<RigaDashboardTuiBlackjack>(),
            Array.Empty<RisultatoSessioneBlackjack>(),
            null);

        Assert.False(risultato.PuoEsportare);
    }

    [Theory]
    [InlineData(nameof(TipoDashboardTuiBlackjack.Sessione), "blackjack-dashboard-sessione.csv")]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoStrategie), "blackjack-dashboard-confrontostrategie.csv")]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoConteggio), "blackjack-dashboard-confrontoconteggio.csv")]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi), "blackjack-dashboard-confrontonumeromazzi.csv")]
    [InlineData(nameof(TipoDashboardTuiBlackjack.Casino), "blackjack-dashboard-casino.csv")]
    public void Esportazione_NomePredefinitoEStabile(
        string tipo,
        string atteso)
    {
        Assert.Equal(
            atteso,
            EsecutoreDashboardTuiBlackjack.CreaNomeFilePredefinito(
                Enum.Parse<TipoDashboardTuiBlackjack>(tipo)));
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("5")]
    public void Configurazione_RifiutaTipoDashboardFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { TipoDashboard = valore }, "Tipo dashboard");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("10000001")]
    public void Configurazione_RifiutaRoundFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { NumeroRound = valore }, "Numero di round");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("9")]
    public void Configurazione_RifiutaNumeroMazziFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { NumeroMazzi = valore }, "Numero di mazzi");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    public void Configurazione_RifiutaPenetrazioneFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { PenetrazionePercentuale = valore }, "Penetrazione");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    public void Configurazione_RifiutaConfidenzaFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { LivelloConfidenzaPercentuale = valore }, "Livello di confidenza");
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("4")]
    public void Configurazione_RifiutaStrategiaFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { Strategia = valore }, "Strategia");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    public void Configurazione_RifiutaSpreadFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { UnitaMassimeSpread = valore }, "Unita massime spread");
    }

    [Theory]
    [InlineData("0")]
    [InlineData("8")]
    public void Configurazione_RifiutaGiocatoriFuoriContratto(string valore)
    {
        VerificaErrore(CreaCampiValidi() with { NumeroGiocatori = valore }, "Numero di giocatori");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Configurazione_RifiutaSideBetNegative(bool perfectPairs)
    {
        CampiConfigurazioneDashboardTuiBlackjack campi = perfectPairs
            ? CreaCampiValidi() with { PuntataPerfectPairs = "-0.01" }
            : CreaCampiValidi() with { PuntataVentunoPiuTre = "-0.01" };

        VerificaErrore(campi, perfectPairs ? "Perfect Pairs" : "21+3");
    }

    [Fact]
    public void Esecutore_SessioneSingolaProduceUnaRigaEsportabile()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.Sessione));

        Assert.Single(risultato.Sessioni);
        Assert.Single(risultato.Righe);
        Assert.True(risultato.PuoEsportare);
    }

    [Fact]
    public void Esecutore_ConfrontoStrategieProduceTreRigheOmogenee()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.ConfrontoStrategie));

        Assert.Equal(3, risultato.Sessioni.Count);
        Assert.Equal(3, risultato.Righe.Count);
        Assert.All(risultato.Righe, riga => Assert.NotNull(riga.IntervalloMedia));
    }

    [Fact]
    public void Esecutore_ConfrontoConteggioProduceTreRigheOmogenee()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.ConfrontoConteggio));

        Assert.Equal(3, risultato.Sessioni.Count);
        Assert.Contains(risultato.Righe, riga => riga.Voce.Contains("Hi-Lo", StringComparison.Ordinal));
    }

    [Fact]
    public void Esecutore_ConfrontoMazziProduceLeCinqueConfigurazioniCanoniche()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi));

        Assert.Equal([1, 2, 4, 6, 8], risultato.Sessioni.Select(sessione => sessione.NumeroMazzi).ToArray());
        Assert.Equal(5, risultato.Righe.Count);
    }

    [Fact]
    public void Esecutore_CasinoProduceTotaleEQuattroCategorie()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.Casino));

        Assert.NotNull(risultato.Casino);
        Assert.Equal(5, risultato.Righe.Count);
        Assert.Equal("casino-totale", risultato.Righe[0].Id);
        Assert.True(risultato.PuoEsportare);
    }

    [Fact]
    public void Presentatore_CategorieCasinoNonInventanoVarianzaOIntervalli()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.Casino));

        Assert.All(
            risultato.Righe.Skip(1),
            riga =>
            {
                Assert.Null(riga.VarianzaProfittoPerRound);
                Assert.Null(riga.IntervalloMedia);
                Assert.Contains("non sono stimati", riga.Dettaglio, StringComparison.Ordinal);
            });
    }

    [Fact]
    public void Esportazione_ScriveUtf8SenzaBomEFormatoCsvEsistente()
    {
        RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(
            CreaConfigurazione(TipoDashboardTuiBlackjack.Sessione));
        string percorso = Path.Combine(Path.GetTempPath(), $"blackjack-m173-{Guid.NewGuid():N}.csv");

        try
        {
            EsecutoreDashboardTuiBlackjack.EsportaCsv(percorso, risultato);
            byte[] contenuto = File.ReadAllBytes(percorso);

            Assert.False(contenuto.AsSpan().StartsWith(new byte[] { 0xEF, 0xBB, 0xBF }));
            Assert.StartsWith("strategia_gioco,strategia_puntata", File.ReadAllText(percorso), StringComparison.Ordinal);
        }
        finally
        {
            if (File.Exists(percorso))
            {
                File.Delete(percorso);
            }
        }
    }

    [Fact]
    public void Esportazione_RifiutaUnRisultatoVuoto()
    {
        ConfigurazioneDashboardTuiBlackjack configurazione =
            CreaConfigurazione(TipoDashboardTuiBlackjack.Sessione);
        var risultato = new RisultatoDashboardTuiBlackjack(
            configurazione,
            Array.Empty<RigaDashboardTuiBlackjack>(),
            Array.Empty<RisultatoSessioneBlackjack>(),
            null);

        Assert.Throws<InvalidOperationException>(() =>
            EsecutoreDashboardTuiBlackjack.EsportaCsv("inutile.csv", risultato));
    }

    private static CampiConfigurazioneDashboardTuiBlackjack CreaCampiValidi() => new(
        "0",
        "1",
        "12345",
        "6",
        "75",
        "10",
        "95",
        "0",
        "8",
        "1",
        "1",
        "1",
        "0",
        BancoPescaSuSoft17: false);

    private static ConfigurazioneDashboardTuiBlackjack CreaConfigurazione(
        TipoDashboardTuiBlackjack tipo)
    {
        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { TipoDashboard = ((int)tipo).ToString(System.Globalization.CultureInfo.InvariantCulture) },
            OpzioniConsole.Parse([]),
            out ConfigurazioneDashboardTuiBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        return configurazione!;
    }

    private static void VerificaErrore(
        CampiConfigurazioneDashboardTuiBlackjack campi,
        string frammento)
    {
        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            campi,
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains(frammento, errore, StringComparison.Ordinal);
    }

    private static string LeggiSnapshot(string nomeFile)
    {
        string percorso = Path.Combine(AppContext.BaseDirectory, "Snapshots", nomeFile);
        return File.ReadAllText(percorso).ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
