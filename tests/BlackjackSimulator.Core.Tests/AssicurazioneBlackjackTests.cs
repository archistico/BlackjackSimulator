using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Tests;

public sealed class AssicurazioneBlackjackTests
{
    [Fact]
    public void AssicurazioneVincente_PagaDueAUno()
    {
        RisultatoPuntataCasinoBlackjack risultato =
            RisultatoPuntataCasinoBlackjack.RisolviAssicurazione(5m, true, 2m);

        Assert.Equal(15m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(10m, risultato.VariazioneNettaGiocatore);
    }

    [Fact]
    public void AssicurazionePersa_PerditaCompleta()
    {
        RisultatoPuntataCasinoBlackjack risultato =
            RisultatoPuntataCasinoBlackjack.RisolviAssicurazione(5m, false, 2m);

        Assert.Equal(0m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(-5m, risultato.VariazioneNettaGiocatore);
    }

    [Fact]
    public void StrategiaMai_NonPunta()
    {
        var strategia = new StrategiaAssicurazioneMaiBlackjack();
        Assert.Equal(0m, strategia.DeterminaPuntata(Contesto(trueCount: 10)));
    }

    [Fact]
    public void StrategiaSempre_PuntaIlMassimo()
    {
        var strategia = new StrategiaAssicurazioneSempreBlackjack();
        Assert.Equal(5m, strategia.DeterminaPuntata(Contesto(trueCount: -10)));
    }

    [Theory]
    [InlineData(2, "0")]
    [InlineData(3, "5")]
    [InlineData(5, "5")]
    public void StrategiaHiLo_UsaLaSogliaTre(int trueCount, string attesoTesto)
    {
        decimal atteso = decimal.Parse(attesoTesto, System.Globalization.CultureInfo.InvariantCulture);
        var strategia = new StrategiaAssicurazioneHiLoBlackjack();
        Assert.Equal(atteso, strategia.DeterminaPuntata(Contesto(trueCount)));
    }

    [Fact]
    public void Contesto_RichiedeAssoScoperto()
    {
        Assert.Throws<ArgumentException>(() => new ContestoAssicurazioneBlackjack(
            10m,
            5m,
            new Carta(Rango.Dieci, Seme.Picche)));
    }

    private static ContestoAssicurazioneBlackjack Contesto(int trueCount)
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
        return new ContestoAssicurazioneBlackjack(
            10m,
            5m,
            new Carta(Rango.Asso, Seme.Picche),
            stato);
    }
}
