using BlackjackSimulator.ConsoleApp;

namespace BlackjackSimulator.Core.Tests;

public sealed class ChiusuraTuiM17_4Tests
{
    [Fact]
    public void Preset_CatalogoEsponeOttoScenari()
    {
        Assert.Equal(8, CatalogoPresetBlackjack.Tutti.Count);
    }

    [Fact]
    public void Preset_IdentificatoriSonoUnivoci()
    {
        string[] identificatori = CatalogoPresetBlackjack.Tutti.Select(voce => voce.Id).ToArray();

        Assert.Equal(identificatori.Length, identificatori.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void Preset_CatalogoCorrispondeAlloSnapshotM17_4()
    {
        Assert.Equal(LeggiSnapshot("M17_4_PRESETS.txt"), CatalogoPresetBlackjack.CreaSnapshot());
    }

    [Fact]
    public void Preset_TuiEscludeSoloIlReportCompleto()
    {
        Assert.Equal(7, CatalogoPresetBlackjack.DisponibiliNellaTui.Count);
        Assert.DoesNotContain(
            CatalogoPresetBlackjack.DisponibiliNellaTui,
            voce => voce.Destinazione == DestinazionePresetBlackjack.Report);
    }

    [Theory]
    [InlineData("gioco-assistito", "partita")]
    [InlineData("sessione-rapida", "dashboard")]
    [InlineData("sessione-didattica", "dashboard")]
    [InlineData("confronto-strategie", "dashboard")]
    [InlineData("confronto-conteggio", "dashboard")]
    [InlineData("confronto-mazzi", "dashboard")]
    [InlineData("casino-side-bet", "dashboard")]
    [InlineData("report-didattico", "report")]
    public void Preset_ProduceLaDestinazioneDichiarata(string id, string destinazione)
    {
        PresetBlackjack preset = CatalogoPresetBlackjack.Trova(id);
        OpzioniConsole opzioni = CatalogoPresetBlackjack.CreaOpzioni(id);

        switch (destinazione)
        {
            case "partita":
                Assert.Equal(DestinazionePresetBlackjack.Partita, preset.Destinazione);
                Assert.True(opzioni.ModalitaGioco);
                break;
            case "dashboard":
                Assert.Equal(DestinazionePresetBlackjack.Dashboard, preset.Destinazione);
                Assert.True(opzioni.ModalitaSessione);
                Assert.Null(opzioni.CartellaReport);
                Assert.False(opzioni.ModalitaGioco);
                break;
            case "report":
                Assert.Equal(DestinazionePresetBlackjack.Report, preset.Destinazione);
                Assert.NotNull(opzioni.CartellaReport);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(destinazione));
        }
    }

    [Theory]
    [InlineData("tui", "tui")]
    [InlineData("gioca", "gioco")]
    [InlineData("play", "gioco")]
    [InlineData("simula", "simulazione")]
    [InlineData("confronta strategie", "strategie")]
    [InlineData("confronta conteggio", "conteggio")]
    [InlineData("confronta mazzi", "mazzi")]
    [InlineData("casino", "casino")]
    public void Sottocomandi_SonoNormalizzatiSuiContrattiLegacy(string comando, string atteso)
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(comando.Split(' ', StringSplitOptions.RemoveEmptyEntries));

        switch (atteso)
        {
            case "tui": Assert.True(opzioni.ModalitaTui); break;
            case "gioco": Assert.True(opzioni.ModalitaGioco); break;
            case "simulazione": Assert.Equal(10_000, opzioni.NumeroRound); break;
            case "strategie": Assert.True(opzioni.ConfrontaStrategie); break;
            case "conteggio": Assert.True(opzioni.ConfrontaConteggio); break;
            case "mazzi": Assert.True(opzioni.ConfrontaNumeroMazzi); break;
            case "casino": Assert.True(opzioni.ModalitaCasino); break;
            default: throw new ArgumentOutOfRangeException(nameof(atteso));
        }
    }

