using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class SabotTests
{
    [Fact]
    public void Costruttore_ConSeiMazziStandard_CreaTrecentododiciCarte()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());

        Assert.Equal(312, sabot.CarteTotali);
        Assert.Equal(312, sabot.CarteRimanenti);
        Assert.Equal(0, sabot.CarteDistribuite);
    }

    [Fact]
    public void Costruttore_ConDueJollyPerMazzo_CreaTrecentoventiquattroCarte()
    {
        var configurazione = new ConfigurazioneSabot
        {
            NumeroMazzi = 6,
            JollyPerMazzo = 2,
            Penetrazione = 0.75
        };

        var sabot = new Sabot(configurazione);
        IReadOnlyList<Carta> carte = sabot.CopiaOrdineCompleto();

        Assert.Equal(324, sabot.CarteTotali);
        Assert.Equal(12, carte.Count(carta => carta.IsJolly));
    }

    [Fact]
    public void SabotStandard_ContieneVentiquattroCartePerOgniRangoOrdinario()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());
        IReadOnlyList<Carta> carte = sabot.CopiaOrdineCompleto();

        Rango[] ranghiOrdinari = Enum.GetValues<Rango>()
            .Where(rango => rango != Rango.Jolly)
            .ToArray();

        foreach (Rango rango in ranghiOrdinari)
        {
            Assert.Equal(24, carte.Count(carta => carta.Rango == rango));
        }
    }

    [Fact]
    public void Mescola_ConLoStessoSeed_ProduceLoStessoOrdine()
    {
        var primoSabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());
        var secondoSabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());

        primoSabot.Mescola(new Random(12345));
        secondoSabot.Mescola(new Random(12345));

        Assert.Equal(primoSabot.CopiaOrdineCompleto(), secondoSabot.CopiaOrdineCompleto());
    }

    [Fact]
    public void Mescola_NonPerdeENonDuplicaCarte()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());
        IReadOnlyList<Carta> prima = sabot.CopiaOrdineCompleto();

        sabot.Mescola(new Random(54321));
        IReadOnlyList<Carta> dopo = sabot.CopiaOrdineCompleto();

        Assert.Equal(prima.Count, dopo.Count);

        var frequenzePrima = prima.GroupBy(carta => carta).ToDictionary(gruppo => gruppo.Key, gruppo => gruppo.Count());
        var frequenzeDopo = dopo.GroupBy(carta => carta).ToDictionary(gruppo => gruppo.Key, gruppo => gruppo.Count());

        Assert.Equal(frequenzePrima.Count, frequenzeDopo.Count);
        foreach ((Carta carta, int frequenza) in frequenzePrima)
        {
            Assert.True(frequenzeDopo.TryGetValue(carta, out int frequenzaDopo));
            Assert.Equal(frequenza, frequenzaDopo);
        }
    }

    [Fact]
    public void Pesca_AggiornaIConteggi()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());

        IReadOnlyList<Carta> carte = sabot.Pesca(10);

        Assert.Equal(10, carte.Count);
        Assert.Equal(10, sabot.CarteDistribuite);
        Assert.Equal(302, sabot.CarteRimanenti);
        Assert.Equal(302 / 52.0, sabot.MazziResiduiStimati, precision: 10);
    }

    [Fact]
    public void CartaDiTaglio_AlSettantacinquePercento_ScattaDopoDuecentotrentaquattroCarte()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());

        Assert.Equal(234, sabot.SogliaCartaDiTaglio);
        sabot.Pesca(233);
        Assert.False(sabot.CartaDiTaglioRaggiunta);

        sabot.Pesca();
        Assert.True(sabot.CartaDiTaglioRaggiunta);
    }

    [Fact]
    public void Pesca_OltreLeCarteDisponibili_GeneraErrore()
    {
        var sabot = new Sabot(new ConfigurazioneSabot
        {
            NumeroMazzi = 1,
            JollyPerMazzo = 0,
            Penetrazione = 1
        });

        sabot.Pesca(52);

        Assert.Throws<InvalidOperationException>(sabot.Pesca);
    }

    [Fact]
    public void Anteprima_NonConsumaCarte()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard());
        sabot.Mescola(new Random(7));

        IReadOnlyList<Carta> anteprima = sabot.Anteprima(5);
        IReadOnlyList<Carta> pescate = sabot.Pesca(5);

        Assert.Equal(anteprima, pescate);
        Assert.Equal(5, sabot.CarteDistribuite);
    }
}
