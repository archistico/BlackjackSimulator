using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Core.Tests;

public sealed class DistribuzioneBancoEsattaTests
{
    private readonly CalcolatoreDistribuzioneBancoBlackjack _calcolatore = new();


    [Fact]
    public void ProgettoProbability_NonDipendeDaConsolePlayTrainingOReporting()
    {
        string[] riferimenti = typeof(CalcolatoreDistribuzioneBancoBlackjack)
            .Assembly
            .GetReferencedAssemblies()
            .Select(nome => nome.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain("BlackjackSimulator.Console", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Play", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Training", riferimenti);
        Assert.DoesNotContain("BlackjackSimulator.Reporting", riferimenti);
        Assert.Contains("BlackjackSimulator.Core", riferimenti);
    }

    [Theory]
    [InlineData(Rango.Asso, CategoriaCartaBlackjack.Asso)]
    [InlineData(Rango.Dieci, CategoriaCartaBlackjack.Dieci)]
    [InlineData(Rango.Fante, CategoriaCartaBlackjack.Dieci)]
    [InlineData(Rango.Donna, CategoriaCartaBlackjack.Dieci)]
    [InlineData(Rango.Re, CategoriaCartaBlackjack.Dieci)]
    public void Categoria_DaRango_NormalizzaLeFigure(
        Rango rango,
        CategoriaCartaBlackjack attesa)
    {
        Assert.Equal(attesa, CategoriaCartaBlackjackExtensions.DaRango(rango));
    }

    [Fact]
    public void Categoria_DaRango_RifiutaIlJolly()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CategoriaCartaBlackjackExtensions.DaRango(Rango.Jolly));
    }

    [Theory]
    [InlineData(1, 52, 4, 16)]
    [InlineData(6, 312, 24, 96)]
    [InlineData(8, 416, 32, 128)]
    public void ComposizioneStandard_ContieneIConteggiAttesi(
        int mazzi,
        int totale,
        int assi,
        int dieci)
    {
        ComposizioneSabotBlackjack composizione = ComposizioneSabotBlackjack.CreaStandard(mazzi);

        Assert.Equal(totale, composizione.TotaleCarte);
        Assert.Equal(assi, composizione.Assi);
        Assert.Equal(dieci, composizione.CarteValoreDieci);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void ComposizioneStandard_RifiutaNumeroMazziNonSupportato(int mazzi)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            ComposizioneSabotBlackjack.CreaStandard(mazzi));
    }

    [Fact]
    public void Composizione_Rimuovi_RestituisceUnaNuovaIstanzaSenzaMutareLOriginale()
    {
        ComposizioneSabotBlackjack originale = ComposizioneSabotBlackjack.CreaStandard(1);

        ComposizioneSabotBlackjack aggiornata = originale.Rimuovi(CategoriaCartaBlackjack.Asso);

        Assert.Equal(4, originale.Assi);
        Assert.Equal(52, originale.TotaleCarte);
        Assert.Equal(3, aggiornata.Assi);
        Assert.Equal(51, aggiornata.TotaleCarte);
    }

    [Fact]
    public void Composizione_DaCarte_RaggruppaDieciEFigureIgnorandoISemi()
    {
        Carta[] carte =
        [
            C(Rango.Dieci, Seme.Cuori),
            C(Rango.Fante, Seme.Quadri),
            C(Rango.Donna, Seme.Fiori),
            C(Rango.Re, Seme.Picche),
            C(Rango.Asso, Seme.Picche)
        ];

        ComposizioneSabotBlackjack composizione = ComposizioneSabotBlackjack.DaCarte(carte);

        Assert.Equal(5, composizione.TotaleCarte);
        Assert.Equal(1, composizione.Assi);
        Assert.Equal(4, composizione.CarteValoreDieci);
    }

    [Fact]
    public void Composizione_DaCarte_RifiutaIlJolly()
    {
        Assert.Throws<ArgumentException>(() =>
            ComposizioneSabotBlackjack.DaCarte([Carta.CreaJolly()]));
    }

    [Fact]
    public void Composizione_RifiutaConteggiNegativi()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ComposizioneSabotBlackjack(-1, 0, 0, 0, 0, 0, 0, 0, 0, 0));
    }

    [Fact]
    public void Composizione_Rimuovi_RifiutaCarteNonDisponibili()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 0);

        Assert.Throws<InvalidOperationException>(() =>
            composizione.Rimuovi(CategoriaCartaBlackjack.Asso));
    }

    [Fact]
    public void Richiesta_RifiutaComposizioneVuota()
    {
        var vuota = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 0, 0, 0);

        Assert.Throws<ArgumentException>(() => Richiesta(
            vuota,
            CategoriaCartaBlackjack.Cinque,
            RegoleBancoBlackjack.StaSuSoft17()));
    }

    [Fact]
    public void Richiesta_RifiutaPeekSuCartaDiversaDaAssoODieci()
    {
        Assert.Throws<ArgumentException>(() => Richiesta(
            ComposizioneSabotBlackjack.CreaStandard(1),
            CategoriaCartaBlackjack.Cinque,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso));
    }

    [Fact]
    public void Calcolo_CartaCopertaSetteControDieci_ProduceDiciassetteCerto()
    {
        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 1, 0, 0, 0),
            CategoriaCartaBlackjack.Dieci);

        AssertProbabilitaCerta(distribuzione, EsitoFinaleBancoBlackjack.Diciassette);
    }

    [Fact]
    public void Calcolo_AssoEDieci_ProduceBlackjackNaturaleCerto()
    {
        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 0, 0, 1),
            CategoriaCartaBlackjack.Asso);

        AssertProbabilitaCerta(distribuzione, EsitoFinaleBancoBlackjack.BlackjackNaturale);
    }

    [Fact]
    public void Calcolo_VentunoConTreCarte_NonEBlackjackNaturale()
    {
        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 0, 0, 0, 1),
            CategoriaCartaBlackjack.Cinque);

        Assert.Equal(0d, distribuzione.BlackjackNaturale, precision: 12);
        Assert.Equal(1d, distribuzione.VentunoNonNaturale, precision: 12);
    }

    [Fact]
    public void Calcolo_HardSediciODieciCoperto_ProduceVentiOSballamento()
    {
        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 0, 0, 0, 1),
            CategoriaCartaBlackjack.Dieci);

        Assert.Equal(0.5d, distribuzione.Venti, precision: 12);
        Assert.Equal(0.5d, distribuzione.Sballamento, precision: 12);
    }

    [Fact]
    public void Calcolo_SabotRidotto_EsponeEsaurimentoSenzaPerdereProbabilita()
    {
        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 0),
            CategoriaCartaBlackjack.Due);

        Assert.Equal(1d, distribuzione.SabotEsaurito, precision: 12);
        Assert.False(distribuzione.IsCompleta);
        Assert.Equal(1d, distribuzione.Totale, precision: 12);
    }

    [Fact]
    public void Calcolo_Soft17_DistingueS17DaH17()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 0, 0, 0, 0, 1, 0, 0, 0, 0);

        DistribuzioneEsitiBancoBlackjack s17 = Calcola(
            composizione,
            CategoriaCartaBlackjack.Asso,
            RegoleBancoBlackjack.StaSuSoft17());
        DistribuzioneEsitiBancoBlackjack h17 = Calcola(
            composizione,
            CategoriaCartaBlackjack.Asso,
            RegoleBancoBlackjack.PescaSuSoft17Attivo());

        Assert.Equal(0.5d, s17.Diciassette, precision: 12);
        Assert.Equal(0.5d, s17.Diciotto, precision: 12);
        Assert.Equal(0d, h17.Diciassette, precision: 12);
        Assert.Equal(1d, h17.Diciotto, precision: 12);
    }

    [Fact]
    public void PeekConAsso_EscludeLaCartaCopertaDaDieciMaLaLasciaNelSabot()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 1, 0, 0, 0, 1);

        DistribuzioneEsitiBancoBlackjack senzaPeek = Calcola(
            composizione,
            CategoriaCartaBlackjack.Asso,
            RegoleBancoBlackjack.PescaSuSoft17Attivo());
        DistribuzioneEsitiBancoBlackjack blackjackEscluso = Calcola(
            composizione,
            CategoriaCartaBlackjack.Asso,
            RegoleBancoBlackjack.PescaSuSoft17Attivo(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        Assert.Equal(0.5d, senzaPeek.BlackjackNaturale, precision: 12);
        Assert.Equal(0.5d, senzaPeek.Diciassette, precision: 12);
        Assert.Equal(0d, blackjackEscluso.BlackjackNaturale, precision: 12);
        Assert.Equal(1d, blackjackEscluso.Diciassette, precision: 12);
    }

    [Fact]
    public void PeekConDieci_EscludeLAssoComeCartaCoperta()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 0, 0, 0, 0, 0, 1, 0, 0, 0);

        DistribuzioneEsitiBancoBlackjack senzaPeek = Calcola(
            composizione,
            CategoriaCartaBlackjack.Dieci);
        DistribuzioneEsitiBancoBlackjack blackjackEscluso = Calcola(
            composizione,
            CategoriaCartaBlackjack.Dieci,
            condizionamento: CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        Assert.Equal(0.5d, senzaPeek.BlackjackNaturale, precision: 12);
        Assert.Equal(0.5d, senzaPeek.Diciassette, precision: 12);
        Assert.Equal(0d, blackjackEscluso.BlackjackNaturale, precision: 12);
        Assert.Equal(1d, blackjackEscluso.Diciassette, precision: 12);
    }

    [Fact]
    public void PeekConEventoImpossibile_GeneraErroreEsplicito()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 0, 0, 2);
        RichiestaDistribuzioneBancoBlackjack richiesta = Richiesta(
            composizione,
            CategoriaCartaBlackjack.Asso,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        Assert.Throws<InvalidOperationException>(() => _calcolatore.Calcola(richiesta));
    }

    [Theory]
    [InlineData(CategoriaCartaBlackjack.Asso)]
    [InlineData(CategoriaCartaBlackjack.Due)]
    [InlineData(CategoriaCartaBlackjack.Tre)]
    [InlineData(CategoriaCartaBlackjack.Quattro)]
    [InlineData(CategoriaCartaBlackjack.Cinque)]
    [InlineData(CategoriaCartaBlackjack.Sei)]
    [InlineData(CategoriaCartaBlackjack.Sette)]
    [InlineData(CategoriaCartaBlackjack.Otto)]
    [InlineData(CategoriaCartaBlackjack.Nove)]
    [InlineData(CategoriaCartaBlackjack.Dieci)]
    public void SabotStandard_UnMazzo_ProduceProbabilitaNonNegativeENormalizzate(
        CategoriaCartaBlackjack cartaScoperta)
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(cartaScoperta);

        RisultatoCalcoloDistribuzioneBancoBlackjack risultato = _calcolatore.Calcola(Richiesta(
            composizione,
            cartaScoperta,
            RegoleBancoBlackjack.StaSuSoft17()));

        Assert.True(risultato.Normalizzato);
        Assert.Equal(1d, risultato.Distribuzione.Totale, precision: 12);
        Assert.True(risultato.Distribuzione.IsCompleta);
        Assert.All(
            Enum.GetValues<EsitoFinaleBancoBlackjack>(),
            esito => Assert.InRange(risultato.Distribuzione[esito], 0d, 1d));
    }

    [Fact]
    public void SabotStandard_UnMazzo_UpcardCinqueS17_CorrispondeAlRiferimentoVersionato()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(CategoriaCartaBlackjack.Cinque);

        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            composizione,
            CategoriaCartaBlackjack.Cinque);

        Assert.Equal(0d, distribuzione.BlackjackNaturale, precision: 12);
        Assert.Equal(0.1196872903844351d, distribuzione.Diciassette, precision: 12);
        Assert.Equal(0.12348305862492073d, distribuzione.Diciotto, precision: 12);
        Assert.Equal(0.11690947571246704d, distribuzione.Diciannove, precision: 12);
        Assert.Equal(0.10469365813771475d, distribuzione.Venti, precision: 12);
        Assert.Equal(0.10632136429637964d, distribuzione.VentunoNonNaturale, precision: 12);
        Assert.Equal(0.4289051528440827d, distribuzione.Sballamento, precision: 12);
    }

    [Fact]
    public void SabotStandard_UnMazzo_AssoConPeek_CorrispondeAlRiferimentoVersionato()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(CategoriaCartaBlackjack.Asso);

        DistribuzioneEsitiBancoBlackjack distribuzione = Calcola(
            composizione,
            CategoriaCartaBlackjack.Asso,
            condizionamento: CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        Assert.Equal(0d, distribuzione.BlackjackNaturale, precision: 12);
        Assert.Equal(0.18378593840602184d, distribuzione.Diciassette, precision: 12);
        Assert.Equal(0.1908901660115011d, distribuzione.Diciotto, precision: 12);
        Assert.Equal(0.18867989934595686d, distribuzione.Diciannove, precision: 12);
        Assert.Equal(0.19169199620884192d, distribuzione.Venti, precision: 12);
        Assert.Equal(0.0751370569466739d, distribuzione.VentunoNonNaturale, precision: 12);
        Assert.Equal(0.16981494308100437d, distribuzione.Sballamento, precision: 12);
    }

    [Fact]
    public void Calcolo_RipetutoConLoStessoInput_ProduceLoStessoRisultatoESfruttaLaCacheLocale()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(8).Rimuovi(CategoriaCartaBlackjack.Sei);
        RichiestaDistribuzioneBancoBlackjack richiesta = Richiesta(
            composizione,
            CategoriaCartaBlackjack.Sei,
            RegoleBancoBlackjack.PescaSuSoft17Attivo());

        RisultatoCalcoloDistribuzioneBancoBlackjack primo = _calcolatore.Calcola(richiesta);
        RisultatoCalcoloDistribuzioneBancoBlackjack secondo = _calcolatore.Calcola(richiesta);

        Assert.Equal(primo.Distribuzione.Diciassette, secondo.Distribuzione.Diciassette, precision: 15);
        Assert.Equal(primo.Distribuzione.Sballamento, secondo.Distribuzione.Sballamento, precision: 15);
        Assert.Equal(primo.StatiMemorizzati, secondo.StatiMemorizzati);
        Assert.Equal(primo.CacheHit, secondo.CacheHit);
        Assert.InRange(primo.StatiMemorizzati, 1, 5_000);
        Assert.True(primo.CacheHit > 0);
    }

    [Fact]
    public void Calcolo_NonMutaLaComposizioneFornita()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(CategoriaCartaBlackjack.Dieci);
        int assiPrima = composizione.Assi;
        int dieciPrima = composizione.CarteValoreDieci;
        int totalePrima = composizione.TotaleCarte;

        _ = Calcola(composizione, CategoriaCartaBlackjack.Dieci);

        Assert.Equal(assiPrima, composizione.Assi);
        Assert.Equal(dieciPrima, composizione.CarteValoreDieci);
        Assert.Equal(totalePrima, composizione.TotaleCarte);
    }

    [Fact]
    public void Calcolo_EInvarianteRispettoAiSemi()
    {
        ComposizioneSabotBlackjack cuori = ComposizioneSabotBlackjack.DaCarte(
        [
            C(Rango.Asso, Seme.Cuori),
            C(Rango.Sei, Seme.Cuori),
            C(Rango.Dieci, Seme.Cuori)
        ]);
        ComposizioneSabotBlackjack misti = ComposizioneSabotBlackjack.DaCarte(
        [
            C(Rango.Asso, Seme.Picche),
            C(Rango.Sei, Seme.Quadri),
            C(Rango.Re, Seme.Fiori)
        ]);

        DistribuzioneEsitiBancoBlackjack prima = Calcola(cuori, CategoriaCartaBlackjack.Cinque);
        DistribuzioneEsitiBancoBlackjack seconda = Calcola(misti, CategoriaCartaBlackjack.Cinque);

        foreach (EsitoFinaleBancoBlackjack esito in Enum.GetValues<EsitoFinaleBancoBlackjack>())
        {
            Assert.Equal(prima[esito], seconda[esito], precision: 15);
        }
    }

    [Fact]
    public void SabotRidotto_CorrispondeAEnumerazioneEsaustivaIndipendente()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 1, 0, 0, 1, 1, 0, 0, 0, 1);
        const CategoriaCartaBlackjack cartaScoperta = CategoriaCartaBlackjack.Cinque;

        DistribuzioneEsitiBancoBlackjack calcolata = Calcola(
            composizione,
            cartaScoperta,
            RegoleBancoBlackjack.PescaSuSoft17Attivo());
        IReadOnlyDictionary<EsitoFinaleBancoBlackjack, double> enumerata = EnumeraSenzaMemoization(
            composizione,
            cartaScoperta,
            pescaSuSoft17: true);

        foreach (EsitoFinaleBancoBlackjack esito in Enum.GetValues<EsitoFinaleBancoBlackjack>())
        {
            Assert.Equal(enumerata[esito], calcolata[esito], precision: 12);
        }
    }

    [Fact]
    public void SabotStandard_ConfrontoMonteCarloRestaEntroLaTolleranzaDidattica()
    {
        const int simulazioni = 40_000;
        var random = new Random(123456);
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(CategoriaCartaBlackjack.Cinque);
        DistribuzioneEsitiBancoBlackjack esatta = Calcola(
            composizione,
            CategoriaCartaBlackjack.Cinque);

        int sballamenti = 0;
        int diciassette = 0;
        for (int indice = 0; indice < simulazioni; indice++)
        {
            EsitoFinaleBancoBlackjack esito = SimulaBanco(
                composizione,
                CategoriaCartaBlackjack.Cinque,
                pescaSuSoft17: false,
                random);

            if (esito == EsitoFinaleBancoBlackjack.Sballamento)
            {
                sballamenti++;
            }
            else if (esito == EsitoFinaleBancoBlackjack.Diciassette)
            {
                diciassette++;
            }
        }

        Assert.InRange(
            sballamenti / (double)simulazioni,
            esatta.Sballamento - 0.015,
            esatta.Sballamento + 0.015);
        Assert.InRange(
            diciassette / (double)simulazioni,
            esatta.Diciassette - 0.015,
            esatta.Diciassette + 0.015);
    }

    private DistribuzioneEsitiBancoBlackjack Calcola(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack cartaScoperta,
        RegoleBancoBlackjack? regole = null,
        CondizionamentoPeekBancoBlackjack condizionamento = CondizionamentoPeekBancoBlackjack.Nessuno) =>
        _calcolatore.Calcola(Richiesta(
            composizione,
            cartaScoperta,
            regole ?? RegoleBancoBlackjack.StaSuSoft17(),
            condizionamento)).Distribuzione;

    private static RichiestaDistribuzioneBancoBlackjack Richiesta(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack cartaScoperta,
        RegoleBancoBlackjack regole,
        CondizionamentoPeekBancoBlackjack condizionamento = CondizionamentoPeekBancoBlackjack.Nessuno) =>
        new(composizione, cartaScoperta, regole, condizionamento);

    private static void AssertProbabilitaCerta(
        DistribuzioneEsitiBancoBlackjack distribuzione,
        EsitoFinaleBancoBlackjack atteso)
    {
        foreach (EsitoFinaleBancoBlackjack esito in Enum.GetValues<EsitoFinaleBancoBlackjack>())
        {
            Assert.Equal(esito == atteso ? 1d : 0d, distribuzione[esito], precision: 12);
        }
    }

    private static IReadOnlyDictionary<EsitoFinaleBancoBlackjack, double> EnumeraSenzaMemoization(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack cartaScoperta,
        bool pescaSuSoft17)
    {
        var risultato = CreaMappaVuota();
        List<CategoriaCartaBlackjack> carte = Espandi(composizione);

        for (int indice = 0; indice < carte.Count; indice++)
        {
            CategoriaCartaBlackjack cartaCoperta = carte[indice];
            var residue = new List<CategoriaCartaBlackjack>(carte);
            residue.RemoveAt(indice);
            double probabilita = 1d / carte.Count;

            if (FormaBlackjack(cartaScoperta, cartaCoperta))
            {
                risultato[EsitoFinaleBancoBlackjack.BlackjackNaturale] += probabilita;
                continue;
            }

            EnumeraPescate(
                residue,
                (int)cartaScoperta + (int)cartaCoperta,
                cartaScoperta == CategoriaCartaBlackjack.Asso || cartaCoperta == CategoriaCartaBlackjack.Asso,
                pescaSuSoft17,
                probabilita,
                risultato);
        }

        return risultato;
    }

    private static void EnumeraPescate(
        List<CategoriaCartaBlackjack> residue,
        int totaleMinimo,
        bool contieneAsso,
        bool pescaSuSoft17,
        double probabilita,
        Dictionary<EsitoFinaleBancoBlackjack, double> risultato)
    {
        int totaleMigliore = contieneAsso && totaleMinimo <= 11
            ? totaleMinimo + 10
            : totaleMinimo;
        bool isSoft = contieneAsso && totaleMinimo <= 11;

        if (totaleMigliore > 21)
        {
            risultato[EsitoFinaleBancoBlackjack.Sballamento] += probabilita;
            return;
        }

        if (totaleMigliore >= 17 && !(totaleMigliore == 17 && isSoft && pescaSuSoft17))
        {
            risultato[TotaleToEsito(totaleMigliore)] += probabilita;
            return;
        }

        if (residue.Count == 0)
        {
            risultato[EsitoFinaleBancoBlackjack.SabotEsaurito] += probabilita;
            return;
        }

        for (int indice = 0; indice < residue.Count; indice++)
        {
            CategoriaCartaBlackjack carta = residue[indice];
            var successive = new List<CategoriaCartaBlackjack>(residue);
            successive.RemoveAt(indice);
            EnumeraPescate(
                successive,
                totaleMinimo + (int)carta,
                contieneAsso || carta == CategoriaCartaBlackjack.Asso,
                pescaSuSoft17,
                probabilita / residue.Count,
                risultato);
        }
    }

    private static EsitoFinaleBancoBlackjack SimulaBanco(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack cartaScoperta,
        bool pescaSuSoft17,
        Random random)
    {
        List<CategoriaCartaBlackjack> carte = Espandi(composizione);
        CategoriaCartaBlackjack cartaCoperta = PescaCasuale(carte, random);

        if (FormaBlackjack(cartaScoperta, cartaCoperta))
        {
            return EsitoFinaleBancoBlackjack.BlackjackNaturale;
        }

        int totaleMinimo = (int)cartaScoperta + (int)cartaCoperta;
        bool contieneAsso =
            cartaScoperta == CategoriaCartaBlackjack.Asso ||
            cartaCoperta == CategoriaCartaBlackjack.Asso;

        while (true)
        {
            int totaleMigliore = contieneAsso && totaleMinimo <= 11
                ? totaleMinimo + 10
                : totaleMinimo;
            bool isSoft = contieneAsso && totaleMinimo <= 11;

            if (totaleMigliore > 21)
            {
                return EsitoFinaleBancoBlackjack.Sballamento;
            }

            if (totaleMigliore >= 17 && !(totaleMigliore == 17 && isSoft && pescaSuSoft17))
            {
                return TotaleToEsito(totaleMigliore);
            }

            if (carte.Count == 0)
            {
                return EsitoFinaleBancoBlackjack.SabotEsaurito;
            }

            CategoriaCartaBlackjack pescata = PescaCasuale(carte, random);
            totaleMinimo += (int)pescata;
            contieneAsso |= pescata == CategoriaCartaBlackjack.Asso;
        }
    }

    private static List<CategoriaCartaBlackjack> Espandi(ComposizioneSabotBlackjack composizione)
    {
        var carte = new List<CategoriaCartaBlackjack>(composizione.TotaleCarte);
        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            for (int copia = 0; copia < composizione[categoria]; copia++)
            {
                carte.Add(categoria);
            }
        }

        return carte;
    }

    private static CategoriaCartaBlackjack PescaCasuale(
        List<CategoriaCartaBlackjack> carte,
        Random random)
    {
        int indice = random.Next(carte.Count);
        CategoriaCartaBlackjack carta = carte[indice];
        carte.RemoveAt(indice);
        return carta;
    }

    private static Dictionary<EsitoFinaleBancoBlackjack, double> CreaMappaVuota() =>
        Enum.GetValues<EsitoFinaleBancoBlackjack>()
            .ToDictionary(esito => esito, _ => 0d);

    private static bool FormaBlackjack(
        CategoriaCartaBlackjack prima,
        CategoriaCartaBlackjack seconda) =>
        (prima == CategoriaCartaBlackjack.Asso && seconda == CategoriaCartaBlackjack.Dieci) ||
        (prima == CategoriaCartaBlackjack.Dieci && seconda == CategoriaCartaBlackjack.Asso);

    private static EsitoFinaleBancoBlackjack TotaleToEsito(int totale) => totale switch
    {
        17 => EsitoFinaleBancoBlackjack.Diciassette,
        18 => EsitoFinaleBancoBlackjack.Diciotto,
        19 => EsitoFinaleBancoBlackjack.Diciannove,
        20 => EsitoFinaleBancoBlackjack.Venti,
        21 => EsitoFinaleBancoBlackjack.VentunoNonNaturale,
        _ => throw new InvalidOperationException($"Totale finale inatteso: {totale}.")
    };

    private static Carta C(Rango rango, Seme seme) => new(rango, seme);
}
