using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Tests;

public sealed class ConteggioHiLoTests
{
    private static readonly AzioneGiocatoreBlackjack[] AzioniStandard =
    [
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.Stand,
        AzioneGiocatoreBlackjack.DoubleDown
    ];

    [Theory]
    [InlineData(Rango.Due, 1)]
    [InlineData(Rango.Sei, 1)]
    [InlineData(Rango.Sette, 0)]
    [InlineData(Rango.Nove, 0)]
    [InlineData(Rango.Dieci, -1)]
    [InlineData(Rango.Re, -1)]
    [InlineData(Rango.Asso, -1)]
    public void ValoreHiLo_ClassificaCorrettamenteLeCarte(Rango rango, int atteso)
    {
        Assert.Equal(atteso, ContatoreHiLo.ValoreHiLo(rango));
    }

    [Fact]
    public void Contatore_CalcolaRunningETrueCount()
    {
        var contatore = new ContatoreHiLo();
        contatore.CartaDiventataVisibile(C(Rango.Due));
        contatore.CartaDiventataVisibile(C(Rango.Cinque));
        contatore.CartaDiventataVisibile(C(Rango.Re));

        StatoConteggioHiLo stato = contatore.CreaStato(carteRimanenti: 104, carteTotali: 156);

        Assert.Equal(1, stato.RunningCount);
        Assert.Equal(0.5d, stato.TrueCount, precision: 12);
        Assert.Equal(0, stato.TrueCountIntero);
        Assert.Equal(3, stato.CarteVisibiliConteggiate);
        Assert.Equal(1d / 3d, stato.PenetrazioneEffettiva, precision: 12);
    }

    [Fact]
    public void Contatore_ResetAzzeraLoStato()
    {
        var contatore = new ContatoreHiLo();
        contatore.CartaDiventataVisibile(C(Rango.Due));

        contatore.Reset();

        Assert.Equal(0, contatore.RunningCount);
        Assert.Equal(0, contatore.CarteVisibiliConteggiate);
    }

