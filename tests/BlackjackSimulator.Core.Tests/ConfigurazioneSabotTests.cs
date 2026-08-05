using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class ConfigurazioneSabotTests
{
    [Fact]
    public void BlackjackStandard_UsaSeiMazziENessunJolly()
    {
        ConfigurazioneSabot configurazione = ConfigurazioneSabot.BlackjackStandard();

        Assert.Equal(6, configurazione.NumeroMazzi);
        Assert.Equal(0, configurazione.JollyPerMazzo);
        Assert.Equal(0.75, configurazione.Penetrazione);
        Assert.Equal(312, configurazione.CarteTotali);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void Valida_RifiutaNumeroMazziFuoriIntervallo(int numeroMazzi)
    {
        var configurazione = new ConfigurazioneSabot { NumeroMazzi = numeroMazzi };

        Assert.Throws<ArgumentOutOfRangeException>(configurazione.Valida);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void Valida_RifiutaPenetrazioneNonValida(double penetrazione)
    {
        var configurazione = new ConfigurazioneSabot { Penetrazione = penetrazione };

        Assert.Throws<ArgumentOutOfRangeException>(configurazione.Valida);
    }
}
