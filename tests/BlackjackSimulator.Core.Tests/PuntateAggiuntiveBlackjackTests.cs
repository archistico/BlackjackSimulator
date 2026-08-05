using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Core.Tests;

public sealed class PuntateAggiuntiveBlackjackTests
{
    [Theory]
    [InlineData(Rango.Otto, Seme.Cuori, Rango.Nove, Seme.Cuori, EsitoPerfectPairsBlackjack.NessunaCoppia)]
    [InlineData(Rango.Otto, Seme.Cuori, Rango.Otto, Seme.Picche, EsitoPerfectPairsBlackjack.CoppiaMista)]
    [InlineData(Rango.Otto, Seme.Cuori, Rango.Otto, Seme.Quadri, EsitoPerfectPairsBlackjack.CoppiaColorata)]
    [InlineData(Rango.Otto, Seme.Cuori, Rango.Otto, Seme.Cuori, EsitoPerfectPairsBlackjack.CoppiaPerfetta)]
    public void PerfectPairs_ClassificaLeCoppie(
        Rango rango1,
        Seme seme1,
        Rango rango2,
        Seme seme2,
        EsitoPerfectPairsBlackjack atteso)
    {
        Assert.Equal(
            atteso,
            ValutatorePuntateAggiuntiveBlackjack.ValutaPerfectPairs(
                new Carta(rango1, seme1),
                new Carta(rango2, seme2)));
    }

    [Theory]
    [InlineData(Rango.Due, Seme.Cuori, Rango.Cinque, Seme.Cuori, Rango.Nove, Seme.Cuori, EsitoVentunoPiuTreBlackjack.Colore)]
    [InlineData(Rango.Due, Seme.Cuori, Rango.Tre, Seme.Picche, Rango.Quattro, Seme.Quadri, EsitoVentunoPiuTreBlackjack.Scala)]
    [InlineData(Rango.Asso, Seme.Cuori, Rango.Due, Seme.Picche, Rango.Tre, Seme.Quadri, EsitoVentunoPiuTreBlackjack.Scala)]
    [InlineData(Rango.Donna, Seme.Cuori, Rango.Re, Seme.Picche, Rango.Asso, Seme.Quadri, EsitoVentunoPiuTreBlackjack.Scala)]
    [InlineData(Rango.Sette, Seme.Cuori, Rango.Sette, Seme.Picche, Rango.Sette, Seme.Quadri, EsitoVentunoPiuTreBlackjack.Tris)]
    [InlineData(Rango.Cinque, Seme.Cuori, Rango.Sei, Seme.Cuori, Rango.Sette, Seme.Cuori, EsitoVentunoPiuTreBlackjack.ScalaColore)]
    [InlineData(Rango.Re, Seme.Picche, Rango.Re, Seme.Picche, Rango.Re, Seme.Picche, EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme)]
    [InlineData(Rango.Due, Seme.Cuori, Rango.Cinque, Seme.Picche, Rango.Nove, Seme.Quadri, EsitoVentunoPiuTreBlackjack.NessunaCombinazione)]
    public void VentunoPiuTre_ClassificaLeCombinazioni(
        Rango r1,
        Seme s1,
        Rango r2,
        Seme s2,
        Rango r3,
        Seme s3,
        EsitoVentunoPiuTreBlackjack atteso)
    {
        Assert.Equal(
            atteso,
            ValutatorePuntateAggiuntiveBlackjack.ValutaVentunoPiuTre(
                new Carta(r1, s1),
                new Carta(r2, s2),
                new Carta(r3, s3)));
    }

    [Fact]
    public void PerfectPairs_PaytableStandardPagaVenticinqueAUno()
    {
        RisultatoPuntataCasinoBlackjack risultato =
            RisultatoPuntataCasinoBlackjack.RisolviPerfectPairs(
                2m,
                EsitoPerfectPairsBlackjack.CoppiaPerfetta,
                PaytablePerfectPairsBlackjack.DidatticaStandard());

        Assert.Equal(52m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(50m, risultato.VariazioneNettaGiocatore);
    }

    [Fact]
    public void VentunoPiuTre_PaytableStandardPagaScalaColoreQuarantaAUno()
    {
        RisultatoPuntataCasinoBlackjack risultato =
            RisultatoPuntataCasinoBlackjack.RisolviVentunoPiuTre(
                1m,
                EsitoVentunoPiuTreBlackjack.ScalaColore,
                PaytableVentunoPiuTreBlackjack.DidatticaStandard());

        Assert.Equal(41m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(40m, risultato.VariazioneNettaGiocatore);
    }

    [Fact]
    public void PuntataPerdente_NonRestituisceNulla()
    {
        RisultatoPuntataCasinoBlackjack risultato =
            RisultatoPuntataCasinoBlackjack.RisolviPerfectPairs(
                5m,
                EsitoPerfectPairsBlackjack.NessunaCoppia,
                PaytablePerfectPairsBlackjack.DidatticaStandard());

        Assert.Equal(0m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(-5m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(5m, risultato.VariazioneNettaCasino);
    }

    [Fact]
    public void Valutatori_RifiutanoJolly()
    {
        Carta jolly = Carta.CreaJolly();
        Carta ordinaria = new(Rango.Asso, Seme.Cuori);

        Assert.Throws<ArgumentException>(() =>
            ValutatorePuntateAggiuntiveBlackjack.ValutaPerfectPairs(jolly, ordinaria));
        Assert.Throws<ArgumentException>(() =>
            ValutatorePuntateAggiuntiveBlackjack.ValutaVentunoPiuTre(ordinaria, jolly, ordinaria));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    public void Paytable_RifiutaMoltiplicatoriNonPositivi(string testo)
    {
        decimal valore = decimal.Parse(testo, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PaytablePerfectPairsBlackjack(valore, 10m, 25m));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new PaytableVentunoPiuTreBlackjack(5m, valore, 30m, 40m, 100m));
    }
}
