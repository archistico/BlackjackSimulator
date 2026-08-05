using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Tests;

public sealed class SessioneMonteCarloTests
{
    [Fact]
    public void Configurazione_RifiutaNumeroRoundNonPositivo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Configurazione(numeroRound: 0));
    }

    [Fact]
    public void PuntataFissa_RestaSeparataDallaStrategiaDiGioco()
    {
        var puntata = new StrategiaPuntataFissaBlackjack(7.5m);
        var contesto = new ContestoPuntataBlackjack(3, -10m, 30m, 2);

        Assert.Equal(7.5m, puntata.DeterminaPuntata(contesto));
        Assert.Equal("Fissa 7.5", puntata.Nome);
    }

    [Fact]
    public void Runner_ProduceMetricheCoerentiERimescolaAllaCartaDiTaglio()
    {
        RisultatoSessioneBlackjack risultato = EseguiBase(numeroRound: 300, seed: 12345);

        Assert.Equal(300, risultato.RoundGiocati);
        Assert.Equal(
            risultato.ManiGiocate,
            risultato.Vittorie + risultato.Perdite + risultato.Push);
        Assert.True(risultato.NumeroRimescolamenti > 0);
        Assert.True(risultato.TotalePuntato >= 3_000m);
        Assert.Equal(-risultato.ProfittoGiocatore, risultato.ProfittoBanco);
        Assert.Equal(
            (double)(risultato.RestituzioneTotale / risultato.TotalePuntato),
            risultato.Rtp,
            precision: 12);
        Assert.Equal(
            risultato.MediaProfittoPerRound,
            (double)risultato.ProfittoGiocatore / risultato.RoundGiocati,
            precision: 12);
        Assert.True(risultato.IntervalloConfidenzaMedia.LimiteInferiore <= risultato.MediaProfittoPerRound);
        Assert.True(risultato.IntervalloConfidenzaMedia.LimiteSuperiore >= risultato.MediaProfittoPerRound);
    }

    [Fact]
    public void Runner_StessoSeedProduceRisultatoIdentico()
    {
        RisultatoSessioneBlackjack primo = EseguiBase(numeroRound: 200, seed: 98765);
        RisultatoSessioneBlackjack secondo = EseguiBase(numeroRound: 200, seed: 98765);

        Assert.Equal(primo, secondo);
    }

    [Fact]
    public void Runner_StrategiaCasualeConSeedSeparatoERiproducibile()
    {
        ConfigurazioneSessioneBlackjack configurazione = Configurazione(150, 24680);
        var runner = new RunnerSessioneBlackjack();
        var puntata = new StrategiaPuntataFissaBlackjack(10m);

        RisultatoSessioneBlackjack primo = runner.Esegui(
            configurazione,
            new StrategiaCasualeBlackjack(new Random(configurazione.Seed ^ 0x4B1AC)),
            puntata);
        RisultatoSessioneBlackjack secondo = runner.Esegui(
            configurazione,
            new StrategiaCasualeBlackjack(new Random(configurazione.Seed ^ 0x4B1AC)),
            puntata);

        Assert.Equal(primo, secondo);
    }

    [Fact]
    public void Confronto_EsegueCasualeIngenuaEBaseConLaStessaConfigurazione()
    {
        IReadOnlyList<RisultatoSessioneBlackjack> risultati = ConfrontoStrategieBlackjack.Esegui(
            Configurazione(50, 13579),
            new StrategiaPuntataFissaBlackjack(10m));

        Assert.Equal(3, risultati.Count);
        Assert.Equal(3, risultati.Select(risultato => risultato.NomeStrategiaGioco).Distinct().Count());
        Assert.All(risultati, risultato => Assert.Equal(50, risultato.RoundGiocati));
        Assert.All(risultati, risultato => Assert.Equal(13579, risultato.Seed));
    }

    [Fact]
    public void Csv_UsaIntestazioneStabileEFormatoInvariant()
    {
        RisultatoSessioneBlackjack risultato = EseguiBase(numeroRound: 10, seed: 1122);

        string csv = EsportatoreCsvSessioniBlackjack.Esporta([risultato]);
        string[] righe = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(2, righe.Length);
        Assert.StartsWith("strategia_gioco,strategia_puntata,seed,round", righe[0]);
        Assert.Contains(",1122,10,", righe[1]);
        Assert.DoesNotContain(';', csv);
    }

    [Fact]
    public void Runner_RifiutaPuntataNonPositivaRestituitaDallaStrategia()
    {
        var runner = new RunnerSessioneBlackjack();

        Assert.Throws<InvalidOperationException>(() => runner.Esegui(
            Configurazione(1, 1),
            new StrategiaIngenuaBlackjack(),
            new StrategiaPuntataNonValida()));
    }

    private static RisultatoSessioneBlackjack EseguiBase(int numeroRound, int seed) =>
        new RunnerSessioneBlackjack().Esegui(
            Configurazione(numeroRound, seed),
            new StrategiaBaseBlackjack(),
            new StrategiaPuntataFissaBlackjack(10m));

    private static ConfigurazioneSessioneBlackjack Configurazione(
        int numeroRound,
        int seed = 12345) =>
        new(
            numeroRound,
            seed,
            ConfigurazioneSabot.BlackjackStandard(numeroMazzi: 6, penetrazione: 0.75),
            RegoleRoundBlackjack.DidatticheS17ConResa());

    private sealed class StrategiaPuntataNonValida : IStrategiaPuntataBlackjack
    {
        public string Nome => "Non valida";

        public decimal DeterminaPuntata(ContestoPuntataBlackjack contesto) => 0m;
    }
}
