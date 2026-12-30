using BlackjackSimulator.Coaching.Ev;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Play;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class AdapterEvOsservabileBlackjackTests
{
    [Fact]
    public void RegistroCarteVisibili_SnapshotEResetSonoDeterministici()
    {
        var registro = new RegistroCarteVisibiliBlackjack();
        Carta prima = CartaDi(Rango.Due, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Re, Seme.Picche);

        registro.CartaDiventataVisibile(prima);
        IReadOnlyList<Carta> snapshot = registro.CreaSnapshot();
        registro.CartaDiventataVisibile(seconda);

        Assert.Single(snapshot);
        Assert.Equal(2, registro.Conteggio);
        registro.Reset();
        Assert.Equal(0, registro.Conteggio);
        Assert.Single(snapshot);
    }

    [Fact]
    public void RegistroCarteVisibili_RifiutaJolly()
    {
        var registro = new RegistroCarteVisibiliBlackjack();
        Assert.Throws<ArgumentException>(() => registro.CartaDiventataVisibile(Carta.CreaJolly()));
    }

    [Fact]
    public void OsservatoreComposito_PropagaLaCartaATuttiGliOsservatori()
    {
        var registro = new RegistroCarteVisibiliBlackjack();
        var contatore = new ContatoreHiLo();
        var composito = new OsservatoreCarteCompositoBlackjack(registro, contatore);

        composito.CartaDiventataVisibile(CartaDi(Rango.Cinque, Seme.Cuori));

        Assert.Equal(1, registro.Conteggio);
        Assert.Equal(1, contatore.RunningCount);
    }

    [Fact]
    public void OsservatoreComposito_RichiedeAlmenoUnOsservatore()
    {
        Assert.Throws<ArgumentException>(() => new OsservatoreCarteCompositoBlackjack());
    }

    [Fact]
    public void ConfigurazioneAdapter_RifiutaBudgetNonPositivo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConfigurazioneAdapterEvOsservabileBlackjack(0));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(9)]
    public void RichiestaDecisione_RifiutaNumeroMazziFuoriLimite(int numeroMazzi)
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            CartaDi(Rango.Dieci, Seme.Cuori),
            CartaDi(Rango.Due, Seme.Quadri),
            CartaDi(Rango.Sei, Seme.Fiori),
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaConsiglioEvOsservabileBlackjack(
            numeroMazzi,
            contesto.CarteGiocatore.Append(contesto.CartaScopertaBanco),
            48,
            contesto,
            RegoleRoundBlackjack.StandardS17(),
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(),
            false));
    }

    [Fact]
    public void RichiestaDecisione_RifiutaRegolaBancoDiversaDalContesto()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            CartaDi(Rango.Dieci, Seme.Cuori),
            CartaDi(Rango.Due, Seme.Quadri),
            CartaDi(Rango.Sei, Seme.Fiori),
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        Assert.Throws<ArgumentException>(() => new RichiestaConsiglioEvOsservabileBlackjack(
            1,
            contesto.CarteGiocatore.Append(contesto.CartaScopertaBanco),
            48,
            contesto,
            RegoleRoundBlackjack.StandardH17(),
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(),
            false));
    }

    [Fact]
    public void Adapter_RicostruisceLaComposizioneSenzaLeggereLaCartaCoperta()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Due, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche),
            CartaDi(Rango.Re, Seme.Picche),
            CartaDi(Rango.Dieci, Seme.Fiori)
        ];
        IReadOnlyList<Carta> visibili = CreaVisibiliEscludendo(ignote);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);
        RichiestaConsiglioEvOsservabileBlackjack richiesta = CreaRichiesta(
            visibili,
            ignote.Length - 1,
            contesto,
            RegoleRoundBlackjack.StandardS17());

        RisultatoConsiglioEvOsservabileBlackjack risultato =
            new AdapterValoreAttesoOsservabileBlackjack().ValutaDecisione(richiesta);

        Assert.True(risultato.EvDisponibile);
        Assert.NotNull(risultato.Input);
        Assert.Equal(ignote.Length, risultato.Input!.CarteIgnoteInclusaHoleCard);
        Assert.Equal(ignote.Length - 1, risultato.Input.CarteRimanentiNelSabot);
        Assert.Equal(ComposizioneSabotBlackjack.DaCarte(ignote).CarteValoreDieci,
            risultato.Input.ComposizioneResidua.CarteValoreDieci);
    }

    [Fact]
    public void Adapter_CoincideConM12_2SulMedesimoInputOsservabile()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Due, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche),
            CartaDi(Rango.Re, Seme.Picche),
            CartaDi(Rango.Dieci, Seme.Fiori)
        ];
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);
        IReadOnlyList<Carta> visibili = CreaVisibiliEscludendo(ignote);

        RisultatoConsiglioEvOsservabileBlackjack adapter = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(visibili, ignote.Length - 1, contesto, RegoleRoundBlackjack.StandardS17()));
        RisultatoCalcoloValoreAttesoBlackjack diretto = new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
            new RichiestaValoreAttesoGiocatoreBlackjack(
                ComposizioneSabotBlackjack.DaCarte(ignote),
                new ManoProbabilitaBlackjack([CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Due]),
                CategoriaCartaBlackjack.Sei,
                RegoleBancoBlackjack.StaSuSoft17(),
                raddoppioConsentito: true));

        Assert.Equal(diretto.EvStand, adapter.ValoriAttesi[AzioneGiocatoreBlackjack.Stand], 12);
        Assert.Equal(diretto.EvHit!.Value, adapter.ValoriAttesi[AzioneGiocatoreBlackjack.Hit], 12);
        Assert.Equal(diretto.EvDoubleDown!.Value, adapter.ValoriAttesi[AzioneGiocatoreBlackjack.DoubleDown], 12);
        Assert.Equal(diretto.AzioneMigliore, adapter.AzioneConsigliata);
    }

    [Fact]
    public void Adapter_FiltraLeAzioniNonConsentite()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Sette, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche)
        ];
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(
                CreaVisibiliEscludendo(ignote),
                ignote.Length - 1,
                contesto,
                RegoleRoundBlackjack.StandardS17()));

        Assert.True(risultato.EvDisponibile);
        Assert.Single(risultato.ValoriAttesi);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, risultato.AzioneConsigliata);
    }

    [Fact]
    public void Adapter_UsaH17QuandoConfigurato()
    {
        Carta prima = CartaDi(Rango.Sei, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Cinque, Seme.Quadri);
        Carta banco = CartaDi(Rango.Asso, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Due, Seme.Picche),
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche),
            CartaDi(Rango.Re, Seme.Picche),
            CartaDi(Rango.Dieci, Seme.Cuori)
        ];
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            true,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.DoubleDown);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(
                CreaVisibiliEscludendo(ignote),
                ignote.Length - 1,
                contesto,
                RegoleRoundBlackjack.StandardH17(),
                peekNegativo: true));

        Assert.True(risultato.EvDisponibile);
        Assert.True(risultato.Input!.BancoPescaSuSoft17);
        Assert.True(risultato.Input.PeekNegativoConfermato);
    }

    [Fact]
    public void Adapter_ControDieciRichiedePeekNegativoConfermato()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Sei, Seme.Quadri);
        Carta banco = CartaDi(Rango.Re, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta([prima, seconda, banco], 48, contesto, RegoleRoundBlackjack.StandardS17()));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.PeekNegativoNonConfermato, risultato.MotivoFallback);
        Assert.Equal(OrigineConsiglioEvBlackjack.StrategiaM10Fallback, risultato.Origine);
    }

    [Fact]
    public void Adapter_RifiutaPeekSuCartaCheNonLoRichiede()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Sei, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(
                [prima, seconda, banco],
                48,
                contesto,
                RegoleRoundBlackjack.StandardS17(),
                peekNegativo: true));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente, risultato.MotivoFallback);
    }

    [Fact]
    public void Adapter_UsaFallbackSeIlConteggioVisibileNonCoincideConIlSabot()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Sei, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta([prima, seconda, banco], 47, contesto, RegoleRoundBlackjack.StandardS17()));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente, risultato.MotivoFallback);
        Assert.Contains(risultato.AzioneConsigliata, contesto.AzioniConsentite);
    }

    [Fact]
    public void Adapter_UsaFallbackSeMancaUnaCartaAttualmenteVisibile()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Sei, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta sostituta = CartaDi(Rango.Tre, Seme.Picche);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta([prima, sostituta, banco], 48, contesto, RegoleRoundBlackjack.StandardS17()));

        Assert.False(risultato.EvDisponibile);
        Assert.Contains("attualmente visibili", risultato.Dettaglio, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Adapter_BudgetSuperatoProduceFallbackM10()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Due, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);
        RichiestaConsiglioEvOsservabileBlackjack richiesta = CreaRichiesta(
            [prima, seconda, banco],
            48,
            contesto,
            RegoleRoundBlackjack.StandardS17());

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(richiesta, new ConfigurazioneAdapterEvOsservabileBlackjack(1));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.BudgetSuperato, risultato.MotivoFallback);
        Assert.Equal(risultato.AzioneStrategiaM10, risultato.AzioneConsigliata);
    }

    [Fact]
    public void Adapter_CancellazioneProduceFallbackM10()
    {
        Carta prima = CartaDi(Rango.Dieci, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Due, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(
                CreaRichiesta([prima, seconda, banco], 48, contesto, RegoleRoundBlackjack.StandardS17()),
                new ConfigurazioneAdapterEvOsservabileBlackjack(1000, sorgente.Token));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.CalcoloAnnullato, risultato.MotivoFallback);
    }

    [Fact]
    public void Adapter_SplitInizialeCoincideConM12_3()
    {
        Carta prima = CartaDi(Rango.Otto, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Otto, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche),
            CartaDi(Rango.Re, Seme.Picche),
            CartaDi(Rango.Dieci, Seme.Cuori)
        ];
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            raddoppioDopoSplitConsentito: true,
            numeroMassimoManiDopoSplit: 4);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Split);

        RisultatoConsiglioEvOsservabileBlackjack adapter = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(CreaVisibiliEscludendo(ignote), ignote.Length - 1, contesto, regole));
        RisultatoCalcoloValoreAttesoSplitBlackjack diretto = new CalcolatoreValoreAttesoSplitBlackjack().Calcola(
            new RichiestaValoreAttesoSplitBlackjack(
                ComposizioneSabotBlackjack.DaCarte(ignote),
                CategoriaCartaBlackjack.Otto,
                CategoriaCartaBlackjack.Sei,
                RegoleBancoBlackjack.StaSuSoft17(),
                doubleAfterSplitConsentito: true,
                massimoMani: 4));

        Assert.True(adapter.EvDisponibile);
        Assert.Equal(diretto.ValoreAttesoSplit, adapter.ValoriAttesi[AzioneGiocatoreBlackjack.Split], 12);
    }

    [Fact]
    public void Adapter_SplitValoreDieciConResplitUsaLaStima()
    {
        Carta prima = CartaDi(Rango.Re, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Re, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Split);
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            numeroMassimoManiDopoSplit: 4);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta([prima, seconda, banco], 48, contesto, regole));

        Assert.True(risultato.EvDisponibile);
        Assert.Equal(OrigineConsiglioEvBlackjack.MotoreConSplitApprossimato, risultato.Origine);
        Assert.Contains(AzioneGiocatoreBlackjack.Split, risultato.ValoriAttesi.Keys);
    }

    [Fact]
    public void Adapter_SplitConBankrollNonSufficientePerTutteLeOpzioniUsaFallback()
    {
        Carta prima = CartaDi(Rango.Otto, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Otto, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            prima,
            seconda,
            banco,
            false,
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Split) with { SaldoDisponibile = 15m };
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            raddoppioDopoSplitConsentito: true,
            numeroMassimoManiDopoSplit: 4);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta([prima, seconda, banco], 48, contesto, regole));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.SplitNonSupportatoNelContesto, risultato.MotivoFallback);
    }

    [Fact]
    public void Adapter_SplitLegaleInContestoMultiManoUsaLaStima()
    {
        Carta coppiaUno = CartaDi(Rango.Otto, Seme.Cuori);
        Carta coppiaDue = CartaDi(Rango.Otto, Seme.Quadri);
        Carta altraUno = CartaDi(Rango.Dieci, Seme.Picche);
        Carta altraDue = CartaDi(Rango.Due, Seme.Cuori);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoMultiMano(
            coppiaUno,
            coppiaDue,
            altraUno,
            altraDue,
            banco);
        IReadOnlyList<Carta> visibili = [coppiaUno, coppiaDue, altraUno, altraDue, banco];

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(visibili, 46, contesto, RegoleRoundBlackjack.StandardS17()));

        Assert.True(risultato.EvDisponibile);
        Assert.Equal(OrigineConsiglioEvBlackjack.MotoreConSplitApprossimato, risultato.Origine);
        Assert.Contains(AzioneGiocatoreBlackjack.Split, risultato.ValoriAttesi.Keys);
    }

    [Fact]
    public void Adapter_ManoDerivataDaSplitNonETrattataComeBlackjackNaturale()
    {
        Carta asso = CartaDi(Rango.Asso, Seme.Cuori);
        Carta dieci = CartaDi(Rango.Dieci, Seme.Quadri);
        Carta banco = CartaDi(Rango.Sei, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Fante, Seme.Picche),
            CartaDi(Rango.Donna, Seme.Picche)
        ];
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoSingolo(
            asso,
            dieci,
            banco,
            false,
            true,
            AzioneGiocatoreBlackjack.Stand);

        RisultatoConsiglioEvOsservabileBlackjack risultato = new AdapterValoreAttesoOsservabileBlackjack()
            .ValutaDecisione(CreaRichiesta(
                CreaVisibiliEscludendo(ignote),
                ignote.Length - 1,
                contesto,
                RegoleRoundBlackjack.StandardS17()));

        RisultatoCalcoloValoreAttesoBlackjack diretto = new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
            new RichiestaValoreAttesoGiocatoreBlackjack(
                ComposizioneSabotBlackjack.DaCarte(ignote),
                new ManoProbabilitaBlackjack(
                    [CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci],
                    idoneaAlBlackjackNaturale: false),
                CategoriaCartaBlackjack.Sei,
                RegoleBancoBlackjack.StaSuSoft17(),
                raddoppioConsentito: false));

        RisultatoCalcoloValoreAttesoBlackjack naturale = new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
            new RichiestaValoreAttesoGiocatoreBlackjack(
                ComposizioneSabotBlackjack.DaCarte(ignote),
                new ManoProbabilitaBlackjack(
                    [CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci],
                    idoneaAlBlackjackNaturale: true),
                CategoriaCartaBlackjack.Sei,
                RegoleBancoBlackjack.StaSuSoft17(),
                raddoppioConsentito: false));

        Assert.True(risultato.EvDisponibile);
        Assert.Equal(diretto.EvStand, risultato.ValoriAttesi[AzioneGiocatoreBlackjack.Stand], 12);
        Assert.Equal(1d, risultato.ValoriAttesi[AzioneGiocatoreBlackjack.Stand], 12);
        Assert.True(naturale.EvStand > risultato.ValoriAttesi[AzioneGiocatoreBlackjack.Stand]);
    }

    [Fact]
    public void AssicurazioneEsatta_ConsigliaQuandoLaDensitaDiDieciSuperaUnTerzo()
    {
        Carta prima = CartaDi(Rango.Sei, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Cinque, Seme.Quadri);
        Carta banco = CartaDi(Rango.Asso, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Re, Seme.Cuori),
            CartaDi(Rango.Due, Seme.Quadri)
        ];
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [prima, seconda],
            banco,
            10m,
            5m,
            90m);
        var richiesta = new RichiestaAssicurazioneEvOsservabileBlackjack(
            1,
            CreaVisibiliEscludendo(ignote),
            ignote.Length - 1,
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio());

        RisultatoAssicurazioneEvOsservabileBlackjack risultato =
            new AdapterValoreAttesoOsservabileBlackjack().ValutaAssicurazione(richiesta);

        Assert.True(risultato.EvDisponibile);
        Assert.True(risultato.AssicurazioneConsigliata);
        Assert.Equal(2d / 3d, risultato.RisultatoEsatto!.ProbabilitaBlackjackBanco, 12);
        Assert.False(risultato.AssicurazioneConsigliataM10);
    }

    [Fact]
    public void AssicurazioneEsatta_NonConsigliaAlPuntoDiPareggio()
    {
        Carta prima = CartaDi(Rango.Sei, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Cinque, Seme.Quadri);
        Carta banco = CartaDi(Rango.Asso, Seme.Fiori);
        Carta[] ignote =
        [
            CartaDi(Rango.Dieci, Seme.Picche),
            CartaDi(Rango.Due, Seme.Quadri),
            CartaDi(Rango.Tre, Seme.Cuori)
        ];
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [prima, seconda],
            banco,
            10m,
            5m,
            90m);

        RisultatoAssicurazioneEvOsservabileBlackjack risultato =
            new AdapterValoreAttesoOsservabileBlackjack().ValutaAssicurazione(
                new RichiestaAssicurazioneEvOsservabileBlackjack(
                    1,
                    CreaVisibiliEscludendo(ignote),
                    ignote.Length - 1,
                    contesto,
                    ProfiloAssistenteBlackjack.StrategiaBase,
                    StatoConteggio()));

        Assert.True(risultato.EvDisponibile);
        Assert.False(risultato.AssicurazioneConsigliata);
        Assert.InRange(
            Math.Abs(risultato.RisultatoEsatto!.ValoreAttesoPerUnitaAssicurazione),
            0d,
            CalcolatoreValoreAttesoGiocatoreBlackjack.TolleranzaConfronto);
    }

    [Fact]
    public void Assicurazione_UsaFallbackSeIlRegistroNonECoerente()
    {
        Carta prima = CartaDi(Rango.Sei, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Cinque, Seme.Quadri);
        Carta banco = CartaDi(Rango.Asso, Seme.Fiori);
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [prima, seconda],
            banco,
            10m,
            5m,
            90m);

        RisultatoAssicurazioneEvOsservabileBlackjack risultato =
            new AdapterValoreAttesoOsservabileBlackjack().ValutaAssicurazione(
                new RichiestaAssicurazioneEvOsservabileBlackjack(
                    1,
                    [prima, seconda, banco],
                    47,
                    contesto,
                    ProfiloAssistenteBlackjack.StrategiaBase,
                    StatoConteggio()));

        Assert.False(risultato.EvDisponibile);
        Assert.Equal(MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente, risultato.MotivoFallback);
        Assert.Equal(risultato.AssicurazioneConsigliataM10, risultato.AssicurazioneConsigliata);
    }

    [Fact]
    public void RichiestaAssicurazione_RifiutaCartaScopertaDiversaDaAsso()
    {
        Carta prima = CartaDi(Rango.Sei, Seme.Cuori);
        Carta seconda = CartaDi(Rango.Cinque, Seme.Quadri);
        Carta banco = CartaDi(Rango.Dieci, Seme.Fiori);
        var contesto = new ContestoAssicurazioneInterattivaBlackjack(
            1,
            [prima, seconda],
            banco,
            10m,
            5m,
            90m);

        Assert.Throws<ArgumentException>(() => new RichiestaAssicurazioneEvOsservabileBlackjack(
            1,
            [prima, seconda, banco],
            48,
            contesto,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio()));
    }

    [Fact]
    public void RisultatoAdapter_EsponeVersioneContrattoStabile()
    {
        Assert.Equal(
            "blackjack-observable-ev-adapter-v1",
            RisultatoConsiglioEvOsservabileBlackjack.VersioneContrattoCorrente);
    }

    private static RichiestaConsiglioEvOsservabileBlackjack CreaRichiesta(
        IReadOnlyList<Carta> visibili,
        int carteRimanenti,
        ContestoTurnoInterattivoBlackjack contesto,
        RegoleRoundBlackjack regole,
        bool peekNegativo = false) =>
        new(
            1,
            visibili,
            carteRimanenti,
            contesto,
            regole,
            ProfiloAssistenteBlackjack.StrategiaBase,
            StatoConteggio(),
            peekNegativo);

    private static ContestoTurnoInterattivoBlackjack CreaContestoSingolo(
        Carta prima,
        Carta seconda,
        Carta banco,
        bool h17,
        params AzioneGiocatoreBlackjack[] azioni) =>
        CreaContestoSingolo(prima, seconda, banco, h17, false, azioni);

    private static ContestoTurnoInterattivoBlackjack CreaContestoSingolo(
        Carta prima,
        Carta seconda,
        Carta banco,
        bool h17,
        bool derivataDaSplit,
        params AzioneGiocatoreBlackjack[] azioni)
    {
        var mano = new ManoBlackjack(idoneaAlBlackjackNaturale: !derivataDaSplit);
        mano.Aggiungi(prima);
        mano.Aggiungi(seconda);
        var riepilogo = new RiepilogoManoInCorsoBlackjack(
            0,
            [prima, seconda],
            mano.TotaleMigliore,
            mano.IsSoft,
            10m,
            true,
            derivataDaSplit);
        return new ContestoTurnoInterattivoBlackjack(
            1,
            0,
            1,
            [prima, seconda],
            mano.TotaleMigliore,
            mano.IsSoft,
            banco,
            azioni,
            10m,
            90m,
            [riepilogo],
            h17);
    }

    private static ContestoTurnoInterattivoBlackjack CreaContestoMultiMano(
        Carta coppiaUno,
        Carta coppiaDue,
        Carta altraUno,
        Carta altraDue,
        Carta banco)
    {
        var manoAttiva = new ManoBlackjack(idoneaAlBlackjackNaturale: false);
        manoAttiva.Aggiungi(coppiaUno);
        manoAttiva.Aggiungi(coppiaDue);
        var altra = new ManoBlackjack(idoneaAlBlackjackNaturale: false);
        altra.Aggiungi(altraUno);
        altra.Aggiungi(altraDue);
        return new ContestoTurnoInterattivoBlackjack(
            1,
            0,
            2,
            [coppiaUno, coppiaDue],
            manoAttiva.TotaleMigliore,
            manoAttiva.IsSoft,
            banco,
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Split],
            10m,
            80m,
            [
                new RiepilogoManoInCorsoBlackjack(0, [coppiaUno, coppiaDue], manoAttiva.TotaleMigliore, manoAttiva.IsSoft, 10m, true, true),
                new RiepilogoManoInCorsoBlackjack(1, [altraUno, altraDue], altra.TotaleMigliore, altra.IsSoft, 10m, false, true)
            ]);
    }

    private static IReadOnlyList<Carta> CreaVisibiliEscludendo(IEnumerable<Carta> ignote)
    {
        var mazzo = new List<Carta>();
        foreach (Seme seme in Enum.GetValues<Seme>())
        {
            foreach (Rango rango in Enum.GetValues<Rango>().Where(rango => rango != Rango.Jolly))
            {
                mazzo.Add(new Carta(rango, seme));
            }
        }

        foreach (Carta ignota in ignote)
        {
            Assert.True(mazzo.Remove(ignota), $"Carta ignota non disponibile nel mazzo: {ignota}");
        }

        return Array.AsReadOnly(mazzo.ToArray());
    }

    private static Carta CartaDi(Rango rango, Seme seme) => new(rango, seme);

    private static StatoConteggioHiLo StatoConteggio(int trueCount = 0) =>
        new(
            trueCount,
            trueCount,
            trueCount,
            3,
            48,
            52,
            48d / 52d,
            4d / 52d);
}
