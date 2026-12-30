using BlackjackSimulator.Probability.Counting;

namespace BlackjackSimulator.Core.Tests;

public sealed class RischioBankrollHiLoM15_2Tests
{
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Richiesta_RifiutaBankrollNonFinito(double bankroll)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaAnalisiRischioBankrollHiLoBlackjack(
            bankroll, 10, 100, 1));
    }

    [Theory]
    [InlineData(100d)]
    [InlineData(101d)]
    public void Richiesta_RichiedeBankrollSopraLaSoglia(double soglia)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaAnalisiRischioBankrollHiLoBlackjack(
            100d, 10, 100, 1, soglia));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Richiesta_RifiutaOrizzonteNonPositivo(int osservazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaAnalisiRischioBankrollHiLoBlackjack(
            100d, osservazioni, 100, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Richiesta_RifiutaNumeroSimulazioniNonPositivo(int simulazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaAnalisiRischioBankrollHiLoBlackjack(
            100d, 10, simulazioni, 1));
    }

    [Fact]
    public void Calcolatore_RifiutaMomentiIncoerenti()
    {
        RisultatoVarianzaSpreadHiLoBlackjack spread = CreaSpread(media: 0d, varianza: 4d) with
        {
            DeviazioneStandardProfittoPerOsservazione = 3d
        };

        Assert.Throws<ArgumentException>(() => Calcola(spread, bankroll: 10d));
    }

    [Fact]
    public void PercorsoDeterministicoPositivo_NonVaInRovina()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0.5d, varianza: 0d), bankroll: 10d, osservazioni: 20, simulazioni: 10);

        Assert.Equal(0d, risultato.ProbabilitaRovinaMonteCarlo);
        Assert.Equal(20d, risultato.BankrollFinaleMedio, 12);
        Assert.Equal(0d, risultato.DrawdownMassimoMedio, 12);
        Assert.Equal(1d, risultato.ProbabilitaChiusuraInProfitto);
        Assert.Null(risultato.TempoMedioRovina);
    }

    [Fact]
    public void PercorsoDeterministicoNegativo_RovinaAllaBarriera()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: -1d, varianza: 0d), bankroll: 3d, osservazioni: 10, simulazioni: 5);

        Assert.Equal(1d, risultato.ProbabilitaRovinaMonteCarlo);
        Assert.Equal(0d, risultato.BankrollFinaleMedio, 12);
        Assert.Equal(3d, risultato.DrawdownMassimoMedio, 12);
        Assert.Equal(3d, risultato.TempoMedioRovina);
        Assert.Equal(1d, risultato.ProbabilitaRovinaBrownianaOrizzonte);
    }

    [Fact]
    public void MonteCarlo_E_DeterministicoConLoStessoSeed()
    {
        RisultatoVarianzaSpreadHiLoBlackjack spread = CreaSpread(media: 0.02d, varianza: 1.5d);
        RisultatoRischioBankrollHiLoBlackjack primo = Calcola(spread, bankroll: 10d, seed: 1234);
        RisultatoRischioBankrollHiLoBlackjack secondo = Calcola(spread, bankroll: 10d, seed: 1234);

        Assert.Equal(primo, secondo);
    }

    [Fact]
    public void MonteCarlo_SeedDiversiProduconoCampioniDiversi()
    {
        RisultatoVarianzaSpreadHiLoBlackjack spread = CreaSpread(media: 0d, varianza: 1d);
        RisultatoRischioBankrollHiLoBlackjack primo = Calcola(spread, bankroll: 10d, seed: 1);
        RisultatoRischioBankrollHiLoBlackjack secondo = Calcola(spread, bankroll: 10d, seed: 2);

        Assert.NotEqual(primo.BankrollFinaleMedio, secondo.BankrollFinaleMedio);
    }

    [Fact]
    public void ProbabilitaEIntervallo_RestanoTraZeroEUno()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: -0.01d, varianza: 2d), bankroll: 5d);

        Assert.InRange(risultato.ProbabilitaRovinaMonteCarlo, 0d, 1d);
        Assert.InRange(risultato.Intervallo95ProbabilitaRovinaInferiore, 0d, 1d);
        Assert.InRange(risultato.Intervallo95ProbabilitaRovinaSuperiore, 0d, 1d);
        Assert.InRange(risultato.ProbabilitaRovinaBrownianaOrizzonte, 0d, 1d);
        Assert.InRange(risultato.ProbabilitaRovinaBrownianaAsintotica, 0d, 1d);
        Assert.InRange(risultato.ProbabilitaChiusuraInProfitto, 0d, 1d);
    }

    [Fact]
    public void ErroreStandardMonteCarlo_UsaFormulaBinomiale()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0d, varianza: 1d), bankroll: 3d, simulazioni: 2000);
        double atteso = Math.Sqrt(
            risultato.ProbabilitaRovinaMonteCarlo * (1d - risultato.ProbabilitaRovinaMonteCarlo) / 2000d);

        Assert.Equal(atteso, risultato.ErroreStandardProbabilitaRovina, 12);
    }

    [Fact]
    public void RischioBrownianoSenzaDeriva_CorrispondeAllaFormulaDiRiflessione()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0d, varianza: 1d), bankroll: 1d, osservazioni: 1, simulazioni: 1);

        Assert.Equal(0.3173105d, risultato.ProbabilitaRovinaBrownianaOrizzonte, precision: 5);
    }

    /// <summary>Audit A11: senza deriva il rischio e erfc(d / sqrt(2)), anche nelle code estreme.</summary>
    [Theory]
    [InlineData(1d, 0.31731050786291415)]
    [InlineData(2.9d, 0.0037316266007680764)]
    [InlineData(3.1d, 0.0019352064264367124)]
    [InlineData(6d, 1.973175290075403e-09)]
    [InlineData(10d, 1.523970604832119e-23)]
    public void RischioBrowniano_ConservaLaPrecisioneNelleCode(double distanza, double atteso)
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0d, varianza: 1d), bankroll: distanza, osservazioni: 1, simulazioni: 1);

        Assert.InRange(risultato.ProbabilitaRovinaBrownianaOrizzonte / atteso, 1d - 1e-10, 1d + 1e-10);
    }

    [Fact]
    public void RischioBrownianoAsintotico_UsaDerivaVarianzaEDistanza()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0.1d, varianza: 2d), bankroll: 10d, simulazioni: 1);

        Assert.Equal(Math.Exp(-1d), risultato.ProbabilitaRovinaBrownianaAsintotica, 12);
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-0.1d)]
    public void RischioBrownianoAsintotico_EUnoConDerivaNonPositiva(double media)
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media, varianza: 1d), bankroll: 10d, simulazioni: 1);

        Assert.Equal(1d, risultato.ProbabilitaRovinaBrownianaAsintotica);
    }

    [Fact]
    public void BankrollMaggiore_NonAumentaIlRischioConGliStessiPercorsi()
    {
        RisultatoVarianzaSpreadHiLoBlackjack spread = CreaSpread(media: 0.01d, varianza: 1d);
        RisultatoRischioBankrollHiLoBlackjack piccolo = Calcola(
            spread, bankroll: 5d, osservazioni: 200, simulazioni: 3000, seed: 77);
        RisultatoRischioBankrollHiLoBlackjack grande = Calcola(
            spread, bankroll: 10d, osservazioni: 200, simulazioni: 3000, seed: 77);

        Assert.True(grande.ProbabilitaRovinaMonteCarlo <= piccolo.ProbabilitaRovinaMonteCarlo);
        Assert.True(grande.ProbabilitaRovinaBrownianaOrizzonte < piccolo.ProbabilitaRovinaBrownianaOrizzonte);
    }

    [Fact]
    public void OrizzonteMaggiore_AumentaIlRischioBrownianoFinito()
    {
        RisultatoVarianzaSpreadHiLoBlackjack spread = CreaSpread(media: 0.02d, varianza: 1d);
        RisultatoRischioBankrollHiLoBlackjack breve = Calcola(
            spread, bankroll: 10d, osservazioni: 50, simulazioni: 1);
        RisultatoRischioBankrollHiLoBlackjack lungo = Calcola(
            spread, bankroll: 10d, osservazioni: 500, simulazioni: 1);

        Assert.True(lungo.ProbabilitaRovinaBrownianaOrizzonte > breve.ProbabilitaRovinaBrownianaOrizzonte);
    }

    [Fact]
    public void Confronto_RichiedeAlmenoUnoScenario()
    {
        Assert.Throws<ArgumentException>(() => new CalcolatoreRischioBankrollHiLoBlackjack().Confronta(
            CreaSpread(media: 0d, varianza: 1d), []));
    }

    [Fact]
    public void Confronto_RifiutaBankrollDuplicati()
    {
        var richiesta = new RichiestaAnalisiRischioBankrollHiLoBlackjack(10d, 10, 10, 1);
        Assert.Throws<ArgumentException>(() => new CalcolatoreRischioBankrollHiLoBlackjack().Confronta(
            CreaSpread(media: 0d, varianza: 1d), [richiesta, richiesta]));
    }

    [Fact]
    public void Confronto_EImmutabileRispettoAllaListaSorgenteETrovaIlBankroll()
    {
        var richieste = new List<RichiestaAnalisiRischioBankrollHiLoBlackjack>
        {
            new(5d, 10, 10, 1),
            new(10d, 10, 10, 1)
        };
        RisultatoConfrontoRischioBankrollHiLoBlackjack confronto =
            new CalcolatoreRischioBankrollHiLoBlackjack().Confronta(
                CreaSpread(media: 0d, varianza: 1d), richieste);

        richieste.Clear();
        Assert.Equal(2, confronto.Scenari.Count);
        Assert.Equal(10d, confronto.Trova(10d).Richiesta.BankrollIniziale);
    }

    [Fact]
    public void Risultati_EspongonoSchemiVersionati()
    {
        Assert.Equal("blackjack-hilo-bankroll-risk-v1", RisultatoRischioBankrollHiLoBlackjack.VersioneSchema);
        Assert.Equal(
            "blackjack-hilo-bankroll-risk-comparison-v1",
            RisultatoConfrontoRischioBankrollHiLoBlackjack.VersioneSchema);
    }

    [Fact]
    public void Risultato_DichiaraIpotesiELimiti()
    {
        RisultatoRischioBankrollHiLoBlackjack risultato = Calcola(
            CreaSpread(media: 0d, varianza: 1d), bankroll: 10d, simulazioni: 1);

        Assert.Contains("gaussiani", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("indipendenti", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("approssimazioni", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("non sono raccomandazioni", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Calcolatore_RispettaLaCancellazione()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();

        Assert.Throws<OperationCanceledException>(() => new CalcolatoreRischioBankrollHiLoBlackjack().Calcola(
            CreaSpread(media: 0d, varianza: 1d),
            new RichiestaAnalisiRischioBankrollHiLoBlackjack(10d, 100, 100, 1),
            sorgente.Token));
    }

    private static RisultatoRischioBankrollHiLoBlackjack Calcola(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        double bankroll,
        int osservazioni = 100,
        int simulazioni = 1000,
        int seed = 42) => new CalcolatoreRischioBankrollHiLoBlackjack().Calcola(
            spread,
            new RichiestaAnalisiRischioBankrollHiLoBlackjack(
                bankroll, osservazioni, simulazioni, seed));

    private static RisultatoVarianzaSpreadHiLoBlackjack CreaSpread(double media, double varianza)
    {
        double deviazione = Math.Sqrt(varianza);
        return new RisultatoVarianzaSpreadHiLoBlackjack(
            "Spread sintetico",
            1d,
            1d,
            media,
            varianza + (media * media),
            varianza,
            deviazione,
            varianza,
            deviazione,
            media == 0d ? double.PositiveInfinity : deviazione / Math.Abs(media));
    }
}
