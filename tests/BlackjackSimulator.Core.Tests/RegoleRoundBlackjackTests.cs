using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Tests;

public sealed class RegoleRoundBlackjackTests
{
    [Fact]
    public void Costruttore_RegoleBancoNull_GeneraErrore()
    {
        Assert.Throws<ArgumentNullException>(() => new RegoleRoundBlackjack(null!));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void Costruttore_MoltiplicatoreNonPositivo_GeneraErrore(string valore)
    {
        decimal moltiplicatore = decimal.Parse(valore, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RegoleRoundBlackjack(RegoleBancoBlackjack.StaSuSoft17(), moltiplicatore));
    }

    [Fact]
    public void StandardS17_UsaPagamentoTreADueEBancoS17()
    {
        RegoleRoundBlackjack regole = RegoleRoundBlackjack.StandardS17();

        Assert.False(regole.RegoleBanco.PescaSuSoft17);
        Assert.Equal(1.5m, regole.MoltiplicatoreVincitaBlackjack);
    }

    [Fact]
    public void StandardH17_AbilitaLaPescaSulSoft17()
    {
        RegoleRoundBlackjack regole = RegoleRoundBlackjack.StandardH17();

        Assert.True(regole.RegoleBanco.PescaSuSoft17);
    }
}
