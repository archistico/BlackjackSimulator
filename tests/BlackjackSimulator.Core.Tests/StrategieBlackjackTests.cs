using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Tests;

public sealed class StrategieBlackjackTests
{
    private static readonly AzioneGiocatoreBlackjack[] TutteLeAzioni =
    [
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.Stand,
        AzioneGiocatoreBlackjack.DoubleDown,
        AzioneGiocatoreBlackjack.Split,
        AzioneGiocatoreBlackjack.Surrender
    ];

    [Fact]
    public void StrategiaIngenua_HitSotto17EStandDa17()
    {
        var strategia = new StrategiaIngenuaBlackjack();

        Assert.Equal(AzioneGiocatoreBlackjack.Hit, strategia.ScegliAzione(
            Contesto(Rango.Dieci, Rango.Sei, Rango.Dieci)));
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, strategia.ScegliAzione(
            Contesto(Rango.Dieci, Rango.Sette, Rango.Asso)));
    }

    [Fact]
    public void StrategiaIngenua_IgnoraLeAzioniAvanzate()
    {
        var strategia = new StrategiaIngenuaBlackjack();
        ContestoDecisioneBlackjack contesto = Contesto(Rango.Otto, Rango.Otto, Rango.Sei);

        Assert.Equal(AzioneGiocatoreBlackjack.Hit, strategia.ScegliAzione(contesto));
    }

    [Fact]
    public void StrategiaCasuale_RestituisceSempreUnAzioneConsentita()
    {
        var strategia = new StrategiaCasualeBlackjack(new Random(12345));
        var consentite = new[]
        {
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Surrender
        };
        ContestoDecisioneBlackjack contesto = Contesto(
            Rango.Dieci,
            Rango.Sei,
            Rango.Dieci,
            consentite);

        for (int indice = 0; indice < 50; indice++)
        {
            Assert.Contains(strategia.ScegliAzione(contesto), consentite);
        }
    }

    [Theory]
    [InlineData(Rango.Dieci, Rango.Sei, Rango.Dieci, AzioneGiocatoreBlackjack.Surrender)]
    [InlineData(Rango.Dieci, Rango.Cinque, Rango.Dieci, AzioneGiocatoreBlackjack.Surrender)]
    [InlineData(Rango.Otto, Rango.Otto, Rango.Dieci, AzioneGiocatoreBlackjack.Split)]
    [InlineData(Rango.Asso, Rango.Asso, Rango.Dieci, AzioneGiocatoreBlackjack.Split)]
    [InlineData(Rango.Dieci, Rango.Dieci, Rango.Sei, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Cinque, Rango.Sei, Rango.Dieci, AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(Rango.Cinque, Rango.Sei, Rango.Asso, AzioneGiocatoreBlackjack.Hit)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Quattro, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Tre, AzioneGiocatoreBlackjack.Hit)]
    [InlineData(Rango.Asso, Rango.Sette, Rango.Sei, AzioneGiocatoreBlackjack.DoubleDown)]
    [InlineData(Rango.Asso, Rango.Sette, Rango.Due, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Asso, Rango.Sette, Rango.Nove, AzioneGiocatoreBlackjack.Hit)]
    [InlineData(Rango.Nove, Rango.Nove, Rango.Sette, AzioneGiocatoreBlackjack.Stand)]
    [InlineData(Rango.Nove, Rango.Nove, Rango.Nove, AzioneGiocatoreBlackjack.Split)]
    [InlineData(Rango.Cinque, Rango.Cinque, Rango.Sei, AzioneGiocatoreBlackjack.DoubleDown)]
    public void StrategiaBase_ApplicaLaTabellaPrincipale(
        Rango prima,
        Rango seconda,
        Rango banco,
        AzioneGiocatoreBlackjack attesa)
    {
        var strategia = new StrategiaBaseBlackjack();

        AzioneGiocatoreBlackjack effettiva = strategia.ScegliAzione(Contesto(prima, seconda, banco));

        Assert.Equal(attesa, effettiva);
    }

    [Fact]
    public void StrategiaBase_DoubleNonDisponibile_RipiegaSuHit()
    {
        var strategia = new StrategiaBaseBlackjack();
        ContestoDecisioneBlackjack contesto = Contesto(
            Rango.Cinque,
            Rango.Sei,
            Rango.Sei,
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand]);

        Assert.Equal(AzioneGiocatoreBlackjack.Hit, strategia.ScegliAzione(contesto));
    }

    [Fact]
    public void StrategiaBase_SplitOttoNonDisponibile_UsaLaResaControDieci()
    {
        var strategia = new StrategiaBaseBlackjack();
        ContestoDecisioneBlackjack contesto = Contesto(
            Rango.Otto,
            Rango.Otto,
            Rango.Dieci,
            [
                AzioneGiocatoreBlackjack.Hit,
                AzioneGiocatoreBlackjack.Stand,
                AzioneGiocatoreBlackjack.Surrender
            ]);

        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, strategia.ScegliAzione(contesto));
    }

    [Fact]
    public void Contesto_CopiaCarteEAzioni()
    {
        var carte = new List<Carta> { C(Rango.Dieci), C(Rango.Sei) };
        var azioni = new List<AzioneGiocatoreBlackjack> { AzioneGiocatoreBlackjack.Hit };
        var contesto = new ContestoDecisioneBlackjack(carte, C(Rango.Dieci), azioni);

        carte.Clear();
        azioni.Clear();

        Assert.Equal(2, contesto.CarteGiocatore.Count);
        Assert.Single(contesto.AzioniConsentite);
        Assert.Equal(16, contesto.Totale);
    }

    [Fact]
    public void EsecutoreStrategia_CompletaIlRoundConStrategiaIngenua()
    {
        var round = new RoundBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Dieci), C(Rango.Sei), C(Rango.Sei), C(Rango.Dieci), C(Rango.Cinque), C(Rango.Dieci)),
            new ContoGiocatoreBlackjack(100m),
            RegoleRoundBlackjack.StandardS17());
        round.Avvia(10m);

        EsecutoreStrategiaBlackjack.GiocaTurniGiocatore(round, new StrategiaIngenuaBlackjack());

        Assert.Equal(StatoRoundBlackjack.Terminato, round.Stato);
        Assert.Equal(
            new[] { AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand },
            round.AzioniGiocatore);
    }

    [Fact]
    public void EsecutoreStrategia_RifiutaAzioneNonConsentita()
    {
        var round = new RoundBlackjack(
            new SorgenteCarteFinta(C(Rango.Dieci), C(Rango.Sei), C(Rango.Sette), C(Rango.Dieci)),
            new ContoGiocatoreBlackjack(100m),
            RegoleRoundBlackjack.StandardS17());
        round.Avvia(10m);

        Assert.Throws<InvalidOperationException>(() =>
            EsecutoreStrategiaBlackjack.GiocaTurniGiocatore(round, new StrategiaIllegale()));
    }

    private static ContestoDecisioneBlackjack Contesto(
        Rango prima,
        Rango seconda,
        Rango banco,
        IEnumerable<AzioneGiocatoreBlackjack>? azioni = null) =>
        new(
            [C(prima), C(seconda)],
            C(banco),
            azioni ?? TutteLeAzioni);

    private static Carta C(Rango rango) => new(rango, Seme.Cuori);

    private sealed class StrategiaIllegale : IStrategiaGiocoBlackjack
    {
        public string Nome => "Illegale";

        public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto) =>
            AzioneGiocatoreBlackjack.Split;
    }

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;

        public SorgenteCarteFinta(params Carta[] carte) => _carte = new Queue<Carta>(carte);

        public int CarteRimanenti => _carte.Count;

        public Carta Pesca() => _carte.Dequeue();
    }
}
