using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class ManoBlackjackTests
{
    [Fact]
    public void ManoVuota_HaTotaleZeroENonEBlackjack()
    {
        var mano = new ManoBlackjack();

        Assert.Empty(mano.Carte);
        Assert.Equal(0, mano.TotaleMinimo);
        Assert.Equal(0, mano.TotaleMigliore);
        Assert.False(mano.IsSoft);
        Assert.False(mano.IsBlackjackNaturale);
        Assert.False(mano.IsSballata);
    }

    [Fact]
    public void TotaleMigliore_SenzaAssi_SommaIValoriBase()
    {
        ManoBlackjack mano = CreaMano(Rango.Dieci, Rango.Sette);

        Assert.Equal(17, mano.TotaleMinimo);
        Assert.Equal(17, mano.TotaleMigliore);
        Assert.False(mano.IsSoft);
    }

    [Fact]
    public void TotaleMigliore_AssoESei_ContaLAssoComeUndici()
    {
        ManoBlackjack mano = CreaMano(Rango.Asso, Rango.Sei);

        Assert.Equal(7, mano.TotaleMinimo);
        Assert.Equal(17, mano.TotaleMigliore);
        Assert.True(mano.IsSoft);
    }

    [Fact]
    public void TotaleMigliore_AssoSeiEDieci_RiduceLAssoAUno()
    {
        ManoBlackjack mano = CreaMano(Rango.Asso, Rango.Sei, Rango.Dieci);

        Assert.Equal(17, mano.TotaleMinimo);
        Assert.Equal(17, mano.TotaleMigliore);
        Assert.False(mano.IsSoft);
    }

    [Fact]
    public void TotaleMigliore_DueAssiENove_FormaVentunoSoft()
    {
        ManoBlackjack mano = CreaMano(Rango.Asso, Rango.Asso, Rango.Nove);

        Assert.Equal(11, mano.TotaleMinimo);
        Assert.Equal(21, mano.TotaleMigliore);
        Assert.True(mano.IsSoft);
    }

    [Fact]
    public void TotaleMigliore_DueAssiNoveEDieci_FormaVentunoHard()
    {
        ManoBlackjack mano = CreaMano(Rango.Asso, Rango.Asso, Rango.Nove, Rango.Dieci);

        Assert.Equal(21, mano.TotaleMinimo);
        Assert.Equal(21, mano.TotaleMigliore);
        Assert.False(mano.IsSoft);
    }

    [Theory]
    [InlineData(Rango.Dieci)]
    [InlineData(Rango.Fante)]
    [InlineData(Rango.Donna)]
    [InlineData(Rango.Re)]
    public void IsBlackjackNaturale_AssoEPuntiDieciInDueCarte_RestituisceTrue(Rango rangoDaDieci)
    {
        ManoBlackjack mano = CreaMano(Rango.Asso, rangoDaDieci);

        Assert.True(mano.IsBlackjackNaturale);
        Assert.Equal(21, mano.TotaleMigliore);
    }

    [Fact]
    public void IsBlackjackNaturale_VentunoConTreCarte_RestituisceFalse()
    {
        ManoBlackjack mano = CreaMano(Rango.Sette, Rango.Sette, Rango.Sette);

        Assert.Equal(21, mano.TotaleMigliore);
        Assert.False(mano.IsBlackjackNaturale);
    }

    [Fact]
    public void IsBlackjackNaturale_ManoNonIdonea_RestituisceFalse()
    {
        var mano = new ManoBlackjack(idoneaAlBlackjackNaturale: false);
        mano.Aggiungi(CreaCarta(Rango.Asso));
        mano.Aggiungi(CreaCarta(Rango.Re));

        Assert.Equal(21, mano.TotaleMigliore);
        Assert.False(mano.IsBlackjackNaturale);
    }

    [Fact]
    public void IsSballata_TotaleSuperioreAVentuno_RestituisceTrue()
    {
        ManoBlackjack mano = CreaMano(Rango.Re, Rango.Donna, Rango.Due);

        Assert.Equal(22, mano.TotaleMigliore);
        Assert.True(mano.IsSballata);
    }

    [Fact]
    public void Aggiungi_Jolly_GeneraErroreSenzaModificareLaMano()
    {
        var mano = new ManoBlackjack();

        Assert.Throws<ArgumentException>(() => mano.Aggiungi(Carta.CreaJolly()));
        Assert.Empty(mano.Carte);
    }

    [Fact]
    public void Carte_EUnaVistaSolaLettura()
    {
        ManoBlackjack mano = CreaMano(Rango.Otto, Rango.Nove);
        var collezione = Assert.IsAssignableFrom<ICollection<Carta>>(mano.Carte);

        Assert.True(collezione.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => collezione.Add(CreaCarta(Rango.Due)));
        Assert.Equal(2, mano.NumeroCarte);
    }

    private static ManoBlackjack CreaMano(params Rango[] ranghi)
    {
        var mano = new ManoBlackjack();
        foreach (Rango rango in ranghi)
        {
            mano.Aggiungi(CreaCarta(rango));
        }

        return mano;
    }

    private static Carta CreaCarta(Rango rango) => new(rango, Seme.Picche);
}
