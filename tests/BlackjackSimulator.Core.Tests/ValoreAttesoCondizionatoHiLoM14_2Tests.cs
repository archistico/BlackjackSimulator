using System.Numerics;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Counting;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class ValoreAttesoCondizionatoHiLoM14_2Tests
{
    private static readonly RegoleBancoBlackjack S17 = RegoleBancoBlackjack.StaSuSoft17();
    private static readonly RegoleBancoBlackjack H17 = RegoleBancoBlackjack.PescaSuSoft17Attivo();

    private readonly CalcolatorePosterioriRangoHiLoBlackjack _posteriori = new();
    private readonly CalcolatoreValoreAttesoCondizionatoHiLoBlackjack _evCondizionato = new();
    private readonly CalcolatoreValoreAttesoGiocatoreBlackjack _evEsatto = new();

    [Fact]
    public void Probability_RestaIsolatoDaiLivelliApplicativi()
    {
        string[] riferimenti = typeof(CalcolatoreValoreAttesoCondizionatoHiLoBlackjack)
            .Assembly
            .GetReferencedAssemblies()
            .Select(nome => nome.Name ?? string.Empty)
            .ToArray();

        Assert.Contains("BlackjackSimulator.Core", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Play", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Coaching", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Training", riferimenti);
    }

    [Fact]
    public void SchemiM14_2_SonoVersionati()
    {
        Assert.Equal("blackjack-hilo-rank-posterior-v1", DistribuzionePosterioriRangoHiLoBlackjack.VersioneSchema);
        Assert.Equal("blackjack-hilo-count-conditioned-ev-v1", RisultatoValoreAttesoCondizionatoHiLoBlackjack.VersioneSchema);
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaComposizioneInizialeNulla()
    {
        ComposizioneSabotBlackjack vuota = Vuota();
        Assert.Throws<ArgumentNullException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(null!, vuota, 1, 0));
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaCarteVisibiliNulle()
    {
        Assert.Throws<ArgumentNullException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(
                ComposizioneSabotBlackjack.CreaStandard(1),
                null!,
                52,
                0));
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaComposizioneInizialeVuota()
    {
        Assert.Throws<ArgumentException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(Vuota(), Vuota(), 1, 0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(53)]
    public void RichiestaPosteriori_RifiutaCarteRimanentiFuoriIntervallo(int carteRimanenti)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(
                ComposizioneSabotBlackjack.CreaStandard(1),
                Vuota(),
                carteRimanenti,
                0));
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaCarteVisibiliOltreLaComposizione()
    {
        var iniziale = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 0);
        var visibili = new ComposizioneSabotBlackjack(0, 2, 0, 0, 0, 0, 0, 0, 0, 0);

        Assert.Throws<ArgumentException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(iniziale, visibili, 1, 0));
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaPiuCarteNoteDiQuelleOsservate()
    {
        Assert.Throws<ArgumentException>(() =>
            new RichiestaPosterioriRangoHiLoBlackjack(
                ComposizioneSabotBlackjack.CreaStandard(1),
                Composizione(CategoriaCartaBlackjack.Asso),
                52,
                -1));
    }

    [Fact]
    public void RichiestaPosteriori_SeparaConteggioVisibileEStoriaCompressa()
    {
        var richiesta = RichiestaStandard(
            [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei],
            carteRimanenti: 48,
            runningCount: 2);

        Assert.Equal(1, richiesta.RunningCountCarteVisibili);
        Assert.Equal(1, richiesta.CarteStoricheCompresse);
        Assert.Equal(1, richiesta.RunningCountStoriaCompressa);
    }

    [Fact]
    public void RichiestaPosteriori_RifiutaConteggioResiduoImpossibilePerNumeroCarte()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RichiestaStandard(
            [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei],
            carteRimanenti: 48,
            runningCount: 4));
    }

    [Fact]
    public void Posteriori_SenzaStoriaCompressaProduconoPuntiDeterministici()
    {
        var richiesta = RichiestaStandard(
            [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei],
            carteRimanenti: 49,
            runningCount: 1);

        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(richiesta);

        Assert.Equal(BigInteger.One, risultato.NumeroComposizioniCongiunte);
        Assert.All(risultato.DistribuzioniPerRango.Values, distribuzione =>
        {
            PuntoPosterioreConteggioRangoBlackjack punto = Assert.Single(distribuzione.Punti);
            Assert.Equal(1d, punto.Probabilita, 12);
        });
    }

    [Fact]
    public void Posteriori_RangoBassoRispettaIControlliCombinatori()
    {
        var iniziale = new ComposizioneSabotBlackjack(0, 2, 1, 0, 0, 0, 0, 0, 0, 0);
        var richiesta = new RichiestaPosterioriRangoHiLoBlackjack(
            iniziale,
            Vuota(),
            carteRimanenti: 2,
            runningCount: 1);

        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(richiesta);
        DistribuzionePosterioreRangoBlackjack due = risultato[CategoriaCartaBlackjack.Due];

        Assert.Equal(new BigInteger(2), risultato.NumeroComposizioniCongiunte);
        Assert.Equal(4d / 3d, due.ConteggioAtteso, 12);
        Assert.Equal(2d / 3d, due.ProbabilitaConteggio(1), 12);
        Assert.Equal(1d / 3d, due.ProbabilitaConteggio(2), 12);
    }

    [Fact]
    public void Posteriori_ConCarteNoteCondizionanoSoloLaStoriaResidua()
    {
        var iniziale = new ComposizioneSabotBlackjack(1, 2, 1, 0, 0, 0, 0, 0, 0, 0);
        var richiesta = new RichiestaPosterioriRangoHiLoBlackjack(
            iniziale,
            Composizione(CategoriaCartaBlackjack.Asso),
            carteRimanenti: 2,
            runningCount: 0);

        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(richiesta);

        Assert.Equal(4d / 3d, risultato.ConteggioAtteso(CategoriaCartaBlackjack.Due), 12);
        Assert.Equal(0d, risultato.ConteggioAtteso(CategoriaCartaBlackjack.Asso), 12);
    }

    [Fact]
    public void Posteriori_ProbabilitaMarginaliENextCardSonoNormalizzate()
    {
        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(
            RichiestaStandard([], 52, 5, numeroMazzi: 2));

        Assert.Equal(52d, risultato.SommaConteggiAttesi, 10);
        Assert.Equal(1d, risultato.SommaProbabilitaProssimaCarta, 10);
        Assert.All(risultato.DistribuzioniPerRango.Values,
            distribuzione => Assert.Equal(1d, distribuzione.SommaProbabilita, 10));
    }

    [Fact]
    public void CasoStackExchange_RiproduceLeMarginaliDiRangoM14_1()
    {
        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(
            RichiestaStandard([], 52, 5, numeroMazzi: 2));

        Assert.Equal(new BigInteger(11_292_363), risultato.NumeroComposizioniCongiunte);
        Assert.Equal(45d / 104d,
            risultato.ProbabilitaProssimaCarta(CategoriaCartaBlackjack.Asso) +
            risultato.ProbabilitaProssimaCarta(CategoriaCartaBlackjack.Dieci), 12);
        Assert.Equal(9d / 26d,
            risultato.ProbabilitaProssimaCarta(CategoriaCartaBlackjack.Dieci), 12);
    }

    [Fact]
    public void Posteriori_EspongonoLaProbabilitaDelConteggioStorico()
    {
        var iniziale = new ComposizioneSabotBlackjack(0, 2, 1, 0, 0, 0, 0, 0, 0, 0);
        var richiesta = new RichiestaPosterioriRangoHiLoBlackjack(iniziale, Vuota(), 2, 1);

        DistribuzionePosterioriRangoHiLoBlackjack risultato = _posteriori.Calcola(richiesta);

        Assert.Equal(1d, risultato.ProbabilitaRunningCountStoriaCompressa, 12);
    }

    [Fact]
    public void Posteriori_RifiutanoConteggioCombinatoriamenteImpossibile()
    {
        var iniziale = new ComposizioneSabotBlackjack(1, 0, 0, 0, 0, 0, 1, 0, 0, 0);
        var richiesta = new RichiestaPosterioriRangoHiLoBlackjack(iniziale, Vuota(), 1, 1);

        Assert.Throws<InvalidOperationException>(() => _posteriori.Calcola(richiesta));
    }

    [Fact]
    public void Posteriori_RispettanoLaCancellazione()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();

        Assert.Throws<OperationCanceledException>(() => _posteriori.Calcola(
            RichiestaStandard([], 52, 5, numeroMazzi: 2),
            sorgente.Token));
    }

    [Fact]
    public void Vincoli_RifiutanoMetodoNonRiconosciuto()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VincoliValoreAttesoCondizionatoHiLoBlackjack(
                (MetodoIntegrazioneEvCondizionatoHiLoBlackjack)99));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Vincoli_RifiutanoBudgetEsattoNonPositivo(int limite)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VincoliValoreAttesoCondizionatoHiLoBlackjack(
                MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto,
                massimoStatiPosterioriEsatti: limite));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void Vincoli_RifiutanoCampioniInsufficienti(int campioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VincoliValoreAttesoCondizionatoHiLoBlackjack(
                MetodoIntegrazioneEvCondizionatoHiLoBlackjack.CampionamentoPosteriore,
                numeroCampioni: campioni));
    }

    [Fact]
    public void RichiestaEv_RichiedeManoECartaBancoTraLeCarteNote()
    {
        var posteriori = RichiestaStandard([], 49, 1);

        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
            posteriori,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            S17));
    }

    [Fact]
    public void RichiestaEv_RifiutaSplitSenzaCoppia()
    {
        RichiestaPosterioriRangoHiLoBlackjack posteriori = RichiestaStandard(
            [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei],
            49,
            1);

        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
            posteriori,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            S17,
            splitConsentito: true));
    }

    [Fact]
    public void RichiestaEv_RifiutaResplitDellaCategoriaDieciAggregata()
    {
        RichiestaPosterioriRangoHiLoBlackjack posteriori = RichiestaStandard(
            [CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei],
            49,
            -1);

        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
            posteriori,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Dieci),
            CategoriaCartaBlackjack.Sei,
            S17,
            splitConsentito: true,
            massimoManiSplit: 4));
    }

    [Fact]
    public void EvEsatto_SenzaStoriaCoincideConM12CompositionDependent()
    {
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            mano: Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            cartaBanco: CategoriaCartaBlackjack.Sei,
            carteRimanenti: 49,
            runningCount: 1);
        ComposizioneSabotBlackjack residua = ComposizioneDopoCarteNote(
            1,
            CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Sei,
            CategoriaCartaBlackjack.Sei);

        RisultatoValoreAttesoCondizionatoHiLoBlackjack condizionato = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());
        RisultatoCalcoloValoreAttesoBlackjack esatto = _evEsatto.Calcola(new RichiestaValoreAttesoGiocatoreBlackjack(
            residua,
            richiesta.ManoGiocatore,
            richiesta.CartaScopertaBanco,
            S17));

        Assert.Equal(esatto.EvStand, condizionato[AzioneGiocatoreBlackjack.Stand].Media, 12);
        Assert.Equal(esatto.EvHit!.Value, condizionato[AzioneGiocatoreBlackjack.Hit].Media, 12);
        Assert.Equal(esatto.EvDoubleDown!.Value, condizionato[AzioneGiocatoreBlackjack.DoubleDown].Media, 12);
        Assert.Equal(esatto.AzioneMigliore, condizionato.AzioneMigliore);
    }

    [Fact]
    public void EvEsatto_EnumeraTuttaLaMassaPosteriore()
    {
        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            CreaRichiestaEvStandard(
                Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
                CategoriaCartaBlackjack.Sei,
                carteRimanenti: 48,
                runningCount: 2),
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());

        Assert.True(risultato.IsEsatto);
        Assert.Equal(new BigInteger(5), risultato.NumeroComposizioniPosteriori);
        Assert.Equal(5, risultato.ComposizioniDistinteValutate);
        Assert.Equal(1d, risultato.MassaPosterioreEnumerata!.Value, 10);
        Assert.All(risultato.Statistiche.Values, statistica => Assert.Null(statistica.ErroreStandardStima));
    }

    [Fact]
    public void EvEsatto_ConUnaCartaStoricaCoincideConMediaManualePonderata()
    {
        ManoProbabilitaBlackjack mano = Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei);
        CategoriaCartaBlackjack banco = CategoriaCartaBlackjack.Sei;
        ComposizioneSabotBlackjack baseResidua = ComposizioneDopoCarteNote(1, CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei);
        CategoriaCartaBlackjack[] basse =
        [
            CategoriaCartaBlackjack.Due,
            CategoriaCartaBlackjack.Tre,
            CategoriaCartaBlackjack.Quattro,
            CategoriaCartaBlackjack.Cinque,
            CategoriaCartaBlackjack.Sei
        ];

        double pesoTotale = basse.Sum(categoria => baseResidua[categoria]);
        double mediaManuale = 0d;
        foreach (CategoriaCartaBlackjack cartaStorica in basse)
        {
            double peso = baseResidua[cartaStorica] / pesoTotale;
            ComposizioneSabotBlackjack residua = baseResidua.Rimuovi(cartaStorica);
            double ev = _evEsatto.Calcola(new RichiestaValoreAttesoGiocatoreBlackjack(
                residua,
                mano,
                banco,
                S17)).EvStand;
            mediaManuale += peso * ev;
        }

        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            CreaRichiestaEvStandard(mano, banco, 48, 2),
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());

        Assert.Equal(mediaManuale, risultato[AzioneGiocatoreBlackjack.Stand].Media, 11);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void EvEsatto_SupportaS17EH17(bool pescaSoft17)
    {
        RegoleBancoBlackjack regole = pescaSoft17 ? H17 : S17;
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette),
            CategoriaCartaBlackjack.Sei,
            49,
            runningCount: 0,
            regoleBanco: regole);

        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());

        Assert.True(double.IsFinite(risultato.ValoreAttesoMigliore));
    }

    [Fact]
    public void EvEsatto_SupportaPeekNegativo()
    {
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Asso,
            49,
            runningCount: -1,
            condizionamentoPeek: CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());

        Assert.True(double.IsFinite(risultato.ValoreAttesoMigliore));
    }

    [Fact]
    public void EvEsatto_PuoIntegrareLoSplit()
    {
        var iniziale = new ComposizioneSabotBlackjack(1, 1, 1, 1, 1, 2, 1, 3, 1, 4);
        ComposizioneSabotBlackjack visibili = Composizione(
            CategoriaCartaBlackjack.Otto,
            CategoriaCartaBlackjack.Otto,
            CategoriaCartaBlackjack.Sei);
        var posteriori = new RichiestaPosterioriRangoHiLoBlackjack(
            iniziale,
            visibili,
            carteRimanenti: 13,
            runningCount: 1);
        var richiesta = new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
            posteriori,
            Mano(CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Otto),
            CategoriaCartaBlackjack.Sei,
            S17,
            splitConsentito: true,
            massimoManiSplit: 2);

        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());

        Assert.Contains(AzioneGiocatoreBlackjack.Split, risultato.Statistiche.Keys);
        Assert.True(double.IsFinite(risultato[AzioneGiocatoreBlackjack.Split].Media));
    }

    [Fact]
    public void EvEsatto_RispettaIlBudgetDelleComposizioni()
    {
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            48,
            2);

        BudgetPosterioriRangoHiLoSuperatoException errore = Assert.Throws<BudgetPosterioriRangoHiLoSuperatoException>(() =>
            _evCondizionato.Calcola(
                richiesta,
                VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti(massimoStatiPosterioriEsatti: 4)));

        Assert.Equal(4, errore.Limite);
        Assert.Equal(new BigInteger(5), errore.StatiRichiesti);
    }

    [Fact]
    public void EvCampionato_E_RiproducibileConSeedFisso()
    {
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            48,
            2);
        VincoliValoreAttesoCondizionatoHiLoBlackjack vincoli =
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(100, seed: 777);

        RisultatoValoreAttesoCondizionatoHiLoBlackjack primo = _evCondizionato.Calcola(richiesta, vincoli);
        RisultatoValoreAttesoCondizionatoHiLoBlackjack secondo = _evCondizionato.Calcola(richiesta, vincoli);

        Assert.Equal(primo[AzioneGiocatoreBlackjack.Stand].Media, secondo[AzioneGiocatoreBlackjack.Stand].Media, 12);
        Assert.Equal(primo.ComposizioniDistinteValutate, secondo.ComposizioniDistinteValutate);
    }

    [Fact]
    public void EvCampionato_EsponeErroreStandardEIntervallo()
    {
        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            CreaRichiestaEvStandard(
                Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
                CategoriaCartaBlackjack.Sei,
                48,
                2),
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(100, seed: 123));

        StatisticaValoreAttesoCondizionatoHiLoBlackjack statistica =
            risultato[AzioneGiocatoreBlackjack.Stand];
        Assert.False(risultato.IsEsatto);
        Assert.Null(risultato.MassaPosterioreEnumerata);
        Assert.NotNull(statistica.ErroreStandardStima);
        Assert.NotNull(statistica.IntervalloConfidenza95Inferiore);
        Assert.NotNull(statistica.IntervalloConfidenza95Superiore);
        Assert.Equal(100, statistica.NumeroOsservazioni);
    }

    [Fact]
    public void EvCampionato_ConvergeVersoLEsattoNelCasoRidotto()
    {
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            48,
            2);
        RisultatoValoreAttesoCondizionatoHiLoBlackjack esatto = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaEsatti());
        RisultatoValoreAttesoCondizionatoHiLoBlackjack campionato = _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(2_000, seed: 456));

        Assert.InRange(
            Math.Abs(esatto[AzioneGiocatoreBlackjack.Stand].Media - campionato[AzioneGiocatoreBlackjack.Stand].Media),
            0d,
            0.03d);
        Assert.InRange(campionato.ComposizioniDistinteValutate, 1, 5);
    }

    [Fact]
    public void EvCondizionato_RispettaLaCancellazione()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();
        RichiestaValoreAttesoCondizionatoHiLoBlackjack richiesta = CreaRichiestaEvStandard(
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            48,
            2);

        Assert.Throws<OperationCanceledException>(() => _evCondizionato.Calcola(
            richiesta,
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(
                10,
                cancellationToken: sorgente.Token)));
    }

    [Fact]
    public void Risultato_DistingueDispersionePosterioreDaErroreDiCampionamento()
    {
        RisultatoValoreAttesoCondizionatoHiLoBlackjack risultato = _evCondizionato.Calcola(
            CreaRichiestaEvStandard(
                Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
                CategoriaCartaBlackjack.Sei,
                48,
                2),
            VincoliValoreAttesoCondizionatoHiLoBlackjack.CreaCampionamento(200, seed: 42));

        StatisticaValoreAttesoCondizionatoHiLoBlackjack statistica =
            risultato[AzioneGiocatoreBlackjack.Stand];
        Assert.True(statistica.DeviazioneStandardTraComposizioni >= 0d);
        Assert.True(statistica.ErroreStandardStima!.Value >= 0d);
        Assert.True(statistica.Minimo <= statistica.Media);
        Assert.True(statistica.Massimo >= statistica.Media);
    }

    private static RichiestaValoreAttesoCondizionatoHiLoBlackjack CreaRichiestaEvStandard(
        ManoProbabilitaBlackjack mano,
        CategoriaCartaBlackjack cartaBanco,
        int carteRimanenti,
        int runningCount,
        RegoleBancoBlackjack? regoleBanco = null,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno)
    {
        CategoriaCartaBlackjack[] visibili = mano.Carte.Append(cartaBanco).ToArray();
        var posteriori = RichiestaStandard(visibili, carteRimanenti, runningCount);
        return new RichiestaValoreAttesoCondizionatoHiLoBlackjack(
            posteriori,
            mano,
            cartaBanco,
            regoleBanco ?? S17,
            condizionamentoPeek);
    }

    private static RichiestaPosterioriRangoHiLoBlackjack RichiestaStandard(
        IEnumerable<CategoriaCartaBlackjack> visibili,
        int carteRimanenti,
        int runningCount,
        int numeroMazzi = 1) =>
        RichiestaPosterioriRangoHiLoBlackjack.CreaStandard(
            numeroMazzi,
            visibili,
            carteRimanenti,
            runningCount);

    private static ManoProbabilitaBlackjack Mano(params CategoriaCartaBlackjack[] carte) => new(carte);

    private static ComposizioneSabotBlackjack Composizione(params CategoriaCartaBlackjack[] categorie) =>
        RichiestaPosterioriRangoHiLoBlackjack.CreaComposizione(categorie);

    private static ComposizioneSabotBlackjack Vuota() =>
        new(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

    private static ComposizioneSabotBlackjack ComposizioneDopoCarteNote(
        int numeroMazzi,
        params CategoriaCartaBlackjack[] carteNote)
    {
        ComposizioneSabotBlackjack composizione = ComposizioneSabotBlackjack.CreaStandard(numeroMazzi);
        foreach (CategoriaCartaBlackjack carta in carteNote)
        {
            composizione = composizione.Rimuovi(carta);
        }

        return composizione;
    }
}
