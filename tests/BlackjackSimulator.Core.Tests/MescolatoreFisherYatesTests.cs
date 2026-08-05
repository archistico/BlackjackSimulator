using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class MescolatoreFisherYatesTests
{
    [Fact]
    public void Mescola_ListaVuota_NonGeneraErrori()
    {
        var elementi = new List<int>();
        var mescolatore = new MescolatoreFisherYates();

        mescolatore.Mescola(elementi, new Random(1));

        Assert.Empty(elementi);
    }

    [Fact]
    public void Mescola_ConSeedFisso_ProduceUnOrdineRiproducibile()
    {
        var prima = Enumerable.Range(1, 20).ToList();
        var seconda = Enumerable.Range(1, 20).ToList();
        var mescolatore = new MescolatoreFisherYates();

        mescolatore.Mescola(prima, new Random(99));
        mescolatore.Mescola(seconda, new Random(99));

        Assert.Equal(prima, seconda);
        Assert.False(Enumerable.Range(1, 20).SequenceEqual(prima));
    }
}
