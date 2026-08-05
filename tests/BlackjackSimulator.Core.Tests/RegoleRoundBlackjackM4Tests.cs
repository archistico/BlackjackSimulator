using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Tests;

public sealed class RegoleRoundBlackjackM4Tests
{
    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void Costruttore_NumeroMassimoManiFuoriIntervallo_GeneraErrore(int numeroMani)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            numeroMassimoManiDopoSplit: numeroMani));
    }

    [Fact]
    public void StandardS17_AbilitaDoubleSplitMaNonResa()
    {
        RegoleRoundBlackjack regole = RegoleRoundBlackjack.StandardS17();

        Assert.True(regole.RaddoppioConsentito);
        Assert.True(regole.RaddoppioDopoSplitConsentito);
        Assert.True(regole.SplitConsentito);
        Assert.True(regole.UnaCartaSuAssiDivisi);
        Assert.Equal(4, regole.NumeroMassimoManiDopoSplit);
        Assert.False(regole.ResaTardivaConsentita);
    }

    [Fact]
    public void DidatticheS17ConResa_AbilitaLaResaTardiva()
    {
        Assert.True(RegoleRoundBlackjack.DidatticheS17ConResa().ResaTardivaConsentita);
    }
}
