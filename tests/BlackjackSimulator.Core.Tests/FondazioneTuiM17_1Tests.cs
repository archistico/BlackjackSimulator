using BlackjackSimulator.ConsoleApp;

namespace BlackjackSimulator.Core.Tests;

public sealed class FondazioneTuiM17_1Tests
{
    [Fact]
    public void Parse_RiconosceLaModalitaTui()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(["--tui"]);

        Assert.True(opzioni.ModalitaTui);
        Assert.False(opzioni.MostraAiuto);
    }

    [Fact]
    public void Parse_TuiConHelpMostraLAiutoSenzaAvviareOperazioni()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse(["--tui", "--help"]);

        Assert.True(opzioni.ModalitaTui);
        Assert.True(opzioni.MostraAiuto);
    }

    [Fact]
    public void Parse_TuiRifiutaOpzioniOperativeConcorrenti()
    {
        ArgumentException eccezione = Assert.Throws<ArgumentException>(() =>
            OpzioniConsole.Parse(["--tui", "--round", "100"]));

        Assert.Contains("--tui deve essere usato da solo", eccezione.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Aiuto_ElencaTuiUnaSolaVolta()
    {
        string aiuto = AiutoConsole.CreaTesto("\n");

        Assert.Equal(1, aiuto.Split("--tui", StringSplitOptions.None).Length - 1);
    }

    [Fact]
    public void Aiuto_CorrispondeAlloSnapshotCorrente()
    {
        string atteso = LeggiSnapshot("M17_4_HELP.txt");
        string effettivo = AiutoConsole.CreaTesto("\n");

        Assert.Equal(atteso, effettivo);
    }


    [Fact]
    public void Aiuto_RiepilogoTuiRestaCentralizzato()
    {
        string riepilogo = AiutoConsole.CreaRiepilogoTui();

        Assert.Contains("--tui", riepilogo, StringComparison.Ordinal);
        Assert.Contains("--gioca", riepilogo, StringComparison.Ordinal);
        Assert.Contains("--help", riepilogo, StringComparison.Ordinal);
    }

    [Fact]
    public void CatalogoTui_EsponeLeSeiAzioniCorrenti()
    {
        Assert.Equal(6, CatalogoNavigazioneTui.Tutte.Count);
        Assert.Equal(AzioneNavigazioneTui.PartitaAssistita, CatalogoNavigazioneTui.Tutte[0].Azione);
        Assert.Equal(AzioneNavigazioneTui.DashboardSimulazioni, CatalogoNavigazioneTui.Tutte[1].Azione);
        Assert.Equal(AzioneNavigazioneTui.PresetDidattici, CatalogoNavigazioneTui.Tutte[2].Azione);
        Assert.Equal(AzioneNavigazioneTui.Dimostrazione, CatalogoNavigazioneTui.Tutte[3].Azione);
        Assert.Equal(AzioneNavigazioneTui.Aiuto, CatalogoNavigazioneTui.Tutte[4].Azione);
        Assert.Equal(AzioneNavigazioneTui.Esci, CatalogoNavigazioneTui.Tutte[5].Azione);
    }

    [Fact]
    public void CatalogoTui_UsaIdentificatoriUnivoci()
    {
        IReadOnlyList<string> identificatori = CatalogoNavigazioneTui.Tutte.Select(voce => voce.Id).ToArray();

        Assert.Equal(identificatori.Count, identificatori.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void CatalogoTui_UsaScorciatoieUnivoche()
    {
        IReadOnlyList<string> scorciatoie = CatalogoNavigazioneTui.Tutte.Select(voce => voce.Scorciatoia).ToArray();

        Assert.Equal(scorciatoie.Count, scorciatoie.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Fact]
    public void CatalogoTui_CorrispondeAlloSnapshotCorrente()
    {
        string atteso = LeggiSnapshot("M17_4_TUI_NAVIGATION.txt");

        Assert.Equal(atteso, CatalogoNavigazioneTui.CreaSnapshot());
    }

    [Fact]
    public void CompatibilitaTerminale_AccettaUnTerminaleInterattivoNonReindirizzato()
    {
        Assert.True(CompatibilitaTerminaleTui.PuoAvviare(
            inputReindirizzato: false,
            outputReindirizzato: false,
            ambienteInterattivo: true));
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    public void CompatibilitaTerminale_RifiutaContestiNonInterattivi(
        bool inputReindirizzato,
        bool outputReindirizzato,
        bool ambienteInterattivo)
    {
        Assert.False(CompatibilitaTerminaleTui.PuoAvviare(
            inputReindirizzato,
            outputReindirizzato,
            ambienteInterattivo));
    }

    private static string LeggiSnapshot(string nomeFile)
    {
        string percorso = Path.Combine(AppContext.BaseDirectory, "Snapshots", nomeFile);
        return File.ReadAllText(percorso).ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
