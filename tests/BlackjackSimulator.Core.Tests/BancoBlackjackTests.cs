using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class BancoBlackjackTests
{
    [Fact]
    public void Costruttore_RegoleNull_GeneraErrore()
    {
        Assert.Throws<ArgumentNullException>(() => new BancoBlackjack(null!));
    }

    [Fact]
    public void DistribuisciCarteIniziali_MemorizzaCartaScopertaECoperta()
    {
        var banco = CreaBancoS17();
        Carta scoperta = CreaCarta(Rango.Dieci);
        Carta coperta = CreaCarta(Rango.Sette);

        banco.DistribuisciCarteIniziali(scoperta, coperta);

        Assert.True(banco.HaCarteIniziali);
        Assert.Same(scoperta, banco.CartaScoperta);
        Assert.Same(coperta, banco.CartaCoperta);
        Assert.Equal(17, banco.TotaleMigliore);
        Assert.False(banco.CartaCopertaRivelata);
    }

    [Fact]
    public void DistribuisciCarteIniziali_DueVolte_GeneraErrore()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Dieci), CreaCarta(Rango.Sette));

        Assert.Throws<InvalidOperationException>(() =>
            banco.DistribuisciCarteIniziali(CreaCarta(Rango.Cinque), CreaCarta(Rango.Sei)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void DistribuisciCarteIniziali_ConJolly_GeneraErroreSenzaModificareIlBanco(bool jollyScoperto)
    {
        var banco = CreaBancoS17();
        Carta scoperta = jollyScoperto ? Carta.CreaJolly() : CreaCarta(Rango.Dieci);
        Carta coperta = jollyScoperto ? CreaCarta(Rango.Sette) : Carta.CreaJolly();

        Assert.Throws<ArgumentException>(() => banco.DistribuisciCarteIniziali(scoperta, coperta));
        Assert.False(banco.HaCarteIniziali);
        Assert.Empty(banco.Carte);
    }

    [Fact]
    public void CarteVisibili_PrimaDellaRivelazione_MostraSoloLaCartaScoperta()
    {
        var banco = CreaBancoS17();
        Carta scoperta = CreaCarta(Rango.Nove);
        banco.DistribuisciCarteIniziali(scoperta, CreaCarta(Rango.Otto));

        IReadOnlyList<Carta> visibili = banco.CarteVisibili();

        Carta carta = Assert.Single(visibili);
        Assert.Same(scoperta, carta);
    }

    [Fact]
    public void RivelaCartaCoperta_RendeVisibileTuttaLaMano()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Nove), CreaCarta(Rango.Otto));

        banco.RivelaCartaCoperta();

        Assert.True(banco.CartaCopertaRivelata);
        Assert.Equal(2, banco.CarteVisibili().Count);
    }

    [Fact]
    public void OperazioniPrimaDellaDistribuzione_GeneranoErrore()
    {
        var banco = CreaBancoS17();

        Assert.Throws<InvalidOperationException>(() => banco.CarteVisibili());
        Assert.Throws<InvalidOperationException>(() => banco.RivelaCartaCoperta());
        Assert.Throws<InvalidOperationException>(() => banco.DevePescare());
    }

    [Theory]
    [InlineData(Rango.Sei, true)]
    [InlineData(Rango.Sette, false)]
    [InlineData(Rango.Otto, false)]
    public void DevePescare_ConDieciECartaHard_ApplicaLaSogliaDiciassette(
        Rango secondaCarta,
        bool atteso)
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Dieci), CreaCarta(secondaCarta));

        Assert.Equal(atteso, banco.DevePescare());
    }

    [Fact]
    public void DevePescare_Soft17ConRegolaS17_RestituisceFalse()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Asso), CreaCarta(Rango.Sei));

        Assert.True(banco.IsSoft);
        Assert.False(banco.DevePescare());
    }

    [Fact]
    public void DevePescare_Soft17ConRegolaH17_RestituisceTrue()
    {
        var banco = CreaBancoH17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Asso), CreaCarta(Rango.Sei));

        Assert.True(banco.IsSoft);
        Assert.True(banco.DevePescare());
    }

    [Fact]
    public void DevePescare_BlackjackNaturale_RestituisceFalse()
    {
        var banco = CreaBancoH17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Asso), CreaCarta(Rango.Re));

        Assert.True(banco.IsBlackjackNaturale);
        Assert.False(banco.DevePescare());
    }

    [Fact]
    public void Gioca_Hard16PescaAssoEStaSuHard17()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Dieci), CreaCarta(Rango.Sei));
        var sorgente = new SorgenteCarteFinta(CreaCarta(Rango.Asso), CreaCarta(Rango.Cinque));

        IReadOnlyList<Carta> pescate = banco.Gioca(sorgente);

        Assert.Single(pescate);
        Assert.Equal(17, banco.TotaleMigliore);
        Assert.False(banco.IsSoft);
        Assert.True(banco.CartaCopertaRivelata);
        Assert.Equal(1, sorgente.CarteRimanenti);
    }

    [Fact]
    public void Gioca_Soft17H17PescaDueEStaSuDiciannove()
    {
        var banco = CreaBancoH17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Asso), CreaCarta(Rango.Sei));
        var sorgente = new SorgenteCarteFinta(CreaCarta(Rango.Due));

        IReadOnlyList<Carta> pescate = banco.Gioca(sorgente);

        Assert.Single(pescate);
        Assert.Equal(19, banco.TotaleMigliore);
        Assert.True(banco.IsSoft);
        Assert.False(banco.DevePescare());
    }

    [Fact]
    public void Gioca_PescaPiuCarteFinoADiciassette()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Cinque), CreaCarta(Rango.Cinque));
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Due),
            CreaCarta(Rango.Due),
            CreaCarta(Rango.Tre),
            CreaCarta(Rango.Re));

        IReadOnlyList<Carta> pescate = banco.Gioca(sorgente);

        Assert.Equal(3, pescate.Count);
        Assert.Equal(17, banco.TotaleMigliore);
        Assert.Equal(1, sorgente.CarteRimanenti);
    }

    [Fact]
    public void Gioca_PuoSballareEQuindiSiFerma()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Dieci), CreaCarta(Rango.Sei));
        var sorgente = new SorgenteCarteFinta(CreaCarta(Rango.Re), CreaCarta(Rango.Asso));

        IReadOnlyList<Carta> pescate = banco.Gioca(sorgente);

        Assert.Single(pescate);
        Assert.Equal(26, banco.TotaleMigliore);
        Assert.True(banco.IsSballato);
        Assert.False(banco.DevePescare());
        Assert.Equal(1, sorgente.CarteRimanenti);
    }

    [Fact]
    public void Gioca_QuandoIlBancoDevePescareMaLaSorgenteEVuota_PropagaErrore()
    {
        var banco = CreaBancoS17();
        banco.DistribuisciCarteIniziali(CreaCarta(Rango.Dieci), CreaCarta(Rango.Sei));
        var sorgente = new SorgenteCarteFinta();

        Assert.Throws<InvalidOperationException>(() => banco.Gioca(sorgente));
        Assert.True(banco.CartaCopertaRivelata);
        Assert.Equal(16, banco.TotaleMigliore);
    }

    private static BancoBlackjack CreaBancoS17() =>
        new(RegoleBancoBlackjack.StaSuSoft17());

    private static BancoBlackjack CreaBancoH17() =>
        new(RegoleBancoBlackjack.PescaSuSoft17Attivo());

    private static Carta CreaCarta(Rango rango) => new(rango, Seme.Cuori);

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;

        public SorgenteCarteFinta(params Carta[] carte)
        {
            _carte = new Queue<Carta>(carte);
        }

        public int CarteRimanenti => _carte.Count;

        public Carta Pesca()
        {
            if (_carte.Count == 0)
            {
                throw new InvalidOperationException("La sorgente di test non contiene altre carte.");
            }

            return _carte.Dequeue();
        }
    }
}
