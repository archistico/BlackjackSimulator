using System.Numerics;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Probability.SideBets;

namespace BlackjackSimulator.Core.Tests;

public sealed class VentunoPiuTreEsattaM16_2Tests
{
    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void ComposizioneUniforme_RifiutaNumeroMazziFuoriContratto(int numeroMazzi)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(numeroMazzi));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(8)]
    public void ComposizioneUniforme_CreaCinquantadueCartePerMazzo(int numeroMazzi)
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(numeroMazzi);

        Assert.Equal(52 * numeroMazzi, composizione.CarteTotali);
        Assert.Equal(numeroMazzi, composizione.Conteggio(Rango.Asso, Seme.Cuori));
        Assert.Equal(52, composizione.Voci.Count);
    }

    [Fact]
    public void ConteggioCarta_RifiutaJolly()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConteggioCartaVentunoPiuTreBlackjack(Rango.Jolly, Seme.Cuori, 1));
    }

    [Fact]
    public void ConteggioCarta_RifiutaSemeSconosciuto()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConteggioCartaVentunoPiuTreBlackjack(Rango.Asso, (Seme)999, 1));
    }

    [Fact]
    public void ConteggioCarta_RifiutaQuantitaNegativa()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ConteggioCartaVentunoPiuTreBlackjack(Rango.Asso, Seme.Cuori, -1));
    }

    [Fact]
    public void DaCarte_RifiutaJolly()
    {
        Assert.Throws<ArgumentException>(() =>
            ComposizioneVentunoPiuTreBlackjack.DaCarte([Carta.CreaJolly()]));
    }

    [Fact]
    public void DaCarte_AggregaIdentitaRipetute()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaCarte(
            [
                new Carta(Rango.Re, Seme.Picche),
                new Carta(Rango.Re, Seme.Picche),
                new Carta(Rango.Asso, Seme.Cuori)
            ]);

        Assert.Equal(3, composizione.CarteTotali);
        Assert.Equal(2, composizione.Conteggio(Rango.Re, Seme.Picche));
        Assert.Equal(1, composizione.Conteggio(Rango.Asso, Seme.Cuori));
    }

    [Fact]
    public void DaConteggi_RifiutaIdentitaDuplicata()
    {
        Assert.Throws<ArgumentException>(() =>
            ComposizioneVentunoPiuTreBlackjack.DaConteggi(
            [
                new ConteggioCartaVentunoPiuTreBlackjack(Rango.Asso, Seme.Cuori, 1),
                new ConteggioCartaVentunoPiuTreBlackjack(Rango.Asso, Seme.Cuori, 2)
            ]));
    }

    [Theory]
    [InlineData(1, 22100L, -0.1820814479638009d)]
    [InlineData(2, 182104L, -0.11167245090717393d)]
    [InlineData(6, 5013320L, -0.0462096973662164d)]
    [InlineData(8, 11912160L, -0.0370391264052867d)]
    public void DatasetCompleto_RiproduceTotaliEValoreAtteso(
        int numeroMazzi,
        long combinazioniTotali,
        double valoreAtteso)
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(numeroMazzi);

        Assert.Equal(new BigInteger(combinazioniTotali), risultato.CombinazioniTotali);
        Assert.Equal(valoreAtteso, risultato.ValoreAttesoNettoPerUnita, 12);
    }

    [Fact]
    public void UnMazzo_RiproduceConteggiIndipendenti()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(1);

        Assert.Equal(new BigInteger(20184), risultato.Trova(EsitoVentunoPiuTreBlackjack.NessunaCombinazione).Combinazioni);
        Assert.Equal(new BigInteger(1096), risultato.Trova(EsitoVentunoPiuTreBlackjack.Colore).Combinazioni);
        Assert.Equal(new BigInteger(720), risultato.Trova(EsitoVentunoPiuTreBlackjack.Scala).Combinazioni);
        Assert.Equal(new BigInteger(52), risultato.Trova(EsitoVentunoPiuTreBlackjack.Tris).Combinazioni);
        Assert.Equal(new BigInteger(48), risultato.Trova(EsitoVentunoPiuTreBlackjack.ScalaColore).Combinazioni);
        Assert.Equal(BigInteger.Zero, risultato.Trova(EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme).Combinazioni);
    }

    [Fact]
    public void SeiMazzi_RiproduceConteggiIndipendenti()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(6);

        Assert.Equal(new BigInteger(4528224), risultato.Trova(EsitoVentunoPiuTreBlackjack.NessunaCombinazione).Combinazioni);
        Assert.Equal(new BigInteger(292896), risultato.Trova(EsitoVentunoPiuTreBlackjack.Colore).Combinazioni);
        Assert.Equal(new BigInteger(155520), risultato.Trova(EsitoVentunoPiuTreBlackjack.Scala).Combinazioni);
        Assert.Equal(new BigInteger(25272), risultato.Trova(EsitoVentunoPiuTreBlackjack.Tris).Combinazioni);
        Assert.Equal(new BigInteger(10368), risultato.Trova(EsitoVentunoPiuTreBlackjack.ScalaColore).Combinazioni);
        Assert.Equal(new BigInteger(1040), risultato.Trova(EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme).Combinazioni);
    }

    [Fact]
    public void TreCarteOrdinarieNonCombinabili_ProduconoPerditaCerta()
    {
        ComposizioneVentunoPiuTreBlackjack composizione = ComposizioneVentunoPiuTreBlackjack.DaCarte(
        [
            new Carta(Rango.Due, Seme.Cuori),
            new Carta(Rango.Cinque, Seme.Picche),
            new Carta(Rango.Nove, Seme.Quadri)
        ]);

        RisultatoAnalisiVentunoPiuTreBlackjack risultato = CalcolatoreVentunoPiuTreBlackjack.Calcola(
            composizione,
            PaytableVentunoPiuTreBlackjack.DidatticaStandard());

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.NessunaCombinazione).Probabilita);
        Assert.Equal(-1d, risultato.ValoreAttesoNettoPerUnita);
        Assert.Equal(0d, risultato.VarianzaProfittoNetto);
    }

    [Fact]
    public void TreCarteStessoSemeNonConsecutive_ProduconoColoreCerto()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Due, Seme.Cuori),
            new Carta(Rango.Cinque, Seme.Cuori),
            new Carta(Rango.Nove, Seme.Cuori));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.Colore).Probabilita);
        Assert.Equal(5d, risultato.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void AssoDueTre_ProduceScalaCerta()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Asso, Seme.Cuori),
            new Carta(Rango.Due, Seme.Picche),
            new Carta(Rango.Tre, Seme.Quadri));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.Scala).Probabilita);
    }

    [Fact]
    public void DonnaReAsso_ProduceScalaCerta()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Donna, Seme.Cuori),
            new Carta(Rango.Re, Seme.Picche),
            new Carta(Rango.Asso, Seme.Quadri));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.Scala).Probabilita);
    }

    [Fact]
    public void TreRanghiUgualiSemiDiversi_ProduconoTrisCerto()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Sette, Seme.Cuori),
            new Carta(Rango.Sette, Seme.Picche),
            new Carta(Rango.Sette, Seme.Quadri));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.Tris).Probabilita);
        Assert.Equal(30d, risultato.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void TreConsecutiveStessoSeme_ProduconoScalaColoreCerta()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Cinque, Seme.Fiori),
            new Carta(Rango.Sei, Seme.Fiori),
            new Carta(Rango.Sette, Seme.Fiori));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.ScalaColore).Probabilita);
        Assert.Equal(40d, risultato.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void TreCopieDellaStessaIdentita_ProduconoTrisStessoSemeCerto()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato = AnalizzaTreCarte(
            new Carta(Rango.Re, Seme.Picche),
            new Carta(Rango.Re, Seme.Picche),
            new Carta(Rango.Re, Seme.Picche));

        Assert.Equal(1d, risultato.Trova(EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme).Probabilita);
        Assert.Equal(100d, risultato.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void DueMazzi_NonPermettonoTrisStessoSeme()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(2);

        Assert.Equal(BigInteger.Zero,
            risultato.Trova(EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme).Combinazioni);
    }

    [Fact]
    public void PaytableConfigurabile_ModificaEvSenzaModificareProbabilita()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack standard =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(6);
        RisultatoAnalisiVentunoPiuTreBlackjack personalizzato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(
                6,
                new PaytableVentunoPiuTreBlackjack(6m, 12m, 35m, 45m, 110m));

        Assert.Equal(standard.ProbabilitaVincita, personalizzato.ProbabilitaVincita, 12);
        Assert.True(personalizzato.ValoreAttesoNettoPerUnita > standard.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void MomentiEsatti_SoddisfanoIdentitaVarianza()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(8);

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
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(6);

        Assert.Equal(1d, risultato.Esiti.Sum(esito => esito.Probabilita), 12);
        Assert.Equal(risultato.CombinazioniTotali,
            risultato.Esiti.Aggregate(BigInteger.Zero, (somma, esito) => somma + esito.Combinazioni));
    }

    [Fact]
    public void CalcoloEsatto_RichiedeAlmenoTreCarte()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaCarte(
            [
                new Carta(Rango.Asso, Seme.Cuori),
                new Carta(Rango.Re, Seme.Picche)
            ]);

        Assert.Throws<ArgumentException>(() => CalcolatoreVentunoPiuTreBlackjack.Calcola(
            composizione,
            PaytableVentunoPiuTreBlackjack.DidatticaStandard()));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RichiestaMonteCarlo_RichiedeNumeroSimulazioniPositivo(int simulazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RichiestaMonteCarloVentunoPiuTreBlackjack(simulazioni, 1));
    }

    [Fact]
    public void MonteCarlo_RichiedeAlmenoTreCarte()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaCarte(
            [
                new Carta(Rango.Asso, Seme.Cuori),
                new Carta(Rango.Re, Seme.Picche)
            ]);

        Assert.Throws<ArgumentException>(() => SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
            composizione,
            PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
            new RichiestaMonteCarloVentunoPiuTreBlackjack(10, 1)));
    }

    [Fact]
    public void MonteCarlo_StessoSeedProduceLoStessoRisultato()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(6);
        PaytableVentunoPiuTreBlackjack paytable = PaytableVentunoPiuTreBlackjack.DidatticaStandard();
        var richiesta = new RichiestaMonteCarloVentunoPiuTreBlackjack(10_000, 12345);

        RisultatoMonteCarloVentunoPiuTreBlackjack primo =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(composizione, paytable, richiesta);
        RisultatoMonteCarloVentunoPiuTreBlackjack secondo =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(composizione, paytable, richiesta);

        Assert.Equal(primo.ValoreAttesoNettoPerUnita, secondo.ValoreAttesoNettoPerUnita);
        Assert.Equal(primo.Esiti.ToArray(), secondo.Esiti.ToArray());
    }

    [Fact]
    public void MonteCarlo_SeedDiversiProduconoCampioniDiversi()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(6);
        PaytableVentunoPiuTreBlackjack paytable = PaytableVentunoPiuTreBlackjack.DidatticaStandard();

        RisultatoMonteCarloVentunoPiuTreBlackjack primo =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                composizione, paytable, new RichiestaMonteCarloVentunoPiuTreBlackjack(5_000, 1));
        RisultatoMonteCarloVentunoPiuTreBlackjack secondo =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                composizione, paytable, new RichiestaMonteCarloVentunoPiuTreBlackjack(5_000, 2));

        Assert.False(primo.Esiti.Select(esito => esito.Occorrenze)
            .SequenceEqual(secondo.Esiti.Select(esito => esito.Occorrenze)));
    }

    [Fact]
    public void MonteCarlo_ProbabilitaEOccorrenzeSommanoAiTotali()
    {
        const int simulazioni = 20_000;
        RisultatoMonteCarloVentunoPiuTreBlackjack risultato =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(2),
                PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloVentunoPiuTreBlackjack(simulazioni, 123));

        Assert.Equal(simulazioni, risultato.Esiti.Sum(esito => esito.Occorrenze));
        Assert.Equal(1d, risultato.Esiti.Sum(esito => esito.ProbabilitaStimata), 12);
    }

    [Fact]
    public void MonteCarlo_UnMazzoNonOsservaTrisStessoSeme()
    {
        RisultatoMonteCarloVentunoPiuTreBlackjack risultato =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(1),
                PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloVentunoPiuTreBlackjack(20_000, 321));

        StimaMonteCarloEsitoVentunoPiuTreBlackjack esito =
            risultato.Trova(EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme);
        Assert.Equal(0, esito.Occorrenze);
        Assert.Equal(0d, esito.ProbabilitaStimata);
        Assert.Equal(0d, esito.ErroreStandard);
    }

    [Fact]
    public void MonteCarlo_ConvergeVersoProbabilitaEValoreAttesoEsatti()
    {
        RisultatoConfrontoVentunoPiuTreBlackjack confronto =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Confronta(
                ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(6),
                PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloVentunoPiuTreBlackjack(250_000, 8675309));

        Assert.InRange(confronto.ErroreAssolutoMassimoProbabilita, 0d, 0.005d);
        Assert.InRange(confronto.ErroreAssolutoValoreAtteso, 0d, 0.05d);
    }

    [Fact]
    public void MonteCarlo_ComposizioneDeterministicaHaVarianzaNulla()
    {
        ComposizioneVentunoPiuTreBlackjack composizione =
            ComposizioneVentunoPiuTreBlackjack.DaCarte(
            [
                new Carta(Rango.Cinque, Seme.Cuori),
                new Carta(Rango.Sei, Seme.Cuori),
                new Carta(Rango.Sette, Seme.Cuori)
            ]);

        RisultatoMonteCarloVentunoPiuTreBlackjack risultato =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                composizione,
                PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloVentunoPiuTreBlackjack(5_000, 777));

        Assert.Equal(5_000, risultato.Trova(EsitoVentunoPiuTreBlackjack.ScalaColore).Occorrenze);
        Assert.Equal(40d, risultato.ValoreAttesoNettoPerUnita);
        Assert.Equal(0d, risultato.VarianzaCampionariaProfittoNetto);
    }

    [Fact]
    public void IntervalliMonteCarlo_SonoLimitatiPerLeProbabilita()
    {
        RisultatoMonteCarloVentunoPiuTreBlackjack risultato =
            SimulatoreMonteCarloVentunoPiuTreBlackjack.Simula(
                ComposizioneVentunoPiuTreBlackjack.DaNumeroMazzi(6),
                PaytableVentunoPiuTreBlackjack.DidatticaStandard(),
                new RichiestaMonteCarloVentunoPiuTreBlackjack(10_000, 42));

        Assert.All(risultato.Esiti, esito =>
        {
            Assert.InRange(esito.IntervalloConfidenza95Inferiore, 0d, 1d);
            Assert.InRange(esito.IntervalloConfidenza95Superiore, 0d, 1d);
            Assert.True(esito.IntervalloConfidenza95Inferiore <= esito.ProbabilitaStimata);
            Assert.True(esito.IntervalloConfidenza95Superiore >= esito.ProbabilitaStimata);
        });
    }

    [Fact]
    public void Trova_RifiutaEsitoSconosciuto()
    {
        RisultatoAnalisiVentunoPiuTreBlackjack risultato =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(6);

        Assert.Throws<InvalidOperationException>(() =>
            risultato.Trova((EsitoVentunoPiuTreBlackjack)999));
    }

    [Fact]
    public void SchemiM16_2_SonoVersionati()
    {
        Assert.Equal("blackjack-21-plus-3-exact-v1", RisultatoAnalisiVentunoPiuTreBlackjack.VersioneSchema);
        Assert.Equal("blackjack-21-plus-3-monte-carlo-v1", RisultatoMonteCarloVentunoPiuTreBlackjack.VersioneSchema);
        Assert.Equal("blackjack-21-plus-3-comparison-v1", RisultatoConfrontoVentunoPiuTreBlackjack.VersioneSchema);
    }

    private static RisultatoAnalisiVentunoPiuTreBlackjack AnalizzaTreCarte(
        Carta prima,
        Carta seconda,
        Carta terza) =>
        CalcolatoreVentunoPiuTreBlackjack.Calcola(
            ComposizioneVentunoPiuTreBlackjack.DaCarte([prima, seconda, terza]),
            PaytableVentunoPiuTreBlackjack.DidatticaStandard());
}
