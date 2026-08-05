using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Tests;

public sealed class SessioneCasinoBlackjackTests
{
    [Fact]
    public void Runner_EsegueTavoloConTreGiocatori()
    {
        RisultatoSessioneCasinoBlackjack risultato = Esegui(200, 12345, 3, 1m, 1m);

        Assert.Equal(3, risultato.Giocatori.Count);
        Assert.Equal(200, risultato.RoundGiocati);
        Assert.All(risultato.Giocatori, giocatore => Assert.Equal(200, giocatore.RoundGiocati));
        Assert.Equal(600m, risultato.PuntatoPerfectPairs);
        Assert.Equal(600m, risultato.PuntatoVentunoPiuTre);
        Assert.Equal(
            risultato.TotalePuntato - risultato.RestituzioneTotale,
            risultato.ProfittoCasino);
    }

    [Fact]
    public void Runner_ConStessoSeedERegole_EReproducibile()
    {
        RisultatoSessioneCasinoBlackjack primo = Esegui(250, 98765, 2, 1m, 1m);
        RisultatoSessioneCasinoBlackjack secondo = Esegui(250, 98765, 2, 1m, 1m);

        Assert.Equal(primo.ProfittoCasino, secondo.ProfittoCasino);
        Assert.Equal(primo.RestituzioneTotale, secondo.RestituzioneTotale);
        Assert.Equal(
            primo.Giocatori.Select(g => g.ProfittoGiocatore),
            secondo.Giocatori.Select(g => g.ProfittoGiocatore));
    }

    [Fact]
    public void Runner_AssicurazioneMai_NonProduceVolumeAssicurativo()
    {
        RisultatoSessioneCasinoBlackjack risultato = Esegui(300, 112233, 2, 0m, 0m);

        Assert.Equal(0m, risultato.PuntatoAssicurazione);
        Assert.All(risultato.Giocatori, giocatore => Assert.Equal(0, giocatore.AssicurazioniGiocate));
    }

    [Fact]
    public void Runner_AssicurazioneSempre_ProduceVolumeAssicurativo()
    {
        var giocatore = new ConfigurazioneGiocatoreCasinoBlackjack(
            "A",
            new StrategiaBaseBlackjack(),
            new StrategiaPuntataFissaBlackjack(10m),
            new StrategiaAssicurazioneSempreBlackjack());
        var configurazione = Configurazione(500, 445566, [giocatore]);

        RisultatoSessioneCasinoBlackjack risultato = new RunnerSessioneCasinoBlackjack().Esegui(configurazione);

        Assert.True(risultato.PuntatoAssicurazione > 0m);
        Assert.True(risultato.Giocatori[0].AssicurazioniGiocate > 0);
    }

    [Fact]
    public void Runner_EsponeMarginiSeparatiFiniti()
    {
        RisultatoSessioneCasinoBlackjack risultato = Esegui(200, 778899, 3, 1m, 1m);

        Assert.True(double.IsFinite(risultato.Margine(CategoriaPuntataCasinoBlackjack.Principale)));
        Assert.True(double.IsFinite(risultato.Margine(CategoriaPuntataCasinoBlackjack.PerfectPairs)));
        Assert.True(double.IsFinite(risultato.Margine(CategoriaPuntataCasinoBlackjack.VentunoPiuTre)));
        Assert.True(double.IsFinite(risultato.MediaProfittoCasinoPerRound));
        Assert.True(double.IsFinite(risultato.TrueCountMedioAllaPuntata));
    }

    [Fact]
    public void Csv_ContieneRigaCasinoERigheGiocatori()
    {
        RisultatoSessioneCasinoBlackjack risultato = Esegui(20, 13579, 2, 1m, 1m);

        string csv = EsportatoreCsvCasinoBlackjack.Esporta(risultato);
        string[] righe = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(4, righe.Length);
        Assert.StartsWith("ambito,giocatore,strategia_gioco", righe[0]);
        Assert.StartsWith("casino,TOTALE", righe[1]);
        Assert.StartsWith("giocatore,Giocatore 1", righe[2]);
    }

    [Fact]
    public void Configurazione_RifiutaGiocatoriDuplicati()
    {
        var baseStrategy = new StrategiaBaseBlackjack();
        var bet = new StrategiaPuntataFissaBlackjack(10m);

        Assert.Throws<ArgumentException>(() => Configurazione(
            10,
            1,
            [
                new ConfigurazioneGiocatoreCasinoBlackjack("A", baseStrategy, bet),
                new ConfigurazioneGiocatoreCasinoBlackjack("a", baseStrategy, bet)
            ]));
    }

    private static RisultatoSessioneCasinoBlackjack Esegui(
        int round,
        int seed,
        int numeroGiocatori,
        decimal perfectPairs,
        decimal ventunoPiuTre)
    {
        var giocatori = Enumerable.Range(1, numeroGiocatori)
            .Select(indice => new ConfigurazioneGiocatoreCasinoBlackjack(
                $"Giocatore {indice}",
                new StrategiaBaseBlackjack(),
                new StrategiaPuntataFissaBlackjack(10m),
                new StrategiaAssicurazioneMaiBlackjack(),
                perfectPairs,
                ventunoPiuTre))
            .ToArray();
        return new RunnerSessioneCasinoBlackjack().Esegui(Configurazione(round, seed, giocatori));
    }

    private static ConfigurazioneSessioneCasinoBlackjack Configurazione(
        int round,
        int seed,
        IEnumerable<ConfigurazioneGiocatoreCasinoBlackjack> giocatori) =>
        new(
            round,
            seed,
            ConfigurazioneSabot.BlackjackStandard(6, 0.75),
            RegoleCasinoBlackjack.DidatticheStandard(RegoleRoundBlackjack.DidatticheS17ConResa()),
            giocatori);
}
