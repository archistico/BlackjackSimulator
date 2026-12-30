using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Counting;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class IndiciHiLoM14_3Tests
{
    [Theory]
    [InlineData(1, 286, 6)]
    [InlineData(-1, 286, -6)]
    [InlineData(4, 286, 22)]
    [InlineData(-2, 286, -11)]
    [InlineData(1, 52, 1)]
    [InlineData(-3, 52, -3)]
    [InlineData(6, 26, 3)]
    [InlineData(-6, 26, -3)]
    public void Convertitore_CreaRunningCountCheRicadeNelTrueCountRichiesto(
        int trueCount,
        int carteRimanenti,
        int runningCountAtteso)
    {
        int runningCount = ConvertitoreTrueCountHiLoBlackjack.CreaRunningCountRappresentativo(
            trueCount,
            carteRimanenti);

        Assert.Equal(runningCountAtteso, runningCount);
        Assert.Equal(
            trueCount,
            ConvertitoreTrueCountHiLoBlackjack.CalcolaTrueCountIntero(runningCount, carteRimanenti));
    }

    [Fact]
    public void Convertitore_RilevaTrueCountInteroNonRappresentabile()
    {
        Assert.False(ConvertitoreTrueCountHiLoBlackjack.TryCreaRunningCountRappresentativo(
            5,
            26,
            MetodoConversioneTrueCountBlackjack.TroncamentoVersoZero,
            out _));
    }

    [Fact]
    public void Richiesta_RifiutaAzioniUguali()
    {
        Assert.Throws<ArgumentException>(() => CreaRichiesta(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Hit));
    }

    [Fact]
    public void Richiesta_RifiutaIntervalloVuoto()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(
            minimo: 2,
            massimo: 2));
    }

    [Fact]
    public void Richiesta_RifiutaSplitSenzaCoppia()
    {
        Assert.Throws<ArgumentException>(() => CreaRichiesta(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Split));
    }

    [Fact]
    public void Vincoli_RifiutanoTolleranzaNegativa()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new VincoliGenerazioneIndiceHiLoBlackjack(
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(),
            -0.001));
    }

    [Fact]
    public void CatalogoM6_ContieneQuindiciIndiciUnivoci()
    {
        Assert.Equal(15, CatalogoIndiciHiLoM6Blackjack.Elementi.Count);
        Assert.Equal(
            15,
            CatalogoIndiciHiLoM6Blackjack.Elementi.Select(elemento => elemento.Id).Distinct().Count());
        Assert.Equal("blackjack-hilo-m6-index-reference-v1", CatalogoIndiciHiLoM6Blackjack.VersioneSchema);
    }

    [Theory]
    [InlineData("hard-16-vs-10", 0, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu)]
    [InlineData("hard-15-vs-10", 4, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu)]
    [InlineData("hard-13-vs-2", -1, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu)]
    [InlineData("hard-12-vs-4", 0, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu)]
    [InlineData("hard-11-vs-a", 1, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu)]
    [InlineData("hard-9-vs-7", 3, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu)]
    public void CatalogoM6_EsponeRiferimentiAttesi(
        string id,
        int indice,
        DirezioneIndiceHiLoBlackjack direzione)
    {
        RiferimentoIndiceHiLoM6Blackjack riferimento = CatalogoIndiciHiLoM6Blackjack.Trova(id);

        Assert.Equal(indice, riferimento.IndiceTrueCount);
        Assert.Equal(direzione, riferimento.Direzione);
    }

    [Fact]
    public void Calcolatore_GeneraIndiceCrescenteZero()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            tc => (0d, tc * 0.1),
            minimo: -2,
            massimo: 2);

        Assert.Equal(StatoGenerazioneIndiceHiLoBlackjack.Generato, risultato.Stato);
        Assert.Equal(0, risultato.IndiceGenerato);
    }

    [Fact]
    public void Calcolatore_GeneraIndiceCrescenteQuattro()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            tc => (0d, (tc - 4) * 0.05),
            minimo: 0,
            massimo: 7);

        Assert.Equal(4, risultato.IndiceGenerato);
        Assert.Equal(AffidabilitaIndiceHiLoBlackjack.Esatta, risultato.Affidabilita);
    }

    [Fact]
    public void Calcolatore_GeneraIndiceDecrescenteMenoUno()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            tc => (0d, (-tc - 1) * 0.05),
            minimo: -4,
            massimo: 2,
            direzione: DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu);

        Assert.Equal(-1, risultato.IndiceGenerato);
    }

    [Fact]
    public void Calcolatore_RilevaAndamentoNonMonotono()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            tc => (0d, tc switch { -1 => -0.1, 0 => 0.1, _ => -0.1 }),
            minimo: -1,
            massimo: 1);

        Assert.Equal(StatoGenerazioneIndiceHiLoBlackjack.AndamentoNonMonotono, risultato.Stato);
        Assert.Null(risultato.IndiceGenerato);
    }

    [Fact]
    public void Calcolatore_RilevaAssenzaIncrocioQuandoBaseSempreMigliore()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            _ => (0d, -0.1),
            minimo: -2,
            massimo: 2);

        Assert.Equal(StatoGenerazioneIndiceHiLoBlackjack.NessunIncrocioNellIntervallo, risultato.Stato);
    }

    [Fact]
    public void Calcolatore_RilevaAssenzaIncrocioQuandoDeviazioneSempreMigliore()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            _ => (0d, 0.1),
            minimo: -2,
            massimo: 2);

        Assert.Equal(StatoGenerazioneIndiceHiLoBlackjack.NessunIncrocioNellIntervallo, risultato.Stato);
    }

    [Fact]
    public void Calcolatore_SaltaPuntiIncompatibiliEGeneraIndice()
    {
        var valutatore = new ValutatoreFinto(tc => tc == -2
            ? ValutazionePuntoIndiceHiLoBlackjack.Incompatibile("impossibile")
            : Esatta(0d, tc * 0.1));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            CreaRichiesta(minimo: -2, massimo: 2),
            CreaVincoli());

        Assert.Equal(0, risultato.IndiceGenerato);
        Assert.Equal(StatoPuntoIndiceHiLoBlackjack.Incompatibile, risultato.Punti[0].Stato);
    }

    [Fact]
    public void Calcolatore_ConUnSoloPuntoCompatibileRestituisceDatiInsufficienti()
    {
        var valutatore = new ValutatoreFinto(tc => tc == 0
            ? Esatta(0d, 0d)
            : ValutazionePuntoIndiceHiLoBlackjack.Incompatibile("impossibile"));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            CreaRichiesta(minimo: -1, massimo: 1),
            CreaVincoli());

        Assert.Equal(StatoGenerazioneIndiceHiLoBlackjack.DatiInsufficienti, risultato.Stato);
    }

    [Fact]
    public void Calcolatore_CalcolaCostoNulloPerSogliaPerfetta()
    {
        RisultatoGenerazioneIndiceHiLoBlackjack risultato = CalcolaFinto(
            tc => (0d, tc * 0.1),
            minimo: -2,
            massimo: 2);

        Assert.NotNull(risultato.CostoArrotondamento);
        Assert.Equal(0d, risultato.CostoArrotondamento!.PerditaMassimaPerUnita, 12);
    }

    [Fact]
    public void Calcolatore_MisuraCostoDellaParitaArrotondata()
    {
        var valutatore = new ValutatoreFinto(tc => Esatta(0d, tc switch
        {
            < 0 => -0.1,
            0 => -0.004,
            _ => 0.1
        }));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            CreaRichiesta(minimo: -1, massimo: 1),
            new VincoliGenerazioneIndiceHiLoBlackjack(
                VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(),
                tolleranzaParitaEv: 0.005));

        Assert.Equal(0, risultato.IndiceGenerato);
        Assert.Equal(0.004, risultato.CostoArrotondamento!.PerditaMassimaPerUnita, 12);
    }

    [Fact]
    public void Calcolatore_ConfrontaIndiceGeneratoConRiferimento()
    {
        var richiesta = CreaRichiesta(minimo: -2, massimo: 2, indiceRiferimento: 1);
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(
            new ValutatoreFinto(tc => Esatta(0d, tc * 0.1)));

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            richiesta,
            CreaVincoli());

        Assert.Equal(-1, risultato.ConfrontoRiferimento!.ScartoIntero);
    }

    [Fact]
    public void Calcolatore_ClassificaCampionamentoConIntervalliSeparatiComeConfermato()
    {
        var valutatore = new ValutatoreFinto(tc => Campionato(
            0d,
            tc < 0 ? -0.2 : 0.2,
            erroreDifferenza: 0.01));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            CreaRichiesta(minimo: -1, massimo: 1),
            CreaVincoli());

        Assert.Equal(AffidabilitaIndiceHiLoBlackjack.ConfermataStatisticamente, risultato.Affidabilita);
    }

    [Fact]
    public void Calcolatore_ClassificaCampionamentoConIntervalliSovrappostiComeIncerto()
    {
        var valutatore = new ValutatoreFinto(tc => Campionato(
            0d,
            tc < 0 ? -0.02 : 0.02,
            erroreDifferenza: 0.05));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);

        RisultatoGenerazioneIndiceHiLoBlackjack risultato = calcolatore.Calcola(
            CreaRichiesta(minimo: -1, massimo: 1),
            CreaVincoli());

        Assert.Equal(AffidabilitaIndiceHiLoBlackjack.Incerta, risultato.Affidabilita);
    }

    [Fact]
    public void Calcolatore_UsaSeedDeterministiciPerPunto()
    {
        var valutatore = new ValutatoreFinto(_ => Esatta(0d, 0d));
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);
        RichiestaGenerazioneIndiceHiLoBlackjack richiesta = CreaRichiesta(minimo: -1, massimo: 1);

        calcolatore.Calcola(richiesta, CreaVincoli(seed: 77));
        int[] prima = valutatore.SeedRicevuti.ToArray();
        valutatore.SeedRicevuti.Clear();
        calcolatore.Calcola(richiesta, CreaVincoli(seed: 77));

        Assert.Equal(prima, valutatore.SeedRicevuti);
        Assert.Equal(3, prima.Distinct().Count());
    }

    [Fact]
    public void Calcolatore_RispettaCancellazionePrimaDelPrimoPunto()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();
        var vincoliEv = VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(
            cancellationToken: sorgente.Token);
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(
            new ValutatoreFinto(_ => Esatta(0d, 0d)));

        Assert.Throws<OperationCanceledException>(() => calcolatore.Calcola(
            CreaRichiesta(),
            new VincoliGenerazioneIndiceHiLoBlackjack(vincoliEv)));
    }

    [Fact]
    public void ValutatoreReale_CalcolaScenarioRidottoSenzaStoriaCompressa()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 1, 0, 0, 10);
        var visibili = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 1, 0, 0, 1);
        var richiesta = new RichiestaGenerazioneIndiceHiLoBlackjack(
            composizione,
            visibili,
            9,
            new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei]),
            CategoriaCartaBlackjack.Sette,
            RegoleBancoBlackjack.StaSuSoft17(),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu,
            -1,
            1);
        var valutatore = new ValutatorePuntoIndiceHiLoBlackjack();

        ValutazionePuntoIndiceHiLoBlackjack risultato = valutatore.Valuta(
            richiesta,
            new VincoliGenerazioneIndiceHiLoBlackjack(
                VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti(100)),
            0,
            0,
            123);

        Assert.Equal(StatoPuntoIndiceHiLoBlackjack.Valutato, risultato.Stato);
        Assert.True(double.IsFinite(risultato.EvAzioneBase!.Value));
        Assert.True(double.IsFinite(risultato.EvAzioneDeviazione!.Value));
    }

    [Fact]
    public void ValutatoreReale_MarcaRunningCountImpossibileComeIncompatibile()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 1, 0, 0, 53);
        var visibili = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 1, 0, 0, 1);
        var richiesta = new RichiestaGenerazioneIndiceHiLoBlackjack(
            composizione,
            visibili,
            52,
            new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei]),
            CategoriaCartaBlackjack.Sette,
            RegoleBancoBlackjack.StaSuSoft17(),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu,
            -1,
            1);
        var valutatore = new ValutatorePuntoIndiceHiLoBlackjack();

        ValutazionePuntoIndiceHiLoBlackjack risultato = valutatore.Valuta(
            richiesta,
            CreaVincoli(),
            1,
            1,
            123);

        Assert.Equal(StatoPuntoIndiceHiLoBlackjack.Incompatibile, risultato.Stato);
    }

    [Fact]
    public void Risultato_EsponeVersioneSchemaStabile()
    {
        Assert.Equal("blackjack-hilo-index-generation-v1", RisultatoGenerazioneIndiceHiLoBlackjack.VersioneSchema);
    }

    private static RisultatoGenerazioneIndiceHiLoBlackjack CalcolaFinto(
        Func<int, (double Base, double Deviazione)> curva,
        int minimo,
        int massimo,
        DirezioneIndiceHiLoBlackjack direzione = DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu)
    {
        var valutatore = new ValutatoreFinto(tc =>
        {
            (double baseEv, double deviazioneEv) = curva(tc);
            return Esatta(baseEv, deviazioneEv);
        });
        var calcolatore = new CalcolatoreIndiceHiLoBlackjack(valutatore);
        return calcolatore.Calcola(
            CreaRichiesta(minimo: minimo, massimo: massimo, direzione: direzione),
            CreaVincoli());
    }

    /// <summary>Audit A10: le due azioni usano gli stessi campioni e non sono indipendenti.</summary>
    [Fact]
    public void A10_ErroreStandardDifferenza_CorrispondeAllaDispersioneReale()
    {
        const int Ripetizioni = 100;
        var richiesta = new RichiestaGenerazioneIndiceHiLoBlackjack(
            ComposizioneSabotBlackjack.CreaStandard(1),
            RichiestaPosterioriRangoHiLoBlackjack.CreaComposizione(
                [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sette]),
            26,
            new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei]),
            CategoriaCartaBlackjack.Sette,
            RegoleBancoBlackjack.StaSuSoft17(),
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu,
            -1,
            1);
        var valutatore = new ValutatorePuntoIndiceHiLoBlackjack();
        ValutazionePuntoIndiceHiLoBlackjack[] stime = Enumerable.Range(1, Ripetizioni)
            .Select(seed => valutatore.Valuta(richiesta, CreaVincoli(), 0, 0, seed))
            .ToArray();
        double[] differenze = stime
            .Select(stima => stima.EvAzioneDeviazione!.Value - stima.EvAzioneBase!.Value)
            .ToArray();
        double media = differenze.Average();
        double dispersione = Math.Sqrt(
            differenze.Sum(valore => (valore - media) * (valore - media)) / (Ripetizioni - 1));
        double erroreDichiarato = stime.Average(stima => stima.ErroreStandardDifferenza!.Value);

        // La somma in quadratura degli errori delle due azioni dava un rapporto di circa 0,78.
        Assert.InRange(erroreDichiarato / dispersione, 0.87, 1.15);
    }

    private static RichiestaGenerazioneIndiceHiLoBlackjack CreaRichiesta(
        AzioneGiocatoreBlackjack azioneBase = AzioneGiocatoreBlackjack.Hit,
        AzioneGiocatoreBlackjack azioneDeviazione = AzioneGiocatoreBlackjack.Stand,
        int minimo = -3,
        int massimo = 3,
        DirezioneIndiceHiLoBlackjack direzione = DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu,
        int? indiceRiferimento = null) => new(
            ComposizioneSabotBlackjack.CreaStandard(6),
            RichiestaPosterioriRangoHiLoBlackjack.CreaComposizione(
                [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sette]),
            286,
            new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei]),
            CategoriaCartaBlackjack.Sette,
            RegoleBancoBlackjack.StaSuSoft17(),
            azioneBase,
            azioneDeviazione,
            direzione,
            minimo,
            massimo,
            indiceRiferimento: indiceRiferimento,
            etichettaRiferimento: indiceRiferimento is null ? null : "M6");

    private static VincoliGenerazioneIndiceHiLoBlackjack CreaVincoli(int seed = 12_345) => new(
        VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(
            numeroCampioni: 32,
            seed: seed));

    private static ValutazionePuntoIndiceHiLoBlackjack Esatta(double baseEv, double deviazioneEv) => new(
        StatoPuntoIndiceHiLoBlackjack.Valutato,
        MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto,
        baseEv,
        deviazioneEv,
        null,
        null,
        null,
        null);

    private static ValutazionePuntoIndiceHiLoBlackjack Campionato(
        double baseEv,
        double deviazioneEv,
        double erroreDifferenza)
    {
        double differenza = deviazioneEv - baseEv;
        const double z95 = 1.959963984540054d;
        return new ValutazionePuntoIndiceHiLoBlackjack(
            StatoPuntoIndiceHiLoBlackjack.Valutato,
            MetodoIntegrazioneEvCondizionatoHiLoBlackjack.CampionamentoPosteriore,
            baseEv,
            deviazioneEv,
            erroreDifferenza,
            differenza - (z95 * erroreDifferenza),
            differenza + (z95 * erroreDifferenza),
            null);
    }

    private sealed class ValutatoreFinto : IValutatorePuntoIndiceHiLoBlackjack
    {
        private readonly Func<int, ValutazionePuntoIndiceHiLoBlackjack> _funzione;

        public ValutatoreFinto(Func<int, ValutazionePuntoIndiceHiLoBlackjack> funzione)
        {
            _funzione = funzione;
        }

        public List<int> SeedRicevuti { get; } = [];

        public ValutazionePuntoIndiceHiLoBlackjack Valuta(
            RichiestaGenerazioneIndiceHiLoBlackjack richiesta,
            VincoliGenerazioneIndiceHiLoBlackjack vincoli,
            int trueCountIntero,
            int runningCountRappresentativo,
            int seedPunto)
        {
            SeedRicevuti.Add(seedPunto);
            return _funzione(trueCountIntero);
        }
    }
}
