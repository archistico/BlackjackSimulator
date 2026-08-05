using BlackjackSimulator.Probability.Counting;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Core.Tests;

public sealed class VarianzaSpreadHiLoM15_1Tests
{
    [Fact]
    public void Stimatore_RifiutaCampioniVuoti()
    {
        Assert.Throws<ArgumentException>(() => new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(
            SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4(), [], "test"));
    }

    [Fact]
    public void Stimatore_RifiutaMinimoCampioniNullo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(
            CreaSchemaTreFasce(), CreaCampioniTreFasce(), "test", 0));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Stimatore_RifiutaRendimentiNonFiniti(double valore)
    {
        Assert.Throws<ArgumentException>(() => new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(
            CreaSchemaTreFasce(),
            [new(-1, valore), new(-1, 0), new(0, 0), new(0, 0), new(1, 0), new(1, 0)],
            "test"));
    }

    [Fact]
    public void Stimatore_RifiutaFasciaSenzaCampioniSufficienti()
    {
        Assert.Throws<InvalidOperationException>(() => new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(
            CreaSchemaTreFasce(), [new(-1, 0), new(0, 0), new(1, 0)], "test", 2));
    }

    [Fact]
    public void Stimatore_CalcolaMomentiEmpirici()
    {
        ProfiloMomentiRendimentoFasceHiLoBlackjack profilo = new StimatoreMomentiRendimentoFasceHiLoBlackjack()
            .Calcola(CreaSchemaTreFasce(), CreaCampioniTreFasce(), "sintetico");

        StimaMomentiRendimentoFasciaHiLoBlackjack zero = profilo.Trova("zero");
        Assert.Equal(0d, zero.MediaRendimentoPerUnita, 12);
        Assert.Equal(1d, zero.SecondoMomentoRendimentoPerUnita, 12);
        Assert.Equal(1d, zero.VarianzaRendimentoPerUnita, 12);
        Assert.Equal(1d, zero.DeviazioneStandardRendimentoPerUnita, 12);
        Assert.Equal(-1d, zero.MinimoRendimentoPerUnita, 12);
        Assert.Equal(1d, zero.MassimoRendimentoPerUnita, 12);
    }

    [Fact]
    public void Stimatore_RendimentoCostanteHaVarianzaZero()
    {
        ProfiloMomentiRendimentoFasceHiLoBlackjack profilo = new StimatoreMomentiRendimentoFasceHiLoBlackjack()
            .Calcola(CreaSchemaTreFasce(), CreaCampioniCostanti(), "costante");

        Assert.All(profilo.Stime, stima => Assert.Equal(0d, stima.VarianzaRendimentoPerUnita, 12));
    }

    [Fact]
    public void Profilo_RichiedeOrigine()
    {
        ProfiloMomentiRendimentoFasceHiLoBlackjack valido = CreaProfiloStandard();
        Assert.Throws<ArgumentException>(() => new ProfiloMomentiRendimentoFasceHiLoBlackjack(
            valido.SchemaFasce, valido.Stime, " "));
    }

    [Fact]
    public void Profilo_RifiutaStimeIncomplete()
    {
        ProfiloMomentiRendimentoFasceHiLoBlackjack valido = CreaProfiloStandard();
        Assert.Throws<ArgumentException>(() => new ProfiloMomentiRendimentoFasceHiLoBlackjack(
            valido.SchemaFasce, valido.Stime.Take(7).ToArray(), "test"));
    }

    [Fact]
    public void Profilo_EsponeSchemaVersionato()
    {
        Assert.Equal("blackjack-hilo-band-return-moments-v1", ProfiloMomentiRendimentoFasceHiLoBlackjack.VersioneSchema);
    }

    [Fact]
    public void Calcolatore_RifiutaListaSpreadVuota()
    {
        Assert.Throws<ArgumentException>(() => new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeProfonditaZero(), CreaProfiloStandard(), []));
    }

    [Fact]
    public void Calcolatore_RifiutaSchemaProfiloDifferente()
    {
        ProfiloMomentiRendimentoFasceHiLoBlackjack profilo = new StimatoreMomentiRendimentoFasceHiLoBlackjack()
            .Calcola(CreaSchemaTreFasce(), CreaCampioniTreFasce(), "test");

        Assert.Throws<ArgumentException>(() => new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeProfonditaZero(),
            profilo,
            [SpreadPuntataFasceHiLoBlackjack.CreaFisso(SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4())]));
    }

    [Fact]
    public void Calcolatore_RifiutaSchemaSpreadDifferente()
    {
        Assert.Throws<ArgumentException>(() => new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeProfonditaZero(),
            CreaProfiloStandard(),
            [SpreadPuntataFasceHiLoBlackjack.CreaFisso(CreaSchemaTreFasce())]));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(5)]
    public void PuntataFissa_ScalaMediaLinearmenteEVarianzaQuadraticamente(int unita)
    {
        RisultatoVarianzaSpreadHiLoBlackjack risultato = CalcolaFissoSuTcZero(unita);

        Assert.Equal(unita, risultato.UnitaMedie, 12);
        Assert.Equal(unita * unita, risultato.SecondoMomentoUnita, 12);
        Assert.Equal(0d, risultato.ProfittoAttesoPerOsservazione, 12);
        Assert.Equal(unita * unita, risultato.VarianzaProfittoPerOsservazione, 12);
        Assert.Equal(unita, risultato.DeviazioneStandardProfittoPerOsservazione, 12);
    }

    [Fact]
    public void Calcolatore_UsaSecondoMomentoDellaMiscelaENonMediaDelleVarianzeSoltanto()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        ProfiloMomentiRendimentoFasceHiLoBlackjack profilo = CreaProfiloConMediaPerFascia(schema);
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze = CreaFrequenzeUnaCarta();
        RisultatoVarianzaSpreadHiLoBlackjack risultato = new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            frequenze, profilo, [SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema)]).Spread.Single();

        double mediaAttesa = frequenze.Fasce.Sum(f => f.Probabilita * profilo.Trova(f.Fascia.Id).MediaRendimentoPerUnita);
        double secondoAtteso = frequenze.Fasce.Sum(f => f.Probabilita * profilo.Trova(f.Fascia.Id).SecondoMomentoRendimentoPerUnita);
        Assert.Equal(mediaAttesa, risultato.ProfittoAttesoPerOsservazione, 12);
        Assert.Equal(secondoAtteso - (mediaAttesa * mediaAttesa), risultato.VarianzaProfittoPerOsservazione, 12);
    }

    [Fact]
    public void Calcolatore_ProduceVarianzaNonNegativa()
    {
        RisultatoConfrontoVarianzaSpreadHiLoBlackjack confronto = new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeStandard(),
            CreaProfiloStandard(),
            [
                SpreadPuntataFasceHiLoBlackjack.CreaFisso(SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4()),
                SpreadPuntataFasceHiLoBlackjack.CreaM6(SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4())
            ]);

        Assert.All(confronto.Spread, voce => Assert.True(voce.VarianzaProfittoPerOsservazione >= 0d));
    }

    [Fact]
    public void SpreadM6_AumentaIlSecondoMomentoDelleUnitaRispettoAllaPuntataFissa()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        RisultatoConfrontoVarianzaSpreadHiLoBlackjack confronto = new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeStandard(),
            CreaProfiloStandard(),
            [SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema), SpreadPuntataFasceHiLoBlackjack.CreaM6(schema)]);

        Assert.True(confronto.Trova("Hi-Lo M6 1-8").SecondoMomentoUnita > confronto.Trova("Fisso 1").SecondoMomentoUnita);
    }

    [Fact]
    public void Calcolatore_E_Deterministico()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        var calcolatore = new CalcolatoreVarianzaSpreadHiLoBlackjack();
        RisultatoConfrontoVarianzaSpreadHiLoBlackjack prima = calcolatore.Calcola(
            CreaFrequenzeStandard(), CreaProfiloStandard(), [SpreadPuntataFasceHiLoBlackjack.CreaM6(schema)]);
        RisultatoConfrontoVarianzaSpreadHiLoBlackjack seconda = calcolatore.Calcola(
            CreaFrequenzeStandard(), CreaProfiloStandard(), [SpreadPuntataFasceHiLoBlackjack.CreaM6(schema)]);

        Assert.Equal(prima.Spread, seconda.Spread);
    }

    [Fact]
    public void Risultato_EsponeSchemaVersionato()
    {
        Assert.Equal("blackjack-hilo-spread-variance-v1", RisultatoConfrontoVarianzaSpreadHiLoBlackjack.VersioneSchema);
    }

    [Fact]
    public void Risultato_TrovaSpreadPerNome()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        RisultatoConfrontoVarianzaSpreadHiLoBlackjack risultato = new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeProfonditaZero(), CreaProfiloStandard(), [SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema, 2)]);

        Assert.Equal("Fisso 2", risultato.Trova("Fisso 2").NomeSpread);
    }

    [Fact]
    public void RapportoDeviazioneSuMedia_E_InfinitoQuandoMediaZero()
    {
        Assert.True(double.IsPositiveInfinity(CalcolaFissoSuTcZero(1).RapportoDeviazioneSuProfittoAtteso));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Proiezione_RifiutaNumeroOsservazioniNonPositivo(long osservazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CalcolatoreVarianzaSpreadHiLoBlackjack()
            .ProiettaSessione(CalcolaFissoSuTcZero(1), osservazioni));
    }

    [Fact]
    public void Proiezione_ScalaMediaConNEDeviazioneConRadiceDiN()
    {
        RisultatoVarianzaSpreadHiLoBlackjack baseRound = CalcolaFissoSuTcZero(2);
        ProiezioneMomentiSessioneHiLoBlackjack proiezione = new CalcolatoreVarianzaSpreadHiLoBlackjack()
            .ProiettaSessione(baseRound, 100);

        Assert.Equal(baseRound.ProfittoAttesoPerOsservazione * 100d, proiezione.ProfittoAtteso, 12);
        Assert.Equal(baseRound.VarianzaProfittoPerOsservazione * 100d, proiezione.VarianzaProfitto, 12);
        Assert.Equal(baseRound.DeviazioneStandardProfittoPerOsservazione * 10d, proiezione.DeviazioneStandardProfitto, 12);
    }

    [Fact]
    public void Proiezione_IntervalloNormaleContieneLaMedia()
    {
        ProiezioneMomentiSessioneHiLoBlackjack proiezione = new CalcolatoreVarianzaSpreadHiLoBlackjack()
            .ProiettaSessione(CalcolaFissoSuTcZero(1), 1000);

        Assert.True(proiezione.IntervalloNormale95Inferiore < proiezione.ProfittoAtteso);
        Assert.True(proiezione.IntervalloNormale95Superiore > proiezione.ProfittoAtteso);
    }

    [Fact]
    public void Proiezione_DichiaraIpotesiDiIndipendenzaENormalitaApprossimata()
    {
        ProiezioneMomentiSessioneHiLoBlackjack proiezione = new CalcolatoreVarianzaSpreadHiLoBlackjack()
            .ProiettaSessione(CalcolaFissoSuTcZero(1), 10);

        Assert.Contains("indipendenti", proiezione.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("approssimazione normale", proiezione.Ipotesi, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProfiloMomenti_E_ImmutabileRispettoAllaListaSorgente()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = CreaSchemaTreFasce();
        var stime = new List<StimaMomentiRendimentoFasciaHiLoBlackjack>(
            new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(schema, CreaCampioniTreFasce(), "test").Stime);
        var profilo = new ProfiloMomentiRendimentoFasceHiLoBlackjack(schema, stime, "test");

        stime.Clear();
        Assert.Equal(3, profilo.Stime.Count);
    }

    private static RisultatoVarianzaSpreadHiLoBlackjack CalcolaFissoSuTcZero(int unita)
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        return new CalcolatoreVarianzaSpreadHiLoBlackjack().Calcola(
            CreaFrequenzeProfonditaZero(), CreaProfiloStandard(), [SpreadPuntataFasceHiLoBlackjack.CreaFisso(schema, unita)])
            .Spread.Single();
    }

    private static RisultatoFrequenzeTrueCountHiLoBlackjack CreaFrequenzeProfonditaZero() =>
        new CalcolatoreFrequenzeTrueCountHiLoBlackjack().Calcola(new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1), 0d, pesiProfondita: new Dictionary<int, double> { [0] = 1d }));

    private static RisultatoFrequenzeTrueCountHiLoBlackjack CreaFrequenzeUnaCarta() =>
        new CalcolatoreFrequenzeTrueCountHiLoBlackjack().Calcola(new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1), 1d / 52d, pesiProfondita: new Dictionary<int, double> { [1] = 1d }));

    private static RisultatoFrequenzeTrueCountHiLoBlackjack CreaFrequenzeStandard() =>
        new CalcolatoreFrequenzeTrueCountHiLoBlackjack().Calcola(new RichiestaFrequenzeTrueCountHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1), 0.5, passoCarteOsservate: 5));

    private static ProfiloMomentiRendimentoFasceHiLoBlackjack CreaProfiloStandard()
    {
        SchemaFasceTrueCountHiLoBlackjack schema = SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        var campioni = new List<CampioneRendimentoConteggioHiLoBlackjack>();
        foreach (FasciaTrueCountHiLoBlackjack fascia in schema.Fasce)
        {
            int tc = fascia.MinimoIncluso ?? fascia.MassimoIncluso ?? 0;
            campioni.Add(new(tc, -1d));
            campioni.Add(new(tc, 1d));
        }

        return new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(schema, campioni, "profilo sintetico");
    }

    private static ProfiloMomentiRendimentoFasceHiLoBlackjack CreaProfiloConMediaPerFascia(
        SchemaFasceTrueCountHiLoBlackjack schema)
    {
        var campioni = new List<CampioneRendimentoConteggioHiLoBlackjack>();
        for (int i = 0; i < schema.Fasce.Count; i++)
        {
            FasciaTrueCountHiLoBlackjack fascia = schema.Fasce[i];
            int tc = fascia.MinimoIncluso ?? fascia.MassimoIncluso ?? 0;
            double media = (i - 3) / 10d;
            campioni.Add(new(tc, media - 1d));
            campioni.Add(new(tc, media + 1d));
        }

        return new StimatoreMomentiRendimentoFasceHiLoBlackjack().Calcola(schema, campioni, "medie per fascia");
    }

    private static SchemaFasceTrueCountHiLoBlackjack CreaSchemaTreFasce() => new(
    [
        new("negativo", null, -1),
        new("zero", 0, 0),
        new("positivo", 1, null)
    ]);

    private static CampioneRendimentoConteggioHiLoBlackjack[] CreaCampioniTreFasce() =>
    [
        new(-1, -2d), new(-2, 0d),
        new(0, -1d), new(0, 1d),
        new(1, 0d), new(2, 2d)
    ];

    private static CampioneRendimentoConteggioHiLoBlackjack[] CreaCampioniCostanti() =>
    [
        new(-1, -1d), new(-2, -1d),
        new(0, 0d), new(0, 0d),
        new(1, 1d), new(2, 1d)
    ];
}
