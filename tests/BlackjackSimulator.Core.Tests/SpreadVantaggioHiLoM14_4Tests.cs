using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Counting;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class SpreadVantaggioHiLoM14_4Tests
{
    [Fact]
    public void SchemaStandard_CopreOttoFasceContigue()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();

        Assert.Equal(8, schema.Fasce.Count);
        Assert.Equal("tc<=-2", schema.Trova(-100).Id);
        Assert.Equal("tc=4", schema.Trova(4).Id);
        Assert.Equal("tc>=5", schema.Trova(100).Id);
    }

    [Fact]
    public void Schema_RifiutaIntervalloConBuco()
    {
        Assert.Throws<ArgumentException>(() => new SchemaFasceTrueCountHiLoBlackjack(
        [
            new("bassi", null, -1),
            new("alti", 1, null)
        ]));
    }

    [Fact]
    public void Schema_RifiutaIdentificatoriDuplicati()
    {
        Assert.Throws<ArgumentException>(() => new SchemaFasceTrueCountHiLoBlackjack(
        [
            new("x", null, 0),
            new("x", 1, null)
        ]));
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.0)]
    [InlineData(double.NaN)]
    public void RichiestaFrequenze_RifiutaPenetrazioneNonValida(double penetrazione)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1),
            penetrazione));
    }

    [Fact]
    public void RichiestaFrequenze_RifiutaPassoNullo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1),
            0.5,
            passoCarteOsservate: 0));
    }

    [Fact]
    public void RichiestaFrequenze_RifiutaPesoProfonditaFuoriIntervallo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1),
            0.25,
            pesiProfondita: new Dictionary<int, double> { [20] = 1d }));
    }

    [Fact]
    public void Frequenze_AProfonditaZeroConcentranoTuttoSuTcZero()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            pesiProfondita: new Dictionary<int, double> { [0] = 1d });

        Assert.Single(risultato.Frequenze);
        Assert.Equal(1d, risultato.ProbabilitaTrueCount(0), 12);
        Assert.Equal(1d, risultato.SommaProbabilita, 12);
    }

    [Fact]
    public void Frequenze_DopoUnaCartaDiUnMazzoRiproduconoGruppiHiLo()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 1d / 52d,
            pesiProfondita: new Dictionary<int, double> { [1] = 1d });

        Assert.Equal(20d / 52d, risultato.ProbabilitaTrueCount(-1), 12);
        Assert.Equal(12d / 52d, risultato.ProbabilitaTrueCount(0), 12);
        Assert.Equal(20d / 52d, risultato.ProbabilitaTrueCount(1), 12);
    }

    [Fact]
    public void Frequenze_NormalizzanoOgniProfonditaELAggregato()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 0.5,
            passo: 5);

        Assert.All(risultato.Profondita, punto => Assert.Equal(1d, punto.SommaProbabilita, 10));
        Assert.Equal(1d, risultato.SommaProbabilita, 10);
        Assert.Equal(1d, risultato.Fasce.Sum(fascia => fascia.Probabilita), 10);
    }

    [Fact]
    public void Frequenze_IncludonoSempreLaProfonditaFinaleRichiesta()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 0.5,
            passo: 7);

        Assert.Equal(26, risultato.Profondita[^1].CarteOsservate);
    }

    [Fact]
    public void Frequenze_UsanoSoltantoLeProfonditaPersonalizzate()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 0.5,
            pesiProfondita: new Dictionary<int, double>
            {
                [0] = 1d,
                [10] = 3d
            });

        Assert.Equal(2, risultato.Profondita.Count);
        Assert.Equal(0.25, risultato.Profondita[0].PesoProfondita, 12);
        Assert.Equal(0.75, risultato.Profondita[1].PesoProfondita, 12);
    }

    [Fact]
    public void Frequenze_SonoSimmetrichePerSabotStandardBilanciato()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 10d / 52d,
            pesiProfondita: new Dictionary<int, double> { [10] = 1d });

        foreach (FrequenzaTrueCountHiLoBlackjack frequenza in risultato.Frequenze)
        {
            Assert.Equal(
                frequenza.Probabilita,
                risultato.ProbabilitaTrueCount(-frequenza.TrueCountIntero),
                12);
        }
    }

    [Fact]
    public void Frequenze_SonoDeterministiche()
    {
        var calcolatore = new CalcolatoreFrequenzeTrueCountHiLoBlackjack();
        var richiesta = new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(2),
            0.25,
            passoCarteOsservate: 4);

        RisultatoFrequenzeTrueCountHiLoBlackjack prima = calcolatore.Calcola(richiesta);
        RisultatoFrequenzeTrueCountHiLoBlackjack seconda = calcolatore.Calcola(richiesta);

        Assert.Equal(prima.Frequenze, seconda.Frequenze);
        Assert.Equal(prima.Fasce, seconda.Fasce);
    }

    [Fact]
    public void Frequenze_RispettanoCancellazione()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();

        Assert.Throws<OperationCanceledException>(() =>
            new CalcolatoreFrequenzeTrueCountHiLoBlackjack().Calcola(
                new RichiestaFrequenzeTrueCountHiLoBlackjack(
                    ComposizioneSabotBlackjack.CreaStandard(1),
                    0.5),
                sorgente.Token));
    }

    [Fact]
    public void Frequenze_EspongonoProbabilitaTrueCountPositivo()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack risultato = CalcolaFrequenze(
            penetrazione: 1d / 52d,
            pesiProfondita: new Dictionary<int, double> { [1] = 1d });

        Assert.Equal(20d / 52d, risultato.ProbabilitaTrueCountPositivo, 12);
        Assert.Equal(20d / 52d, risultato.ProbabilitaTrueCountAlmeno(1), 12);
    }

    [Fact]
    public void Stimatore_RifiutaCampioniVuoti()
    {
        Assert.Throws<ArgumentException>(() => new StimatoreVantaggioFasceHiLoBlackjack().Calcola(
            SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4(),
            [],
            "test"));
    }

    [Fact]
    public void Stimatore_RifiutaFasciaSenzaCampioni()
    {
        Assert.Throws<InvalidOperationException>(() => new StimatoreVantaggioFasceHiLoBlackjack().Calcola(
            SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4(),
            [new CampioneRendimentoConteggioHiLoBlackjack(0, 0.1)],
            "test"));
    }

    [Fact]
    public void Stimatore_CalcolaMediaEIntervallo()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = CreaSchemaTreFasce();
        CampioneRendimentoConteggioHiLoBlackjack[] campioni =
        [
            new(-1, -0.2), new(-2, -0.4),
            new(0, 0.0), new(0, 0.2),
            new(1, 0.4), new(2, 0.6)
        ];

        ProfiloVantaggioFasceHiLoBlackjack profilo = new StimatoreVantaggioFasceHiLoBlackjack()
            .Calcola(schema, campioni, "campioni sintetici", minimoCampioniPerFascia: 2);

        StimaVantaggioFasciaHiLoBlackjack zero = profilo.Trova("zero");
        Assert.Equal(0.1, zero.VantaggioMedioPerUnita, 12);
        Assert.True(zero.ErroreStandard > 0d);
        Assert.True(zero.IntervalloConfidenza95Inferiore < zero.VantaggioMedioPerUnita);
        Assert.True(zero.IntervalloConfidenza95Superiore > zero.VantaggioMedioPerUnita);
    }

    [Fact]
    public void ProfiloVantaggio_RichiedeOrigine()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = CreaSchemaTreFasce();
        IReadOnlyList<StimaVantaggioFasciaHiLoBlackjack> stime = CreaStime(schema, _ => 0d);

        Assert.Throws<ArgumentException>(() => new ProfiloVantaggioFasceHiLoBlackjack(
            schema,
            stime,
            " "));
    }

    [Fact]
    public void SpreadFisso_UsaStesseUnitaInOgniFascia()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        SpreadPuntataFasceHiLoBlackjack spread = SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema, 3);

        Assert.All(schema.Fasce, fascia => Assert.Equal(3, spread.Unita(fascia.Id)));
    }

    [Theory]
    [InlineData("tc<=-2", 1)]
    [InlineData("tc=-1", 1)]
    [InlineData("tc=0", 1)]
    [InlineData("tc=1", 1)]
    [InlineData("tc=2", 2)]
    [InlineData("tc=3", 4)]
    [InlineData("tc=4", 6)]
    [InlineData("tc>=5", 8)]
    public void SpreadM6_RiproduceScalaUnoOtto(string fascia, int unita)
    {
        SpreadPuntataFasceHiLoBlackjack spread = SpreadPuntataFasceHiLoBlackjack.CreaM6(
            SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4());

        Assert.Equal(unita, spread.Unita(fascia));
    }

    [Fact]
    public void Spread_RifiutaMappaturaIncompleta()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = CreaSchemaTreFasce();

        Assert.Throws<ArgumentException>(() => new SpreadPuntataFasceHiLoBlackjack(
            "incompleto",
            schema,
            new Dictionary<string, int> { ["negativo"] = 1 }));
    }

    [Fact]
    public void ConfrontoSpread_CalcolaFissoConProfiloSintetico()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenzeTreFasceProfonditaUno();
        ProfiloVantaggioFasceHiLoBlackjack profilo = CreaProfiloTreFasce(-0.1, 0d, 0.2);
        SpreadPuntataFasceHiLoBlackjack fisso = SpreadPuntataFasceHiLoBlackjack.CreaFisso(
            frequenze.Richiesta.SchemaFasce);

        RisultatoSpreadHiLoBlackjack risultato = new CalcolatoreConfrontoSpreadHiLoBlackjack()
            .Calcola(frequenze, profilo, [fisso]).Spread.Single();

        double atteso = ((20d / 52d) * -0.1) + ((12d / 52d) * 0d) + ((20d / 52d) * 0.2);
        Assert.Equal(1d, risultato.UnitaMedie, 12);
        Assert.Equal(atteso, risultato.ProfittoAttesoPerOsservazione, 12);
        Assert.Equal(atteso, risultato.VantaggioSulTotalePuntato, 12);
    }

    [Fact]
    public void ConfrontoSpread_MisuraAumentoDiEsposizione()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenzeTreFasceProfonditaUno();
        ProfiloVantaggioFasceHiLoBlackjack profilo = CreaProfiloTreFasce(-0.1, 0d, 0.2);
        var spread = new SpreadPuntataFasceHiLoBlackjack(
            "1-4",
            frequenze.Richiesta.SchemaFasce,
            new Dictionary<string, int>
            {
                ["negativo"] = 1,
                ["zero"] = 1,
                ["positivo"] = 4
            });

        RisultatoSpreadHiLoBlackjack risultato = new CalcolatoreConfrontoSpreadHiLoBlackjack()
            .Calcola(frequenze, profilo, [spread]).Spread.Single();

        Assert.True(risultato.UnitaMedie > 1d);
        Assert.True(risultato.ProfittoAttesoPerOsservazione > 0d);
        Assert.Equal(20d / 52d, risultato.ProbabilitaPuntataMassima, 12);
        Assert.Equal(20d / 52d, risultato.ProbabilitaFasceConVantaggioPositivo, 12);
    }

    [Fact]
    public void ConfrontoSpread_PropagaIncertezzaDelProfilo()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenzeTreFasceProfonditaUno();
        SchemaFasceTrueCountHiLoBlackjack schema = frequenze.Richiesta.SchemaFasce;
        IReadOnlyList<StimaVantaggioFasciaHiLoBlackjack> stime = schema.Fasce
            .Select(fascia => new StimaVantaggioFasciaHiLoBlackjack(
                fascia, 100, 0.01, 0.1, 0.01, -0.01, 0.03))
            .ToArray();
        var profilo = new ProfiloVantaggioFasceHiLoBlackjack(schema, stime, "test");

        RisultatoSpreadHiLoBlackjack risultato = new CalcolatoreConfrontoSpreadHiLoBlackjack()
            .Calcola(frequenze, profilo, [SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema)])
            .Spread.Single();

        Assert.True(risultato.ErroreStandardProfittoStimato > 0d);
        Assert.True(risultato.IntervalloConfidenza95ProfittoInferiore < risultato.ProfittoAttesoPerOsservazione);
    }

    [Fact]
    public void ConfrontoSpread_RifiutaSchemiDifferenti()
    {
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenzeTreFasceProfonditaUno();
        SchemaFasceTrueCountHiLoBlackjack altroSchema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        var profilo = new ProfiloVantaggioFasceHiLoBlackjack(
            altroSchema,
            CreaStime(altroSchema, _ => 0d),
            "test");

        Assert.Throws<ArgumentException>(() => new CalcolatoreConfrontoSpreadHiLoBlackjack().Calcola(
            frequenze,
            profilo,
            [SpreadPuntataFasceHiLoBlackjack.CreaFisso(frequenze.Richiesta.SchemaFasce)]));
    }

    [Fact]
    public void CostoIndicePonderato_EZeroPerSogliaPerfetta()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack indice = CreaIndiceFinto(tc => tc * 0.1);
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenze(
            penetrazione: 1d / 52d,
            pesiProfondita: new Dictionary<int, double> { [1] = 1d });

        CostoIndicePonderatoHiLoBlackjack costo = new CalcolatoreCostoIndicePonderatoHiLoBlackjack()
            .Calcola(indice, frequenze);

        Assert.Equal(0d, costo.PerditaEvPerOsservazione, 12);
        Assert.True(costo.CoperturaProbabilita > 0d);
    }

    [Fact]
    public void CostoIndicePonderato_PesaIlRegretConLaFrequenza()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack indice = CreaIndiceFinto(tc => tc switch
        {
            < 0 => -0.1,
            0 => -0.004,
            _ => 0.1
        }, tolleranza: 0.005);
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenze(
            penetrazione: 1d / 52d,
            pesiProfondita: new Dictionary<int, double> { [1] = 1d });

        CostoIndicePonderatoHiLoBlackjack costo = new CalcolatoreCostoIndicePonderatoHiLoBlackjack()
            .Calcola(indice, frequenze);

        Assert.Equal((12d / 52d) * 0.004, costo.PerditaEvPerOsservazione, 12);
        Assert.Equal(0.004, costo.PerditaEvMassimaPerUnita, 12);
    }

    [Fact]
    public void CostoIndicePonderato_RifiutaIndiceNonGenerato()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack indice = CreaIndiceFinto(_ => -0.1);
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CalcolaFrequenze();

        Assert.Throws<ArgumentException>(() => new CalcolatoreCostoIndicePonderatoHiLoBlackjack()
            .Calcola(indice, frequenze));
    }


    [Fact]
    public void CatalogoM14_4_EsponeSchemaVersionato()
    {
        Assert.Equal("blackjack-hilo-spread-reference-v1", CatalogoSpreadHiLoM14_4Blackjack.VersioneSchema);
        Assert.Equal(8, CatalogoSpreadHiLoM14_4Blackjack.CreaSchemaStandard().Fasce.Count);
    }

    [Fact]
    public void CatalogoM14_4_EsponeFissoESpreadM6()
    {
        SpreadPuntataFasceHiLoBlackjack fisso = CatalogoSpreadHiLoM14_4Blackjack.CreaPuntataFissaUno();
        SpreadPuntataFasceHiLoBlackjack m6 = CatalogoSpreadHiLoM14_4Blackjack.CreaSpreadM6UnoOtto();

        Assert.Equal(1, fisso.Unita("tc>=5"));
        Assert.Equal(8, m6.Unita("tc>=5"));
    }

    [Fact]
    public void SchemiM14_4_SonoVersionati()
    {
        Assert.Equal("blackjack-hilo-count-frequency-v1", RisultatoFrequenzeTrueCountHiLoBlackjack.VersioneSchema);
        Assert.Equal("blackjack-hilo-band-edge-profile-v1", ProfiloVantaggioFasceHiLoBlackjack.VersioneSchema);
        Assert.Equal("blackjack-hilo-spread-comparison-v1", RisultatoConfrontoSpreadHiLoBlackjack.VersioneSchema);
    }

    private static RisultatoFrequenzeTrueCountHiLoBlackjack CalcolaFrequenze(
        double penetrazione = 0.25,
        int passo = 1,
        IReadOnlyDictionary<int, double>? pesiProfondita = null,
        SchemaFasceTrueCountHiLoBlackjack? schema = null) =>
        new CalcolatoreFrequenzeTrueCountHiLoBlackjack().Calcola(
            new RichiestaFrequenzeTrueCountHiLoBlackjack(
                ComposizioneSabotBlackjack.CreaStandard(1),
                penetrazione,
                passo,
                schema,
                pesiProfondita));

    private static SchemaFasceTrueCountHiLoBlackjack CreaSchemaTreFasce() => new(
    [
        new("negativo", null, -1),
        new("zero", 0, 0),
        new("positivo", 1, null)
    ]);

    private static RisultatoFrequenzeTrueCountHiLoBlackjack CalcolaFrequenzeTreFasceProfonditaUno() =>
        CalcolaFrequenze(
            penetrazione: 1d / 52d,
            pesiProfondita: new Dictionary<int, double> { [1] = 1d },
            schema: CreaSchemaTreFasce());

    private static ProfiloVantaggioFasceHiLoBlackjack CreaProfiloTreFasce(
        double negativo,
        double zero,
        double positivo)
    {
        SchemaFasceTrueCountHiLoBlackjack schema = CreaSchemaTreFasce();
        var valori = new Dictionary<string, double>
        {
            ["negativo"] = negativo,
            ["zero"] = zero,
            ["positivo"] = positivo
        };
        return new ProfiloVantaggioFasceHiLoBlackjack(
            schema,
            CreaStime(schema, fascia => valori[fascia.Id]),
            "profilo sintetico");
    }

    private static IReadOnlyList<StimaVantaggioFasciaHiLoBlackjack> CreaStime(
        SchemaFasceTrueCountHiLoBlackjack schema,
        Func<FasciaTrueCountHiLoBlackjack, double> valore) => schema.Fasce
        .Select(fascia => new StimaVantaggioFasciaHiLoBlackjack(
            fascia,
            100,
            valore(fascia),
            0d,
            0d,
            valore(fascia),
            valore(fascia)))
        .ToArray();

    private static RisultatoGenerazioneIndiceHiLoBlackjack CreaIndiceFinto(
        Func<int, double> differenza,
        double tolleranza = 1e-6)
    {
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(
            new ValutatoreIndiceFinto(differenza));
        return calcolatore.Calcola(
            CreaRichiestaIndice(),
            new VincoliGenerazioneIndiceHiLoBlackjack(
                VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(),
                tolleranza));
    }

    private static RichiestaGenerazioneIndiceHiLoBlackjack CreaRichiestaIndice() => new(
        ComposizioneSabotBlackjack.CreaStandard(1),
        new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 1, 0, 0, 1),
        49,
        new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei]),
        CategoriaCartaBlackjack.Sette,
        RegoleBancoBlackjack.StaSuSoft17(),
        AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack.Stand,
        DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu,
        -1,
        1);

    private sealed class ValutatoreIndiceFinto(Func<int, double> differenza)
        : IValutatorePuntoIndiceHiLoBlackjack
    {
        public ValutazionePuntoIndiceHiLoBlackjack Valuta(
            RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
            VincoliGenerazioneIndiceHiLoBlackjack vincoli,
            int trueCountIntero,
            int runningCountRappresentativo,
            int seedPunto) => new(
                StatoPuntoIndiceHiLoBlackjack.Valutato,
                MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto,
                0d,
                differenza(trueCountIntero),
                null,
                null,
                null,
                null);
    }
}