    [Fact]
    public void Round_NonContaLaCartaCopertaPrimaDellaRivelazione()
    {
        var contatore = new ContatoreHiLo();
        var round = new RoundBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Due),
                C(Rango.Sei),
                C(Rango.Tre),
                C(Rango.Re),
                C(Rango.Cinque)),
            new ContoGiocatoreBlackjack(100m),
            RegoleRoundBlackjack.StandardS17(),
            contatore);

        round.Avvia(10m);

        Assert.Equal(3, contatore.RunningCount);
        Assert.Equal(3, contatore.CarteVisibiliConteggiate);

        round.Stand();

        Assert.Equal(3, contatore.RunningCount);
        Assert.Equal(5, contatore.CarteVisibiliConteggiate);
    }

    [Theory]
    [InlineData(-5, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(3, 4)]
    [InlineData(4, 6)]
    [InlineData(5, 8)]
    public void SpreadHiLo_ApplicaLaScalaDidattica(int trueCount, int unitaAttese)
    {
        var strategia = new StrategiaPuntataSpreadHiLoBlackjack(10m, 8);

        Assert.Equal(unitaAttese, strategia.CalcolaUnita(trueCount));
    }

    [Fact]
    public void SpreadHiLo_RispettaIlMassimoConfigurato()
    {
        var strategia = new StrategiaPuntataSpreadHiLoBlackjack(10m, 5);
        var stato = new StatoConteggioHiLo(10, 5d, 5, 20, 104, 312, 2d, 2d / 3d);
        var contesto = new ContestoPuntataBlackjack(1, 0m, 10m, 1, stato);

        Assert.Equal(50m, strategia.DeterminaPuntata(contesto));
    }

    [Theory]
    [InlineData(Rango.Dieci, Rango.Sei, Rango.Dieci, 0, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Dieci, Rango.Cinque, Rango.Dieci, 4, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Tre, 2, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Due, 3, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Sei, Rango.Cinque, Rango.Asso, 1, AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(Rango.Cinque, Rango.Cinque, Rango.Dieci, 4, AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(Rango.Cinque, Rango.Quattro, Rango.Due, 1, AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(Rango.Dieci, Rango.Tre, Rango.Due, -1, AzioneGiocatoreBlackjack.Hit)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Quattro, 0, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Quattro, -1, AzioneGiocatoreBlackjack.Hit)]
    public void StrategiaConteggio_ApplicaLeDeviazioniPrincipali(
        Rango prima,
        Rango seconda,
        Rango banco,
        int trueCount,
        AzioneGiocatoreBlackjack attesa)
    {
        var strategia = new StrategiaConteggioHiLoBlackjack();
        ContestoDecisioneBlackjack contesto = Contesto(prima, seconda, banco, trueCount);

        Assert.Equal(attesa, strategia.ScegliAzione(contesto));
    }

    [Fact]
    public void StrategiaConteggio_SenzaStatoUsaLaStrategiaBase()
    {
        var strategiaConteggio = new StrategiaConteggioHiLoBlackjack();
        var strategiaBase = new StrategiaBaseBlackjack();
        var contesto = new ContestoDecisioneBlackjack(
            [C(Rango.Dieci), C(Rango.Sei)],
            C(Rango.Dieci),
            AzioniStandard);

        Assert.Equal(
            strategiaBase.ScegliAzione(contesto),
            strategiaConteggio.ScegliAzione(contesto));
    }

    [Fact]
    public void Runner_EsponeMetricheDelConteggioEPuntataMedia()
    {
        var configurazione = Configurazione(numeroRound: 250, numeroMazzi: 6, seed: 12345);
        RisultatoSessioneBlackjack risultato = new RunnerSessioneBlackjack().Esegui(
            configurazione,
            new StrategiaConteggioHiLoBlackjack(),
            new StrategiaPuntataSpreadHiLoBlackjack(10m, 8));

        Assert.Equal(6, risultato.NumeroMazzi);
        Assert.True(double.IsFinite(risultato.TrueCountMedioAllaPuntata));
        Assert.True(risultato.TrueCountMinimoAllaPuntata <= risultato.TrueCountMassimoAllaPuntata);
        Assert.InRange(risultato.RoundConTrueCountPositivo, 0, risultato.RoundGiocati);
        Assert.Equal(
            risultato.TotalePuntato / risultato.RoundGiocati,
            risultato.PuntataMedia);
    }

    [Fact]
    public void ConfrontoConteggio_SeparaBaseDeviazioniESpread()
    {
        IReadOnlyList<RisultatoSessioneBlackjack> risultati = ConfrontoConteggioBlackjack.Esegui(
            Configurazione(100, 6, 24680),
            10m,
            8);

        Assert.Equal(3, risultati.Count);
        Assert.Equal("Base tabellare multi-deck", risultati[0].NomeStrategiaGioco);
        Assert.Equal("Hi-Lo con deviazioni principali", risultati[1].NomeStrategiaGioco);
        Assert.Contains("Hi-Lo 1-8", risultati[2].NomeStrategiaPuntata);
    }

    [Fact]
    public void ConfrontoNumeroMazzi_ProduceUnoDueQuattroSeiOtto()
    {
        IReadOnlyList<RisultatoSessioneBlackjack> risultati = ConfrontoNumeroMazziBlackjack.Esegui(
            50,
            13579,
            0.75,
            RegoleRoundBlackjack.DidatticheS17ConResa(),
            10m,
            8);

        Assert.Equal(new[] { 1, 2, 4, 6, 8 }, risultati.Select(r => r.NumeroMazzi));
        Assert.All(risultati, risultato => Assert.Equal(50, risultato.RoundGiocati));
    }

    private static ConfigurazioneSessioneBlackjack Configurazione(
        int numeroRound,
        int numeroMazzi,
        int seed) =>
        new(
            numeroRound,
            seed,
            ConfigurazioneSabot.BlackjackStandard(numeroMazzi, 0.75),
            RegoleRoundBlackjack.DidatticheS17ConResa());


    [Fact]
    public void StrategiaConteggio_CoppiaNonSplittabile_ApplicaLaDeviazioneHard()
    {
        var strategia = new StrategiaConteggioHiLoBlackjack();
        var contesto = new ContestoDecisioneBlackjack(
            [C(Rango.Sei), C(Rango.Sei)],
            C(Rango.Tre),
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            conteggioHiLo: new StatoConteggioHiLo(
                runningCount: 4,
                trueCount: 2d,
                trueCountIntero: 2,
                carteVisibiliConteggiate: 20,
                carteRimanenti: 104,
                carteTotali: 312,
                mazziResiduiStimati: 2d,
                penetrazioneEffettiva: 2d / 3d));

        Assert.Equal(AzioneGiocatoreBlackjack.Stand, strategia.ScegliAzione(contesto));
    }

    private static ContestoDecisioneBlackjack Contesto(
        Rango prima,
        Rango seconda,
        Rango banco,
        int trueCount)
    {
        var stato = new StatoConteggioHiLo(
            trueCount * 2,
            trueCount,
            trueCount,
            20,
            104,
            312,
            2d,
            2d / 3d);
        return new ContestoDecisioneBlackjack(
            [C(prima), C(seconda)],
            C(banco),
            AzioniStandard,
            conteggioHiLo: stato);
    }

    private static Carta C(Rango rango) => new(rango, Seme.Cuori);

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;

        public SorgenteCarteFinta(params Carta[] carte) =>
            _carte = new Queue<Carta>(carte);

        public int CarteRimanenti => _carte.Count;

        public Carta Pesca() => _carte.Dequeue();
    }
}
