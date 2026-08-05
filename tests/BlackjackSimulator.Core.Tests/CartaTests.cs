using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class CartaTests
{
    [Theory]
    [InlineData(Rango.Asso, 1)]
    [InlineData(Rango.Due, 2)]
    [InlineData(Rango.Nove, 9)]
    [InlineData(Rango.Dieci, 10)]
    [InlineData(Rango.Fante, 10)]
    [InlineData(Rango.Donna, 10)]
    [InlineData(Rango.Re, 10)]
    public void Valore_RestituisceIlValoreBaseAtteso(Rango rango, int valoreAtteso)
    {
        var carta = new Carta(rango, Seme.Cuori);

        Assert.Equal(valoreAtteso, carta.Valore);
    }

    [Fact]
    public void CreaJolly_CreaUnaCartaSenzaSemeEConValoreZero()
    {
        Carta carta = Carta.CreaJolly();

        Assert.True(carta.IsJolly);
        Assert.Null(carta.Seme);
        Assert.Equal(0, carta.Valore);
        Assert.Equal("🃏 Jolly", carta.ToString());
    }

    [Fact]
    public void Costruttore_RifiutaJollyConSeme()
    {
        Assert.Throws<ArgumentException>(() => new Carta(Rango.Jolly, Seme.Picche));
    }

    [Fact]
    public void Costruttore_RifiutaCartaOrdinariaSenzaSeme()
    {
        Assert.Throws<ArgumentException>(() => new Carta(Rango.Re, null));
    }

    [Theory]
    [InlineData(Seme.Cuori, "♥")]
    [InlineData(Seme.Quadri, "♦")]
    [InlineData(Seme.Fiori, "♣")]
    [InlineData(Seme.Picche, "♠")]
    public void Simbolo_RestituisceIlSimboloAtteso(Seme seme, string simboloAtteso)
    {
        Assert.Equal(simboloAtteso, seme.Simbolo());
    }
}