    [Fact]
    public void Compatibilita_LeOpzioniLegacyRestanoInvariate()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(
            ["--round", "2500", "--seed", "77", "--puntata", "12.5", "--strategia", "base"]);

        Assert.Equal(2500, opzioni.NumeroRound);
        Assert.Equal(77, opzioni.Seed);
        Assert.Equal(12.5m, opzioni.Puntata);
        Assert.Equal(TipoStrategiaConsole.Base, opzioni.Strategia);
    }

    [Fact]
    public void Preset_LeOpzioniSuccessiveSovrascrivonoIPredefiniti()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(
            ["--preset", "sessione-didattica", "--round", "321", "--seed", "99"]);

        Assert.Equal(321, opzioni.NumeroRound);
        Assert.Equal(99, opzioni.Seed);
    }

    [Fact]
    public void Preset_RifiutaUnNomeSconosciuto()
    {
        ArgumentException eccezione = Assert.Throws<ArgumentException>(() =>
            OpzioniConsole.Parse(["--preset", "inesistente"]));

        Assert.Contains("Preset non riconosciuto", eccezione.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Preset_RifiutaIlNomeMancante()
    {
        ArgumentException eccezione = Assert.Throws<ArgumentException>(() =>
            OpzioniConsole.Parse(["--preset"]));

        Assert.Contains("richiede il nome", eccezione.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SottocomandoReport_RichiedeLaCartella()
    {
        ArgumentException eccezione = Assert.Throws<ArgumentException>(() =>
            OpzioniConsole.Parse(["report"]));

        Assert.Contains("richiede una cartella", eccezione.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("tui")]
    [InlineData("gioco")]
    [InlineData("simulazione")]
    [InlineData("confronto")]
    [InlineData("casino")]
    [InlineData("report")]
    [InlineData("preset")]
    public void AiutoContestuale_EsponeGliArgomentiDocumentati(string argomento)
    {
        string aiuto = AiutoConsole.CreaTestoArgomento(argomento, "\n");

        Assert.StartsWith("AIUTO ", aiuto, StringComparison.Ordinal);
    }

    [Fact]
    public void AiutoGenerale_CorrispondeAlloSnapshotM17_4()
    {
        Assert.Equal(LeggiSnapshot("M17_4_HELP.txt"), AiutoConsole.CreaTesto("\n"));
    }

    [Fact]
    public void AiutoGenerale_ContieneEsempiPerComandiEPreset()
    {
        string aiuto = AiutoConsole.CreaTesto("\n");

        Assert.Contains("preset confronto-conteggio", aiuto, StringComparison.Ordinal);
        Assert.Contains("confronta mazzi", aiuto, StringComparison.Ordinal);
        Assert.Contains("report blackjack-report", aiuto, StringComparison.Ordinal);
    }

    [Fact]
    public void Dashboard_PredefinitiDerivanoAncheLAssicurazione()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(
            ["--casino", "--round", "10", "--assicurazione", "conteggio"]);

        CampiConfigurazioneDashboardTuiBlackjack campi =
            ModelloConfigurazioneDashboardTuiBlackjack.CreaPredefiniti(opzioni, 123);

        Assert.Equal("4", campi.TipoDashboard);
        Assert.Equal("2", campi.Assicurazione);
    }

    [Theory]
    [InlineData("0", nameof(TipoAssicurazioneConsole.Mai))]
    [InlineData("1", nameof(TipoAssicurazioneConsole.Sempre))]
    [InlineData("2", nameof(TipoAssicurazioneConsole.Conteggio))]
    public void Dashboard_AccettaLeTreStrategieAssicurazione(
        string valore,
        string atteso)
    {
        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { TipoDashboard = "4", Assicurazione = valore },
            OpzioniConsole.Parse([]),
            out ConfigurazioneDashboardTuiBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        Assert.Equal(Enum.Parse<TipoAssicurazioneConsole>(atteso), configurazione!.Assicurazione);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("3")]
    public void Dashboard_RifiutaAssicurazioneFuoriContratto(string valore)
    {
        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { Assicurazione = valore },
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains("Assicurazione", errore, StringComparison.Ordinal);
    }

    [Fact]
    public void Dashboard_RiepilogoDichiaraLAssicurazione()
    {
        bool riuscita = ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { TipoDashboard = "4", Assicurazione = "1" },
            OpzioniConsole.Parse([]),
            out ConfigurazioneDashboardTuiBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        Assert.Contains("assicurazione Sempre", ModelloConfigurazioneDashboardTuiBlackjack.CreaRiepilogo(configurazione!), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(89, 34, nameof(ProfiloDimensioniTuiBlackjack.NonSupportato))]
    [InlineData(90, 33, nameof(ProfiloDimensioniTuiBlackjack.NonSupportato))]
    [InlineData(90, 34, nameof(ProfiloDimensioniTuiBlackjack.Compatto))]
    [InlineData(119, 39, nameof(ProfiloDimensioniTuiBlackjack.Compatto))]
    [InlineData(120, 40, nameof(ProfiloDimensioniTuiBlackjack.Completo))]
    public void CompatibilitaUx_ClassificaLeDimensioni(
        int larghezza,
        int altezza,
        string atteso)
    {
        Assert.Equal(
            Enum.Parse<ProfiloDimensioniTuiBlackjack>(atteso),
            CompatibilitaUxTuiBlackjack.ValutaDimensioni(larghezza, altezza));
    }

    [Fact]
    public void CompatibilitaUx_MatriceCorrispondeAlloSnapshotM17_4()
    {
        Assert.Equal(LeggiSnapshot("M17_4_TUI_COMPATIBILITY.txt"), CompatibilitaUxTuiBlackjack.CreaSnapshot());
    }

    [Theory]
    [InlineData(nameof(TipoDashboardTuiBlackjack.Sessione), 1000, 1, nameof(CaricoSimulazioneTuiBlackjack.Ordinario))]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoStrategie), 10000, 1, nameof(CaricoSimulazioneTuiBlackjack.Significativo))]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoConteggio), 100000, 1, nameof(CaricoSimulazioneTuiBlackjack.Elevato))]
    [InlineData(nameof(TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi), 5000, 1, nameof(CaricoSimulazioneTuiBlackjack.Ordinario))]
    [InlineData(nameof(TipoDashboardTuiBlackjack.Casino), 50000, 3, nameof(CaricoSimulazioneTuiBlackjack.Significativo))]
    [InlineData(nameof(TipoDashboardTuiBlackjack.Casino), 100000, 3, nameof(CaricoSimulazioneTuiBlackjack.Elevato))]
    public void CompatibilitaUx_ClassificaIlCaricoSenzaStimareTempi(
        string tipo,
        int round,
        int giocatori,
        string atteso)
    {
        Assert.Equal(
            Enum.Parse<CaricoSimulazioneTuiBlackjack>(atteso),
            CompatibilitaUxTuiBlackjack.ClassificaCarico(
                Enum.Parse<TipoDashboardTuiBlackjack>(tipo),
                round,
                giocatori));
    }

    [Fact]
    public void CompatibilitaUx_MessaggioDimensioniDichiaraIlMinimo()
    {
        string messaggio = CompatibilitaUxTuiBlackjack.CreaMessaggioDimensioni(80, 25);

        Assert.Contains("90x34", messaggio, StringComparison.Ordinal);
    }

    private static CampiConfigurazioneDashboardTuiBlackjack CreaCampiValidi() => new(
        "0",
        "100",
        "12345",
        "6",
        "75",
        "10",
        "95",
        "0",
        "8",
        "3",
        "1",
        "1",
        "0",
        BancoPescaSuSoft17: false);

    private static string LeggiSnapshot(string nomeFile)
    {
        string percorso = Path.Combine(AppContext.BaseDirectory, "Snapshots", nomeFile);
        return File.ReadAllText(percorso).ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
