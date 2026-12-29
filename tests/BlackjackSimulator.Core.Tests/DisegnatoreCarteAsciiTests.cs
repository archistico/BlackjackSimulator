using BlackjackSimulator.ConsoleApp;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class DisegnatoreCarteAsciiTests
{
    [Fact]
    public void DisegnaCarta_TutteLeCarteHannoDimensioniUniformi()
    {
        IEnumerable<Carta> carte = Enum.GetValues<Seme>()
            .SelectMany(seme => Enum.GetValues<Rango>()
                .Where(rango => rango != Rango.Jolly)
                .Select(rango => new Carta(rango, seme)))
            .Append(Carta.CreaJolly());

        foreach (Carta carta in carte)
        {
            VerificaDimensioni(DisegnatoreCarteAscii.DisegnaCarta(carta));
        }

        VerificaDimensioni(DisegnatoreCarteAscii.DisegnaDorso());
    }

    [Fact]
    public void DisegnaCarta_IlNumeroDiSemiCorrispondeAlRango()
    {
        for (int valore = 1; valore <= 10; valore++)
        {
            string disegno = string.Concat(DisegnatoreCarteAscii.DisegnaCarta(new Carta((Rango)valore, Seme.Cuori)));

            // Due semi appartengono agli angoli.
            Assert.Equal(valore + 2, disegno.Count(carattere => carattere == '♥'));
        }
    }

    [Fact]
    public void DisegnaCarta_ProduceIlDisegnoAtteso()
    {
        Assert.Equal(
            [
                "┌─────────┐",
                "│10♦      │",
                "│  ♦ ♦ ♦  │",
                "│ ♦ ♦ ♦ ♦ │",
                "│  ♦ ♦ ♦  │",
                "│     10♦ │",
                "└─────────┘"
            ],
            DisegnatoreCarteAscii.DisegnaCarta(new Carta(Rango.Dieci, Seme.Quadri)));
    }

    [Theory]
    [InlineData(2, 77, 7, 23)]
    [InlineData(6, 77, 7, 71)]
    [InlineData(7, 77, 7, 41)]
    [InlineData(21, 77, 14, 76)]
    [InlineData(3, 5, 21, 11)]
    public void ComponiMano_AffiancaSovrapponeOVaACapo(
        int numeroCarte,
        int larghezzaMassima,
        int righeAttese,
        int larghezzaAttesa)
    {
        IEnumerable<Carta> carte = Enumerable.Repeat(new Carta(Rango.Asso, Seme.Picche), numeroCarte);

        var righe = DisegnatoreCarteAscii.ComponiMano(carte, false, larghezzaMassima);

        Assert.Equal(righeAttese, righe.Count);
        Assert.Equal(larghezzaAttesa, righe.Max(riga => riga.Sum(segmento => segmento.Testo.Length)));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(77)]
    public void ComponiMano_OgniSemeESeguitoDaUnoSpazio(int larghezzaMassima)
    {
        foreach (Seme seme in Enum.GetValues<Seme>())
        {
            IEnumerable<Carta> carte = Enum.GetValues<Rango>()
                .Where(rango => rango != Rango.Jolly)
                .Select(rango => new Carta(rango, seme));

            foreach (var riga in DisegnatoreCarteAscii.ComponiMano(carte, true, larghezzaMassima))
            {
                string testo = string.Concat(riga.Select(segmento => segmento.Testo));
                for (int indice = 0; indice < testo.Length; indice++)
                {
                    if ("♥♦♣♠".Contains(testo[indice]))
                    {
                        Assert.Equal(' ', testo[indice + 1]);
                    }
                }
            }
        }
    }

    [Fact]
    public void ComponiMano_AggiungeIlDorsoSenzaRivelareUnaCarta()
    {
        var righe = DisegnatoreCarteAscii.ComponiMano([new Carta(Rango.Re, Seme.Cuori)], true, 77);

        Assert.All(righe, riga =>
        {
            Assert.Equal(2, riga.Count);
            Assert.Null(riga[1].Carta);
        });
        Assert.Equal(DisegnatoreCarteAscii.DisegnaDorso(), righe.Select(riga => riga[1].Testo));
    }

    private static void VerificaDimensioni(IReadOnlyList<string> righe)
    {
        Assert.Equal(DisegnatoreCarteAscii.AltezzaCarta, righe.Count);
        Assert.All(righe, riga => Assert.Equal(DisegnatoreCarteAscii.LarghezzaCarta, riga.Length));
    }
}
