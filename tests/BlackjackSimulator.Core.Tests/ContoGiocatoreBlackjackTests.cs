using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Tests;

public sealed class ContoGiocatoreBlackjackTests
{
    [Fact]
    public void Costruttore_SaldoNegativo_GeneraErrore()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ContoGiocatoreBlackjack(-0.01m));
    }

    [Fact]
    public void Costruttore_SaldoZero_EConsentito()
    {
        var conto = new ContoGiocatoreBlackjack(0m);

        Assert.Equal(0m, conto.Saldo);
        Assert.Equal(0m, conto.VariazioneNetta);
    }

    [Theory]
    [InlineData("10", true)]
    [InlineData("100", true)]
    [InlineData("100.01", false)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    public void PuoPuntare_ValutaImportoRispettoAlSaldo(string valore, bool atteso)
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        decimal puntata = decimal.Parse(valore, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(atteso, conto.PuoPuntare(puntata));
    }
}
