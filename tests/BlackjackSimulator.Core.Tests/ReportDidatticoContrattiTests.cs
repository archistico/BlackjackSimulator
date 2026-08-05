using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Reporting;

namespace BlackjackSimulator.Core.Tests;

public sealed class ReportDidatticoContrattiTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ConfigurazioneRifiutaUnitaBaseNonPositiva(int valore) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Crea(unitaBase: valore));

    [Theory]
    [InlineData(0)]
    [InlineData(101)]
    public void ConfigurazioneRifiutaSpreadFuoriContratto(int valore) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Crea(unitaMassime: valore));

    [Theory]
    [InlineData(0)]
    [InlineData(8)]
    public void ConfigurazioneRifiutaGiocatoriCasinoFuoriContratto(int valore) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Crea(giocatori: valore));

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void ConfigurazioneRifiutaSideBetNegative(int valore) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Crea(perfectPairs: valore));

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(8)]
    public void GeneratoreConfrontaTuttiINumeriDiMazziPrevisti(int mazzi)
    {
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Crea());
        Assert.Contains(dataset.ConfrontoNumeroMazzi, risultato => risultato.NumeroMazzi == mazzi);
    }

    [Theory]
    [InlineData(TipoStrategiaReportDidattico.Base)]
    [InlineData(TipoStrategiaReportDidattico.Ingenua)]
    [InlineData(TipoStrategiaReportDidattico.Casuale)]
    [InlineData(TipoStrategiaReportDidattico.ConteggioHiLo)]
    public void GeneratoreSupportaTutteLeStrategiePrincipali(TipoStrategiaReportDidattico strategia)
    {
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Crea(strategia: strategia));
        Assert.Equal(30, dataset.SessionePrincipale.RoundGiocati);
        Assert.NotEmpty(dataset.Andamento);
    }


    [Theory]
    [InlineData(0.50)]
    [InlineData(0.65)]
    [InlineData(0.75)]
    [InlineData(0.85)]
    public void GeneratoreConfrontaLePenetrazioniPreviste(double penetrazione)
    {
        DatasetReportDidattico dataset = new GeneratoreDatasetReportDidattico().Genera(Crea());
        Assert.Contains(dataset.ConfrontoPenetrazione,
            risultato => Math.Abs(risultato.Penetrazione - penetrazione) < 0.000001d);
    }

    private static ConfigurazioneReportDidattico Crea(
        TipoStrategiaReportDidattico strategia = TipoStrategiaReportDidattico.Base,
        decimal unitaBase = 1m,
        int unitaMassime = 8,
        int giocatori = 3,
        decimal perfectPairs = 0.1m) =>
        new(
            new ConfigurazioneSessioneBlackjack(
                30,
                42,
                ConfigurazioneSabot.BlackjackStandard(6, 0.75),
                RegoleRoundBlackjack.DidatticheS17ConResa()),
            strategia,
            unitaBase,
            unitaMassime,
            numeroSessioniDistribuzione: 2,
            roundPerSessioneDistribuzione: 10,
            massimoPuntiAndamento: 10,
            numeroGiocatoriCasino: giocatori,
            puntataPerfectPairs: perfectPairs,
            puntataVentunoPiuTre: 0.1m);
}
