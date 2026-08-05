using System.Numerics;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Probability.SideBets;

namespace BlackjackSimulator.Core.Tests;

public sealed class PerfectPairsEsattaM16_1Tests
{
    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void ComposizioneUniforme_RifiutaNumeroMazziFuoriContratto(int numeroMazzi)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ComposizionePerfectPairsBlackjack.DaNumeroMazzi(numeroMazzi));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(8)]
    public void ComposizioneUniforme_CreaCinquantadueCartePerMazzo(int numeroMazzi)
    {
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaNumeroMazzi(numeroMazzi);

        Assert.Equal(52 * numeroMazzi, composizione.CarteTotali);
        Assert.Equal(numeroMazzi, composizione.Conteggio(Rango.Asso, Seme.Cuori));
        Assert.Equal(52, composizione.Voci.Count);
    }

    [Fact]
    public void ConteggioCarta_RifiutaJolly()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConteggioCartaPerfectPairsBlackjack(Rango.Jolly, Seme.Cuori, 1));
    }

    [Fact]
    public void ConteggioCarta_RifiutaQuantitaNegativa()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Cuori, -1));
    }

    [Fact]
    public void DaConteggi_RifiutaIdentitaDuplicate()
    {
        Assert.Throws<ArgumentException>(() => ComposizionePerfectPairsBlackjack.DaConteggi(
        [
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Cuori, 1),
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Cuori, 2)
        ]));
    }

    [Fact]
    public void DaConteggi_CopiaLaCollezioneSorgente()
    {
        var voci = new List<ConteggioCartaPerfectPairsBlackjack>
        {
            new(Rango.Otto, Seme.Cuori, 2),
            new(Rango.Otto, Seme.Quadri, 1)
        };
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaConteggi(voci);

        voci.Clear();
        Assert.Equal(3, composizione.CarteTotali);
        Assert.Equal(2, composizione.Conteggio(Rango.Otto, Seme.Cuori));
    }

    [Fact]
    public void DaCarte_RifiutaJolly()
    {
        Assert.Throws<ArgumentException>(() => ComposizionePerfectPairsBlackjack.DaCarte(
        [
            new Carta(Rango.Otto, Seme.Cuori),
            Carta.CreaJolly()
        ]));
    }

    [Fact]
    public void DaCarte_ContaLeIdentitaFisiche()
    {
        ComposizionePerfectPairsBlackjack composizione = ComposizionePerfectPairsBlackjack.DaCarte(
        [
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Otto, Seme.Quadri)
        ]);

        Assert.Equal(3, composizione.CarteTotali);
        Assert.Equal(2, composizione.Conteggio(Rango.Otto, Seme.Cuori));
        Assert.Equal(1, composizione.Conteggio(Rango.Otto, Seme.Quadri));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Calcolatore_RichiedeAlmenoDueCarte(int numeroCarte)
    {
        IEnumerable<ConteggioCartaPerfectPairsBlackjack> voci = numeroCarte == 0
            ? []
            : [new ConteggioCartaPerfectPairsBlackjack(Rango.Asso, Seme.Cuori, 1)];
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaConteggi(voci);

        Assert.Throws<ArgumentException>(() =>
            CalcolatorePerfectPairsBlackjack.Calcola(
                composizione,
                PaytablePerfectPairsBlackjack.DidatticaStandard()));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(8)]
    public void SabotCompleto_ProbabilitaSeguonoLeFormuleChiuse(int numeroMazzi)
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(numeroMazzi);
        double denominatore = 52d * numeroMazzi - 1d;

        Assert.Equal(48d * numeroMazzi / denominatore,
            risultato.Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Probabilita, 12);
        Assert.Equal(2d * numeroMazzi / denominatore,
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaMista).Probabilita, 12);
        Assert.Equal((double)numeroMazzi / denominatore,
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaColorata).Probabilita, 12);
        Assert.Equal((numeroMazzi - 1d) / denominatore,
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta).Probabilita, 12);
    }

    [Theory]
    [InlineData(1, 1326L, 1248L, 52L, 26L, 0L)]
    [InlineData(2, 5356L, 4992L, 208L, 104L, 52L)]
    [InlineData(6, 48516L, 44928L, 1872L, 936L, 780L)]
    [InlineData(8, 86320L, 79872L, 3328L, 1664L, 1456L)]
    public void SabotCompleto_CombinazioniSonoEsatte(
        int numeroMazzi,
        long totale,
        long nessuna,
        long mista,
        long colorata,
        long perfetta)
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(numeroMazzi);

        Assert.Equal(new BigInteger(totale), risultato.CombinazioniTotali);
        Assert.Equal(new BigInteger(nessuna),
            risultato.Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Combinazioni);
        Assert.Equal(new BigInteger(mista),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaMista).Combinazioni);
        Assert.Equal(new BigInteger(colorata),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaColorata).Combinazioni);
        Assert.Equal(new BigInteger(perfetta),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta).Combinazioni);
    }

    [Fact]
    public void UnMazzo_NonPuoProdurreUnaCoppiaPerfetta()
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(1);

        Assert.Equal(BigInteger.Zero,
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta).Combinazioni);
        Assert.Equal(0d,
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta).Probabilita);
    }

    [Fact]
    public void QuattroSemiDelloStessoRango_ProduconoDueColorateEQuattroMiste()
    {
        ComposizionePerfectPairsBlackjack composizione = ComposizionePerfectPairsBlackjack.DaCarte(
            Enum.GetValues<Seme>().Select(seme => new Carta(Rango.Otto, seme)));

        RisultatoAnalisiPerfectPairsBlackjack risultato = CalcolatorePerfectPairsBlackjack.Calcola(
            composizione,
            PaytablePerfectPairsBlackjack.DidatticaStandard());

        Assert.Equal(new BigInteger(6), risultato.CombinazioniTotali);
        Assert.Equal(new BigInteger(2),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaColorata).Combinazioni);
        Assert.Equal(new BigInteger(4),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaMista).Combinazioni);
        Assert.Equal(1d, risultato.ProbabilitaVincita);
    }

    [Fact]
    public void ComposizioneDepleta_ContaSeparatamentePerfetteColorateEMiste()
    {
        ComposizionePerfectPairsBlackjack composizione = ComposizionePerfectPairsBlackjack.DaConteggi(
        [
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Cuori, 2),
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Quadri, 1),
            new ConteggioCartaPerfectPairsBlackjack(Rango.Otto, Seme.Fiori, 1)
        ]);

        RisultatoAnalisiPerfectPairsBlackjack risultato = CalcolatorePerfectPairsBlackjack.Calcola(
            composizione,
            PaytablePerfectPairsBlackjack.DidatticaStandard());

        Assert.Equal(new BigInteger(1),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta).Combinazioni);
        Assert.Equal(new BigInteger(2),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaColorata).Combinazioni);
        Assert.Equal(new BigInteger(3),
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaMista).Combinazioni);
        Assert.Equal(BigInteger.Zero,
            risultato.Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Combinazioni);
    }

    [Fact]
    public void DueRanghiDiversi_ProduconoSoloNessunaCoppia()
    {
        ComposizionePerfectPairsBlackjack composizione = ComposizionePerfectPairsBlackjack.DaCarte(
        [
            new Carta(Rango.Otto, Seme.Cuori),
            new Carta(Rango.Nove, Seme.Cuori)
        ]);

        RisultatoAnalisiPerfectPairsBlackjack risultato = CalcolatorePerfectPairsBlackjack.Calcola(
            composizione,
            PaytablePerfectPairsBlackjack.DidatticaStandard());

        Assert.Equal(1d,
            risultato.Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Probabilita);
        Assert.Equal(-1d, risultato.ValoreAttesoNettoPerUnita);
        Assert.Equal(0d, risultato.VarianzaProfittoNetto);
    }

    [Fact]
    public void PaytableStandardSeiMazzi_HaValoreAttesoMenoQuarantatreSuTrecentoundici()
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(6);

        Assert.Equal(-43d / 311d, risultato.ValoreAttesoNettoPerUnita, 12);
        Assert.Equal(43d / 311d, risultato.MargineBanco, 12);
        Assert.Equal(268d / 311d, risultato.RitornoAttesoAlGiocatore, 12);
    }

    [Fact]
    public void PaytableConfigurabile_ModificaValoreAttesoSenzaModificareLeProbabilita()
    {
        RisultatoAnalisiPerfectPairsBlackjack standard =
            CalcolatorePerfectPairsBlackjack.Calcola(6);
        RisultatoAnalisiPerfectPairsBlackjack personalizzato =
            CalcolatorePerfectPairsBlackjack.Calcola(
                6,
                new PaytablePerfectPairsBlackjack(6m, 12m, 30m));

        Assert.Equal(standard.ProbabilitaVincita, personalizzato.ProbabilitaVincita, 12);
        Assert.True(personalizzato.ValoreAttesoNettoPerUnita > standard.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void MomentiEsatti_SoddisfanoIdentitaVarianza()
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(8);

        Assert.Equal(
            risultato.SecondoMomentoProfittoNetto -
            risultato.ValoreAttesoNettoPerUnita * risultato.ValoreAttesoNettoPerUnita,
            risultato.VarianzaProfittoNetto,
            12);
        Assert.Equal(Math.Sqrt(risultato.VarianzaProfittoNetto),
            risultato.DeviazioneStandardProfittoNetto, 12);
    }

    [Fact]
    public void ProbabilitaEsatte_SommanoAUno()
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(6);

        Assert.Equal(1d, risultato.Esiti.Sum(esito => esito.Probabilita), 12);
        Assert.Equal(risultato.CombinazioniTotali,
            risultato.Esiti.Aggregate(BigInteger.Zero, (somma, esito) => somma + esito.Combinazioni));
    }

    [Fact]
    public void Trova_RifiutaEsitoSconosciuto()
    {
        RisultatoAnalisiPerfectPairsBlackjack risultato =
            CalcolatorePerfectPairsBlackjack.Calcola(6);

        Assert.Throws<InvalidOperationException>(() =>
            risultato.Trova((EsitoPerfectPairsBlackjack)999));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RichiestaMonteCarlo_RichiedeNumeroSimulazioniPositivo(int simulazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RichiestaMonteCarloPerfectPairsBlackjack(simulazioni, 1));
    }

    [Fact]
    public void MonteCarlo_RichiedeAlmenoDueCarte()
    {
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaCarte([new Carta(Rango.Asso, Seme.Cuori)]);

        Assert.Throws<ArgumentException>(() => SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
            composizione,
            PaytablePerfectPairsBlackjack.DidatticaStandard(),
            new RichiestaMonteCarloPerfectPairsBlackjack(10, 1)));
    }

    [Fact]
    public void MonteCarlo_StessoSeedProduceLoStessoRisultato()
    {
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaNumeroMazzi(6);
        PaytablePerfectPairsBlackjack paytable = PaytablePerfectPairsBlackjack.DidatticaStandard();
        var richiesta = new RichiestaMonteCarloPerfectPairsBlackjack(10_000, 12345);

        RisultatoMonteCarloPerfectPairsBlackjack primo =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(composizione, paytable, richiesta);
        RisultatoMonteCarloPerfectPairsBlackjack secondo =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(composizione, paytable, richiesta);

        Assert.Equal(primo.ValoreAttesoNettoPerUnita, secondo.ValoreAttesoNettoPerUnita);
        Assert.Equal(primo.Esiti.ToArray(), secondo.Esiti.ToArray());
    }

    [Fact]
    public void MonteCarlo_SeedDiversiProduconoCampioniDiversi()
    {
        ComposizionePerfectPairsBlackjack composizione =
            ComposizionePerfectPairsBlackjack.DaNumeroMazzi(6);
        PaytablePerfectPairsBlackjack paytable = PaytablePerfectPairsBlackjack.DidatticaStandard();

        RisultatoMonteCarloPerfectPairsBlackjack primo =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                composizione, paytable, new RichiestaMonteCarloPerfectPairsBlackjack(5_000, 1));
        RisultatoMonteCarloPerfectPairsBlackjack secondo =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                composizione, paytable, new RichiestaMonteCarloPerfectPairsBlackjack(5_000, 2));

        Assert.False(primo.Esiti.Select(esito => esito.Occorrenze)
            .SequenceEqual(secondo.Esiti.Select(esito => esito.Occorrenze)));
    }

    [Fact]
    public void MonteCarlo_ProbabilitaEOccorrenzeSommanoAiTotali()
    {
        const int simulazioni = 20_000;
        RisultatoMonteCarloPerfectPairsBlackjack risultato =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                ComposizionePerfectPairsBlackjack.DaNumeroMazzi(2),
                PaytablePerfectPairsBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloPerfectPairsBlackjack(simulazioni, 123));

        Assert.Equal(simulazioni, risultato.Esiti.Sum(esito => esito.Occorrenze));
        Assert.Equal(1d, risultato.Esiti.Sum(esito => esito.ProbabilitaStimata), 12);
    }

    [Fact]
    public void MonteCarlo_UnMazzoNonOsservaCoppiePerfette()
    {
        RisultatoMonteCarloPerfectPairsBlackjack risultato =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                ComposizionePerfectPairsBlackjack.DaNumeroMazzi(1),
                PaytablePerfectPairsBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloPerfectPairsBlackjack(20_000, 321));

        StimaMonteCarloEsitoPerfectPairsBlackjack perfetta =
            risultato.Trova(EsitoPerfectPairsBlackjack.CoppiaPerfetta);
        Assert.Equal(0, perfetta.Occorrenze);
        Assert.Equal(0d, perfetta.ProbabilitaStimata);
        Assert.Equal(0d, perfetta.ErroreStandard);
    }

    [Fact]
    public void MonteCarlo_ConvergeVersoProbabilitaEValoreAttesoEsatti()
    {
        RisultatoConfrontoPerfectPairsBlackjack confronto =
            SimulatoreMonteCarloPerfectPairsBlackjack.Confronta(
                ComposizionePerfectPairsBlackjack.DaNumeroMazzi(6),
                PaytablePerfectPairsBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloPerfectPairsBlackjack(200_000, 8675309));

        Assert.InRange(confronto.ErroreAssolutoMassimoProbabilita, 0d, 0.005d);
        Assert.InRange(confronto.ErroreAssolutoValoreAtteso, 0d, 0.05d);
    }

    [Fact]
    public void MonteCarlo_ComposizioneInteramenteVincenteHaVarianzaCoerente()
    {
        ComposizionePerfectPairsBlackjack composizione = ComposizionePerfectPairsBlackjack.DaCarte(
            Enum.GetValues<Seme>().Select(seme => new Carta(Rango.Otto, seme)));

        RisultatoMonteCarloPerfectPairsBlackjack risultato =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                composizione,
                PaytablePerfectPairsBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloPerfectPairsBlackjack(20_000, 777));

        Assert.Equal(0, risultato.Trova(EsitoPerfectPairsBlackjack.NessunaCoppia).Occorrenze);
        Assert.True(risultato.ValoreAttesoNettoPerUnita > 0d);
        Assert.True(risultato.VarianzaCampionariaProfittoNetto > 0d);
    }

    [Fact]
    public void IntervalliMonteCarlo_SonoLimitatiPerLeProbabilita()
    {
        RisultatoMonteCarloPerfectPairsBlackjack risultato =
            SimulatoreMonteCarloPerfectPairsBlackjack.Simula(
                ComposizionePerfectPairsBlackjack.DaNumeroMazzi(6),
                PaytablePerfectPairsBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloPerfectPairsBlackjack(10_000, 42));

        Assert.All(risultato.Esiti, esito =>
        {
            Assert.InRange(esito.IntervalloConfidenza95Inferiore, 0d, 1d);
            Assert.InRange(esito.IntervalloConfidenza95Superiore, 0d, 1d);
            Assert.True(esito.IntervalloConfidenza95Inferiore <= esito.ProbabilitaStimata);
            Assert.True(esito.IntervalloConfidenza95Superiore >= esito.ProbabilitaStimata);
        });
    }

    [Fact]
    public void SchemiM16_1_SonoVersionati()
    {
        Assert.Equal("blackjack-perfect-pairs-exact-v1",
            RisultatoAnalisiPerfectPairsBlackjack.VersioneSchema);
        Assert.Equal("blackjack-perfect-pairs-monte-carlo-v1",
            RisultatoMonteCarloPerfectPairsBlackjack.VersioneSchema);
        Assert.Equal("blackjack-perfect-pairs-comparison-v1",
            RisultatoConfrontoPerfectPairsBlackjack.VersioneSchema);
    }
}
