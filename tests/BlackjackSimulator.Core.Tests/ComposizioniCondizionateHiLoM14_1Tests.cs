using System.Numerics;
using BlackjackSimulator.Probability.Counting;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Core.Tests;

public sealed class ComposizioniCondizionateHiLoM14_1Tests
{
    private readonly CalcolatoreDistribuzioneComposizioniHiLoBlackjack _calcolatore = new();

    [Fact]
    public void ProgettoProbability_RestaIsolatoDaiLivelliApplicativi()
    {
        string[] riferimenti = typeof(CalcolatoreDistribuzioneComposizioniHiLoBlackjack)
            .Assembly
            .GetReferencedAssemblies()
            .Select(nome => nome.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("BlackjackSimulator.Core", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Console", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Play", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Coaching", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Training", riferimenti);
    }

    [Theory]
    [InlineData(CategoriaCartaBlackjack.Due, GruppoConteggioHiLoBlackjack.Basse)]
    [InlineData(CategoriaCartaBlackjack.Tre, GruppoConteggioHiLoBlackjack.Basse)]
    [InlineData(CategoriaCartaBlackjack.Quattro, GruppoConteggioHiLoBlackjack.Basse)]
    [InlineData(CategoriaCartaBlackjack.Cinque, GruppoConteggioHiLoBlackjack.Basse)]
    [InlineData(CategoriaCartaBlackjack.Sei, GruppoConteggioHiLoBlackjack.Basse)]
    [InlineData(CategoriaCartaBlackjack.Sette, GruppoConteggioHiLoBlackjack.Neutre)]
    [InlineData(CategoriaCartaBlackjack.Otto, GruppoConteggioHiLoBlackjack.Neutre)]
    [InlineData(CategoriaCartaBlackjack.Nove, GruppoConteggioHiLoBlackjack.Neutre)]
    [InlineData(CategoriaCartaBlackjack.Asso, GruppoConteggioHiLoBlackjack.Alte)]
    [InlineData(CategoriaCartaBlackjack.Dieci, GruppoConteggioHiLoBlackjack.Alte)]
    public void GruppoHiLo_ClassificaLeDieciCategorie(
        CategoriaCartaBlackjack categoria,
        GruppoConteggioHiLoBlackjack atteso)
    {
        Assert.Equal(atteso, categoria.GruppoHiLo());
    }

    [Theory]
    [InlineData(GruppoConteggioHiLoBlackjack.Basse, 1)]
    [InlineData(GruppoConteggioHiLoBlackjack.Neutre, 0)]
    [InlineData(GruppoConteggioHiLoBlackjack.Alte, -1)]
    public void GruppoHiLo_EsponeIlValoreDiConteggio(
        GruppoConteggioHiLoBlackjack gruppo,
        int atteso)
    {
        Assert.Equal(atteso, gruppo.ValoreHiLo());
    }

    [Fact]
    public void Richiesta_RifiutaComposizioneNulla()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new RichiestaDistribuzioneComposizioniHiLoBlackjack(null!, 1, 0));
    }

    [Fact]
    public void Richiesta_RifiutaComposizioneVuota()
    {
        var vuota = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        Assert.Throws<ArgumentException>(() =>
            new RichiestaDistribuzioneComposizioniHiLoBlackjack(vuota, 1, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(53)]
    public void Richiesta_RifiutaNumeroCarteResidueNonValido(int carteRimanenti)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RichiestaDistribuzioneComposizioniHiLoBlackjack.CreaStandard(
                1,
                carteRimanenti,
                0));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(-1)]
    public void Richiesta_SenzaCarteOsservateRifiutaConteggioNonZero(int runningCount)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            RichiestaDistribuzioneComposizioniHiLoBlackjack.CreaStandard(
                1,
                52,
                runningCount));
    }

    [Fact]
    public void Calcolo_ConSabotIntattoProduceUnSoloStato()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(1, 52, 0);

        StatoComposizioneResiduaHiLoBlackjack stato = Assert.Single(risultato.Stati);
        Assert.Equal(20, stato.CarteBasseRimaste);
        Assert.Equal(12, stato.CarteNeutreRimaste);
        Assert.Equal(20, stato.CarteAlteRimaste);
        Assert.Equal(BigInteger.One, stato.PesoCombinatorio);
        Assert.Equal(1d, stato.Probabilita, precision: 12);
    }

    [Fact]
    public void Calcolo_RifiutaConteggioCombinatoriamenteImpossibile()
    {
        var iniziale = new ComposizioneSabotBlackjack(1, 0, 0, 0, 0, 0, 1, 0, 0, 0);
        var richiesta = new RichiestaDistribuzioneComposizioniHiLoBlackjack(
            iniziale,
            carteRimanenti: 1,
            runningCount: 1);

        Assert.Throws<InvalidOperationException>(() => _calcolatore.Calcola(richiesta));
    }

    [Fact]
    public void CasoStackExchange_DueMazziCinquantadueResidueRcPiuCinque()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        Assert.Equal(12, risultato.NumeroStati);
        Assert.Equal(17.5d, risultato.ConteggioAttesoBasse, precision: 12);
        Assert.Equal(12d, risultato.ConteggioAttesoNeutre, precision: 12);
        Assert.Equal(22.5d, risultato.ConteggioAttesoAlte, precision: 12);
        Assert.Equal(45d / 104d, risultato.ProbabilitaProssimaCartaAlta, precision: 12);
        Assert.Equal(9d / 26d, risultato.ProbabilitaProssimaCartaValoreDieci, precision: 12);
    }

    [Fact]
    public void ConteggiOpposti_ScambianoLeProbabilitaDiAlteEBasse()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack positivo = Calcola(2, 52, 5);
        DistribuzioneComposizioniResidueHiLoBlackjack negativo = Calcola(2, 52, -5);

        Assert.Equal(
            positivo.ProbabilitaProssimaCartaAlta,
            negativo.ProbabilitaProssimaCartaBassa,
            precision: 12);
        Assert.Equal(
            positivo.ProbabilitaProssimaCartaBassa,
            negativo.ProbabilitaProssimaCartaAlta,
            precision: 12);
    }

    [Fact]
    public void RunningCountZero_MantieneSimmetriaTraAlteEBasse()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(6, 156, 0);

        Assert.Equal(
            risultato.ConteggioAttesoBasse,
            risultato.ConteggioAttesoAlte,
            precision: 12);
        Assert.Equal(
            risultato.ProbabilitaProssimaCartaBassa,
            risultato.ProbabilitaProssimaCartaAlta,
            precision: 12);
    }

    [Fact]
    public void ProbabilitaDeiTreGruppi_SommanoAUno()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(6, 173, 7);

        Assert.Equal(1d, risultato.ProbabilitaTotaleProssimaCarta, precision: 12);
    }

    [Fact]
    public void ProbabilitaDelleDieciCategorie_SommanoAUno()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        double somma = Enum.GetValues<CategoriaCartaBlackjack>()
            .Sum(risultato.ProbabilitaProssimaCategoria);

        Assert.Equal(1d, somma, precision: 12);
    }

    [Fact]
    public void CategoriaDieci_RappresentaDieciEFigureAggregati()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(1, 52, 0);

        Assert.Equal(16d / 52d, risultato.ProbabilitaProssimaCartaValoreDieci, precision: 12);
    }

    [Fact]
    public void SabotStandard_MantieneUgualiLeProbabilitaDeiRanghiBassi()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);
        double riferimento = risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Due);

        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Tre), 12);
        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Quattro), 12);
        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Cinque), 12);
        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Sei), 12);
    }

    [Fact]
    public void SabotStandard_MantieneUgualiLeProbabilitaDeiRanghiNeutri()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);
        double riferimento = risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Sette);

        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Otto), 12);
        Assert.Equal(riferimento, risultato.ProbabilitaProssimaCategoria(CategoriaCartaBlackjack.Nove), 12);
    }

    [Fact]
    public void SabotStandard_CarteDaDieciSonoQuattroVolteGliAssi()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(8, 208, -3);

        Assert.Equal(
            4d * risultato.ProbabilitaProssimoAsso,
            risultato.ProbabilitaProssimaCartaValoreDieci,
            precision: 12);
    }

    [Fact]
    public void ConteggiAttesiDeiGruppi_SommanoAlleCarteResidue()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(6, 156, 0);

        Assert.Equal(
            156d,
            risultato.ConteggioAttesoBasse +
            risultato.ConteggioAttesoNeutre +
            risultato.ConteggioAttesoAlte,
            precision: 12);
    }

    [Fact]
    public void NeiSabotStandard_DifferenzaAttesaAlteMenoBasseCoincideConRc()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        Assert.Equal(
            5d,
            risultato.ConteggioAttesoAlte - risultato.ConteggioAttesoBasse,
            precision: 12);
    }

    [Fact]
    public void OgniStato_RispettaTotaleEConteggioCondizionante()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        Assert.All(risultato.Stati, stato =>
        {
            Assert.Equal(52, stato.TotaleCarteRimaste);
            Assert.Equal(5, stato.CarteAlteRimaste - stato.CarteBasseRimaste);
        });
    }

    [Fact]
    public void PesiDegliStati_SommanoAlPesoCondizionatoTotale()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        BigInteger somma = risultato.Stati.Aggregate(
            BigInteger.Zero,
            (corrente, stato) => corrente + stato.PesoCombinatorio);

        Assert.Equal(risultato.PesoCondizionatoTotale, somma);
    }

    [Fact]
    public void ProbabilitaDegliStati_SommanoAUno()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(8, 208, 0);

        Assert.Equal(1d, risultato.SommaProbabilitaStati, precision: 12);
    }

    [Fact]
    public void Calcolo_ELogicamenteDeterministico()
    {
        RichiestaDistribuzioneComposizioniHiLoBlackjack richiesta =
            RichiestaDistribuzioneComposizioniHiLoBlackjack.CreaStandard(2, 52, 5);

        DistribuzioneComposizioniResidueHiLoBlackjack primo = _calcolatore.Calcola(richiesta);
        DistribuzioneComposizioniResidueHiLoBlackjack secondo = _calcolatore.Calcola(richiesta);

        Assert.Equal(primo.PesoCondizionatoTotale, secondo.PesoCondizionatoTotale);
        Assert.Equal(primo.ProbabilitaProssimaCartaAlta, secondo.ProbabilitaProssimaCartaAlta, 12);
        Assert.Equal(
            primo.Stati.Select(stato => stato.PesoCombinatorio),
            secondo.Stati.Select(stato => stato.PesoCombinatorio));
    }

    [Fact]
    public void Calcolo_NonMutaLaComposizioneIniziale()
    {
        ComposizioneSabotBlackjack iniziale = ComposizioneSabotBlackjack.CreaStandard(1);
        var richiesta = new RichiestaDistribuzioneComposizioniHiLoBlackjack(iniziale, 26, 0);

        _ = _calcolatore.Calcola(richiesta);

        Assert.Equal(52, iniziale.TotaleCarte);
        Assert.Equal(4, iniziale.Assi);
        Assert.Equal(16, iniziale.CarteValoreDieci);
    }

    [Fact]
    public void Richiesta_EsponeTrueCountEPenetrazioneCoerenti()
    {
        RichiestaDistribuzioneComposizioniHiLoBlackjack richiesta =
            RichiestaDistribuzioneComposizioniHiLoBlackjack.CreaStandard(2, 52, 5);

        Assert.Equal(52, richiesta.CarteOsservate);
        Assert.Equal(1d, richiesta.MazziResiduiStimati, precision: 12);
        Assert.Equal(5d, richiesta.TrueCount, precision: 12);
        Assert.Equal(5, richiesta.TrueCountTroncato);
        Assert.Equal(0.5d, richiesta.Penetrazione, precision: 12);
    }

    [Fact]
    public void UnaCartaResiduaConRcZero_EUnaCartaNeutraCerta()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(1, 1, 0);

        Assert.Equal(0d, risultato.ProbabilitaProssimaCartaBassa, precision: 12);
        Assert.Equal(1d, risultato.ProbabilitaProssimaCartaNeutra, precision: 12);
        Assert.Equal(0d, risultato.ProbabilitaProssimaCartaAlta, precision: 12);
    }

    [Fact]
    public void ComposizionePersonalizzata_ConservaLeProporzioniInterneAiGruppi()
    {
        var iniziale = new ComposizioneSabotBlackjack(
            assi: 1,
            due: 2,
            tre: 0,
            quattro: 0,
            cinque: 0,
            sei: 0,
            sette: 1,
            otto: 0,
            nove: 0,
            carteValoreDieci: 3);
        var richiesta = new RichiestaDistribuzioneComposizioniHiLoBlackjack(
            iniziale,
            carteRimanenti: 4,
            runningCount: 1);

        DistribuzioneComposizioniResidueHiLoBlackjack risultato = _calcolatore.Calcola(richiesta);

        Assert.Single(risultato.Stati);
        Assert.Equal(0d, risultato.ProbabilitaProssimaCartaBassa, 12);
        Assert.Equal(0.25d, risultato.ProbabilitaProssimaCartaNeutra, 12);
        Assert.Equal(3d / 16d, risultato.ProbabilitaProssimoAsso, 12);
        Assert.Equal(9d / 16d, risultato.ProbabilitaProssimaCartaValoreDieci, 12);
    }

    [Theory]
    [InlineData(6, 156, 0, 37)]
    [InlineData(8, 208, 0, 49)]
    public void NumeroStati_RestaCompattoAncheConMoltiMazzi(
        int mazzi,
        int carteRimanenti,
        int runningCount,
        int statiAttesi)
    {
        Assert.Equal(statiAttesi, Calcola(mazzi, carteRimanenti, runningCount).NumeroStati);
    }

    [Fact]
    public void ProbabilitaDelRunningCount_EValida()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        Assert.InRange(risultato.ProbabilitaRunningCount, double.Epsilon, 1d);
        Assert.True(risultato.PesoCondizionatoTotale <= risultato.SottoinsiemiOsservabiliTotali);
    }

    [Fact]
    public void VarianzeSonoNonNegativeEFinite()
    {
        DistribuzioneComposizioniResidueHiLoBlackjack risultato = Calcola(2, 52, 5);

        Assert.True(double.IsFinite(risultato.VarianzaBasse));
        Assert.True(double.IsFinite(risultato.VarianzaNeutre));
        Assert.True(double.IsFinite(risultato.VarianzaAlte));
        Assert.True(risultato.VarianzaBasse >= 0d);
        Assert.True(risultato.VarianzaNeutre >= 0d);
        Assert.True(risultato.VarianzaAlte >= 0d);
    }

    [Fact]
    public void SchemaM14Punto1_EVersionato()
    {
        Assert.Equal(
            "blackjack-hilo-conditioned-composition-v1",
            DistribuzioneComposizioniResidueHiLoBlackjack.VersioneSchema);
    }

    private DistribuzioneComposizioniResidueHiLoBlackjack Calcola(
        int mazzi,
        int carteRimanenti,
        int runningCount) => _calcolatore.Calcola(
            RichiestaDistribuzioneComposizioniHiLoBlackjack.CreaStandard(
                mazzi,
                carteRimanenti,
                runningCount));
}
