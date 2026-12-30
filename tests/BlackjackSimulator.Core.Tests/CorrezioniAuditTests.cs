using BlackjackSimulator.Coaching.Ev;
using BlackjackSimulator.ConsoleApp;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;
using BlackjackSimulator.Play;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;
using BlackjackSimulator.Reporting;
using Terminal.Gui;

namespace BlackjackSimulator.Core.Tests;

/// <summary>Regressioni dei difetti registrati in docs/AUDIT.md.</summary>
public sealed class CorrezioniAuditTests
{
    private const AzioneGiocatoreBlackjack Hit = AzioneGiocatoreBlackjack.Hit;
    private const AzioneGiocatoreBlackjack Stand = AzioneGiocatoreBlackjack.Stand;
    private const AzioneGiocatoreBlackjack Raddoppio = AzioneGiocatoreBlackjack.DoubleDown;
    private const AzioneGiocatoreBlackjack Dividi = AzioneGiocatoreBlackjack.Split;
    private const AzioneGiocatoreBlackjack Resa = AzioneGiocatoreBlackjack.Surrender;

    [Theory]
    [InlineData(Key.Esc)]
    [InlineData(Key.Q | Key.CtrlMask)]
    public void A1_TavoloTui_UscitaDuranteLaMano_NonInterrompeLaSessione(Key tasto)
    {
        Application.Init(new FakeDriver());
        try
        {
            bool ancoraAperto = false;
            Application.MainLoop.AddTimeout(TimeSpan.FromMilliseconds(20), _ =>
            {
                Toplevel dialogo = Application.Current;
                dialogo.ProcessKey(new KeyEvent(tasto, new KeyModifiers()));
                ancoraAperto = dialogo.Running;
                Button stai = Pulsanti(dialogo).Single(pulsante =>
                    pulsante.Text.ToString() == CatalogoAzioniTavoloTuiBlackjack.Tutte
                        .Single(voce => voce.Azione == Stand).Etichetta);
                stai.OnClicked();
                return false;
            });

            SceltaAzioneInterattivaBlackjack scelta = new InterfacciaPartitaTerminalGuiBlackjack()
                .RichiediAzione(
                    Turno(C(Rango.Dieci), C(Rango.Sei), C(Rango.Sette), h17: false, Hit, Stand),
                    new ContestoAssistenteDecisioneBlackjack(
                        ModalitaAssistenteBlackjack.Disattivato,
                        ProfiloAssistenteBlackjack.StrategiaBase,
                        null));

            Assert.True(ancoraAperto);
            Assert.Equal(Stand, scelta.Azione);
        }
        finally
        {
            Application.Shutdown();
        }
    }

    [Theory]
    [InlineData(Rango.Otto, 90, MotivoFallbackSupportoEvBlackjack.BudgetSuperato)]
    [InlineData(Rango.Re, 15, MotivoFallbackSupportoEvBlackjack.SplitNonSupportatoNelContesto)]
    public void A2_SplitNonCalcolabile_ConservaGliEvDelleAltreAzioni(
        Rango coppia, int saldo, MotivoFallbackSupportoEvBlackjack motivo)
    {
        Carta[] visibili = [C(coppia), new Carta(coppia, Seme.Fiori), C(Rango.Sei)];
        ContestoTurnoInterattivoBlackjack turno =
            Turno(visibili[0], visibili[1], visibili[2], h17: false, Hit, Stand, Raddoppio, Dividi)
            with { SaldoDisponibile = saldo };
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            raddoppioDopoSplitConsentito: true,
            numeroMassimoManiDopoSplit: 4);
        RisultatoCalcoloValoreAttesoBlackjack diretto = new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
            new RichiestaValoreAttesoGiocatoreBlackjack(
                Residua(visibili),
                new ManoProbabilitaBlackjack(visibili.Take(2)
                    .Select(carta => CategoriaCartaBlackjackExtensions.DaRango(carta.Rango))),
                CategoriaCartaBlackjack.Sei,
                RegoleBancoBlackjack.StaSuSoft17()));

        // Budget sufficiente per Hit/Stand/Double ma non per lo Split.
        SupportoEvDecisioneBlackjack supporto = new ProviderSupportoEvOsservabileBlackjack(
            configurazione: new ConfigurazioneAdapterEvOsservabileBlackjack(100_000))
            .ValutaDecisione(new RichiestaSupportoEvDecisioneBlackjack(
                1, visibili, 48, turno, regole,
                ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0), false));

        Assert.False(supporto.EvDisponibile);
        Assert.True(supporto.HaEvParziali);
        Assert.Equal(motivo, supporto.MotivoFallback);
        Assert.Equal(supporto.AzioneStrategiaM10, supporto.AzioneConsigliata);
        Assert.Equal(new[] { Hit, Stand, Raddoppio }.Order(), supporto.ValoriAttesi.Keys.Order());
        Assert.All(supporto.ValoriAttesi, voce => Assert.Equal(diretto.ValoriAttesi[voce.Key], voce.Value, 12));
        Assert.Null(supporto.PerditaEv(Hit));

        string pannello = PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(
            new MotoreAssistenteBlackjack().CreaSuggerimento(
                turno, ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0)) with { SupportoEv = supporto });
        Assert.Contains("elenco incompleto", pannello);
        Assert.Contains(CatalogoAzioniTavoloTuiBlackjack.Descrivi(Hit), pannello);
    }

    [Theory]
    [InlineData(6, Rango.Otto)]
    [InlineData(8, Rango.Due)]
    [InlineData(6, Rango.Re)]
    public void A2_SplitApprossimato_CompletaGliEvEdEEtichettato(int mazzi, Rango coppia)
    {
        Carta[] visibili = [C(coppia), new Carta(coppia, Seme.Fiori), C(Rango.Due)];
        ContestoTurnoInterattivoBlackjack turno =
            Turno(visibili[0], visibili[1], visibili[2], h17: false, Hit, Stand, Raddoppio, Dividi);
        SupportoEvDecisioneBlackjack supporto = new ProviderSupportoEvOsservabileBlackjack()
            .ValutaDecisione(new RichiestaSupportoEvDecisioneBlackjack(
                mazzi, visibili, (mazzi * 52) - 4, turno, RegoleRoundBlackjack.StandardS17(),
                ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0), false));

        Assert.True(supporto.EvDisponibile, supporto.Dettaglio);
        Assert.Equal(OrigineSupportoEvBlackjack.MotoreConSplitApprossimato, supporto.Origine);
        Assert.True(supporto.EvApprossimato(Dividi));
        Assert.False(supporto.EvApprossimato(Stand));
        Assert.Equal(4, supporto.ValoriAttesi.Count);
        Assert.Equal(coppia == Rango.Re ? Stand : Dividi, supporto.AzioneConsigliata);

        string pannello = PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(
            new MotoreAssistenteBlackjack().CreaSuggerimento(
                turno, ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0)) with { SupportoEv = supporto });
        Assert.Single(pannello.Split('\n'), riga => riga.Contains("(approssimato)"));
    }

    [Theory]
    [InlineData(6, Rango.Due)]
    [InlineData(8, Rango.Due)]
    [InlineData(6, Rango.Sei)]
    public void A2_BudgetPredefinito_CopreLeManiSoftBasse(int mazzi, Rango seconda)
    {
        Carta[] visibili = [C(Rango.Asso), C(seconda), C(Rango.Due)];
        int residue = (mazzi * 52) - 4;

        SupportoEvDecisioneBlackjack supporto = new ProviderSupportoEvOsservabileBlackjack()
            .ValutaDecisione(new RichiestaSupportoEvDecisioneBlackjack(
                mazzi, visibili, residue,
                Turno(visibili[0], visibili[1], visibili[2], h17: false, Hit, Stand, Raddoppio),
                RegoleRoundBlackjack.StandardS17(),
                ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0), false));

        Assert.True(supporto.EvDisponibile, supporto.Dettaglio);
        Assert.Equal(3, supporto.ValoriAttesi.Count);
    }

    [Theory]
    [InlineData(6, 1)]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    [InlineData(6, 7)]
    public void A5_PenetrazioneEffettiva_RispettaIlTaglio(int mazzi, int giocatori)
    {
        const double Configurata = 0.75;
        var osservatore = new SpiaPenetrazione();
        ConfigurazioneSabot sabot = ConfigurazioneSabot.BlackjackStandard(mazzi, Configurata);
        double? effettiva;
        int anticipati;
        int rimescolamenti;
        if (giocatori == 1)
        {
            RisultatoSessioneBlackjack risultato = new RunnerSessioneBlackjack().Esegui(
                new ConfigurazioneSessioneBlackjack(2000, 7, sabot, RegoleRoundBlackjack.StandardS17()),
                new StrategiaBaseBlackjack(), new StrategiaPuntataFissaBlackjack(1m), osservatore);
            (effettiva, anticipati, rimescolamenti) =
                (risultato.PenetrazioneEffettivaMedia, risultato.MescolamentiAnticipati, risultato.NumeroRimescolamenti);
        }
        else
        {
            RisultatoSessioneCasinoBlackjack risultato = new RunnerSessioneCasinoBlackjack().Esegui(
                new ConfigurazioneSessioneCasinoBlackjack(
                    2000, 7, sabot, RegoleCasinoBlackjack.DidatticheStandard(RegoleRoundBlackjack.StandardS17()),
                    Enumerable.Range(1, giocatori).Select(numero => new ConfigurazioneGiocatoreCasinoBlackjack(
                        $"G{numero}", new StrategiaBaseBlackjack(), new StrategiaPuntataFissaBlackjack(1m),
                        new StrategiaAssicurazioneMaiBlackjack(), 0m, 0m))),
                osservatore);
            (effettiva, anticipati, rimescolamenti) =
                (risultato.PenetrazioneEffettivaMedia, risultato.MescolamentiAnticipati, risultato.NumeroRimescolamenti);
        }

        // Ricostruzione indipendente: le carte residue risalgono solo dopo un rimescolamento.
        Assert.Equal(osservatore.Rimescolamenti, rimescolamenti);
        Assert.Equal(osservatore.Media(mazzi * 52), effettiva!.Value, 10);
        Assert.Equal(0, anticipati);
        Assert.InRange(effettiva.Value, Configurata, Configurata + 0.08);
    }

    [Fact]
    public void A5_SabotFinito_RimescolaSoloGliScarti()
    {
        var sabot = new Sabot(ConfigurazioneSabot.BlackjackStandard(1, 0.75));
        var contatore = new ContatoreHiLo();
        sabot.AlRimescolamentoScarti += contatore.DimenticaScarti;
        sabot.Mescola(new Random(3));
        Carta Pesca()
        {
            Carta carta = sabot.Pesca();
            contatore.CartaDiventataVisibile(carta);
            return carta;
        }

        Carta[] scarti = Enumerable.Range(0, 40).Select(_ => Pesca()).ToArray();
        sabot.IniziaRound();
        contatore.IniziaRound();
        Carta[] inGioco = Enumerable.Range(0, 12).Select(_ => Pesca()).ToArray();
        Assert.False(sabot.ScartiRimescolati);

        Carta prima = Pesca();
        Assert.True(sabot.ScartiRimescolati);
        Assert.True(sabot.CartaDiTaglioRaggiunta);
        Assert.Equal(1d, sabot.PenetrazioneRaggiunta);
        Assert.Equal(39, sabot.CarteRimanenti);
        Assert.Equal(13, contatore.CarteVisibiliConteggiate);
        Assert.Equal(inGioco.Append(prima).Sum(carta => ContatoreHiLo.ValoreHiLo(carta.Rango)), contatore.RunningCount);

        Carta[] rimesse = [prima, .. sabot.Pesca(39)];
        Assert.Equal(scarti.OrderBy(carta => (carta.Seme, carta.Rango)), rimesse.OrderBy(carta => (carta.Seme, carta.Rango)));
        Assert.Throws<InvalidOperationException>(() => sabot.Pesca());

        sabot.Mescola(new Random(4));
        Assert.False(sabot.ScartiRimescolati);
        Assert.Equal(52, sabot.CarteRimanenti);
    }

    [Fact]
    public void A5_SimulazioneConSabotFinito_MantieneCoerenteIlConteggio()
    {
        var spia = new StrategiaSpia();
        RisultatoSessioneCasinoBlackjack risultato = new RunnerSessioneCasinoBlackjack().Esegui(
            new ConfigurazioneSessioneCasinoBlackjack(
                2000, 7, ConfigurazioneSabot.BlackjackStandard(1, 0.75),
                RegoleCasinoBlackjack.DidatticheStandard(RegoleRoundBlackjack.StandardS17()),
                Enumerable.Range(1, 7).Select(numero => new ConfigurazioneGiocatoreCasinoBlackjack(
                    $"G{numero}", spia, new StrategiaPuntataFissaBlackjack(1m),
                    new StrategiaAssicurazioneMaiBlackjack(), 0m, 0m))));

        Assert.True(risultato.RimescolamentiScarti > 0);
        // Ogni carta e nel sabot, vista oppure e quella coperta del banco.
        Assert.Equal([1], spia.CarteNonViste);
        Assert.Contains("a meta round", PresentatoreDashboardTuiBlackjack.DescriviPenetrazione(
            risultato.PenetrazioneEffettivaMedia, risultato.MescolamentiAnticipati, risultato.RimescolamentiScarti));
    }

    [Fact]
    public void A5_PartitaInterattivaConSabotFinito_AvvisaEAggiornaLeCarteViste()
    {
        var interfaccia = new InterfacciaSpia();
        var provider = new ProviderSpia();
        TrascrizioneSessioneBlackjack sessione = new SessioneInterattivaBlackjack().Esegui(
            new ConfigurazionePartitaInterattivaBlackjack(
                "Test", 9, ConfigurazioneSabot.BlackjackStandard(1, 1d),
                new RegoleCasinoBlackjack(RegoleRoundBlackjack.StandardS17(), assicurazioneConsentita: true),
                100_000m, 10m, 300,
                new ConfigurazioneAssistenteBlackjack(
                    ModalitaAssistenteBlackjack.Assistito, ProfiloAssistenteBlackjack.ValoreAttesoEsatto)),
            interfaccia,
            provider);

        Assert.Equal(300, sessione.Round.Count);
        Assert.Equal(interfaccia.RimescolamentiScarti, sessione.Round.Count(round => round.ScartiRimescolati));
        Assert.True(interfaccia.RimescolamentiScarti > 0);
        Assert.Equal([1], provider.CarteNonViste);
    }

    [Fact]
    public void A5_SenzaRimescolamenti_LaPenetrazioneNonEDisponibile()
    {
        RisultatoSessioneBlackjack risultato = new RunnerSessioneBlackjack().Esegui(
            new ConfigurazioneSessioneBlackjack(
                1, 7, ConfigurazioneSabot.BlackjackStandard(6, 0.75), RegoleRoundBlackjack.StandardS17()),
            new StrategiaBaseBlackjack(), new StrategiaPuntataFissaBlackjack(1m));

        Assert.Null(risultato.PenetrazioneEffettivaMedia);
        Assert.Equal(0, risultato.MescolamentiAnticipati);
        string[] righe = EsportatoreCsvSessioniBlackjack.Esporta([risultato]).Split(Environment.NewLine);
        string[] intestazioni = righe[0].Split(',');
        string[] valori = righe[1].Split(',');
        Assert.Equal(intestazioni.Length, valori.Length);
        Assert.Equal(string.Empty, valori[Array.IndexOf(intestazioni, "penetrazione_effettiva_media")]);
        Assert.Equal("0", valori[Array.IndexOf(intestazioni, "mescolamenti_anticipati")]);
    }

    [Theory]
    [InlineData(Rango.Sei, Rango.Cinque, Rango.Asso, Hit, Raddoppio)]
    [InlineData(Rango.Asso, Rango.Otto, Rango.Sei, Stand, Raddoppio)]
    [InlineData(Rango.Asso, Rango.Sette, Rango.Due, Stand, Raddoppio)]
    [InlineData(Rango.Dieci, Rango.Sette, Rango.Asso, Stand, Resa)]
    [InlineData(Rango.Dieci, Rango.Cinque, Rango.Asso, Hit, Resa)]
    [InlineData(Rango.Otto, Rango.Otto, Rango.Asso, Dividi, Resa)]
    [InlineData(Rango.Asso, Rango.Sei, Rango.Asso, Hit, Hit)]
    [InlineData(Rango.Dieci, Rango.Due, Rango.Sei, Stand, Stand)]
    public void A3_StrategiaBase_DistingueS17DaH17(
        Rango prima, Rango seconda, Rango banco,
        AzioneGiocatoreBlackjack attesaS17,
        AzioneGiocatoreBlackjack attesaH17)
    {
        AzioneGiocatoreBlackjack[] azioni = prima == seconda
            ? [Hit, Stand, Raddoppio, Dividi, Resa]
            : [Hit, Stand, Raddoppio, Resa];
        var strategia = new StrategiaBaseBlackjack();

        Assert.Equal(attesaS17, strategia.ScegliAzione(Decisione(prima, seconda, banco, azioni, h17: false)));
        Assert.Equal(attesaH17, strategia.ScegliAzione(Decisione(prima, seconda, banco, azioni, h17: true)));
    }

    [Theory]
    [InlineData(Rango.Sei, Rango.Cinque, Rango.Asso, Hit)]
    [InlineData(Rango.Asso, Rango.Otto, Rango.Sei, Stand)]
    [InlineData(Rango.Asso, Rango.Sette, Rango.Due, Stand)]
    [InlineData(Rango.Dieci, Rango.Sette, Rango.Asso, Stand)]
    [InlineData(Rango.Dieci, Rango.Cinque, Rango.Asso, Hit)]
    public void A3_StrategiaBaseH17_SenzaRaddoppioEResa_UsaIlFallback(
        Rango prima, Rango seconda, Rango banco, AzioneGiocatoreBlackjack attesa) =>
        Assert.Equal(attesa, new StrategiaBaseBlackjack().ScegliAzione(
            Decisione(prima, seconda, banco, [Hit, Stand], h17: true)));

    [Theory]
    [InlineData(false, Hit)]
    [InlineData(true, Raddoppio)]
    public void A3_Simulatori_TrasmettonoLaRegolaDelBancoAllaStrategia(
        bool h17, AzioneGiocatoreBlackjack attesa)
    {
        RegoleRoundBlackjack regole = h17
            ? RegoleRoundBlackjack.StandardH17()
            : RegoleRoundBlackjack.StandardS17();
        var sabot = ConfigurazioneSabot.BlackjackStandard(6, 0.75);
        var spiaRound = new StrategiaSpia();
        var spiaCasino = new StrategiaSpia();

        new RunnerSessioneBlackjack().Esegui(
            new ConfigurazioneSessioneBlackjack(3000, 12345, sabot, regole),
            spiaRound,
            new StrategiaPuntataFissaBlackjack(1m));
        new RunnerSessioneCasinoBlackjack().Esegui(new ConfigurazioneSessioneCasinoBlackjack(
            3000,
            12345,
            sabot,
            RegoleCasinoBlackjack.DidatticheStandard(regole),
            [new ConfigurazioneGiocatoreCasinoBlackjack(
                "Spia",
                spiaCasino,
                new StrategiaPuntataFissaBlackjack(1m),
                new StrategiaAssicurazioneMaiBlackjack(),
                0m,
                0m)]));

        foreach (StrategiaSpia spia in new[] { spiaRound, spiaCasino })
        {
            Assert.NotEmpty(spia.UndiciControAsso);
            Assert.All(spia.UndiciControAsso, azione => Assert.Equal(attesa, azione));
        }
    }

    [Theory]
    [InlineData(-1.5, Hit)]
    [InlineData(-0.5, Hit)]
    [InlineData(0, Stand)]
    [InlineData(0.67, Stand)]
    [InlineData(1.5, Stand)]
    public void A4_DodiciControQuattro_UsaIlTrueCountReale(double trueCount, AzioneGiocatoreBlackjack attesa)
    {
        foreach (bool h17 in new[] { false, true })
        {
            Assert.Equal(attesa, new StrategiaConteggioHiLoBlackjack().ScegliAzione(
                Decisione(Rango.Dieci, Rango.Due, Rango.Quattro, [Hit, Stand, Raddoppio], h17, Conteggio(trueCount))));

            SuggerimentoDecisioneBlackjack suggerimento = new MotoreAssistenteBlackjack().CreaSuggerimento(
                Turno(C(Rango.Dieci), C(Rango.Due), C(Rango.Quattro), h17, Hit, Stand, Raddoppio),
                ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
                Conteggio(trueCount));
            Assert.Equal(attesa, suggerimento.AzioneConsigliata);
            Assert.Equal(attesa == Hit, suggerimento.DeviazioneHiLoApplicata);
        }
    }

    private static IEnumerable<Button> Pulsanti(View vista) =>
        vista.Subviews.SelectMany(figlia =>
            figlia is Button pulsante ? [pulsante] : Pulsanti(figlia));

    private static ContestoDecisioneBlackjack Decisione(
        Rango prima,
        Rango seconda,
        Rango banco,
        AzioneGiocatoreBlackjack[] azioni,
        bool h17,
        StatoConteggioHiLo? conteggio = null) =>
        new([C(prima), C(seconda)], C(banco), azioni, conteggioHiLo: conteggio, bancoPescaSuSoft17: h17);

    private static ContestoTurnoInterattivoBlackjack Turno(
        Carta prima,
        Carta seconda,
        Carta banco,
        bool h17,
        params AzioneGiocatoreBlackjack[] azioni)
    {
        var mano = new ManoBlackjack();
        mano.Aggiungi(prima);
        mano.Aggiungi(seconda);
        return new ContestoTurnoInterattivoBlackjack(
            1, 0, 1, [prima, seconda], mano.TotaleMigliore, mano.IsSoft, banco, azioni, 10m, 90m,
            [new RiepilogoManoInCorsoBlackjack(
                0, [prima, seconda], mano.TotaleMigliore, mano.IsSoft, 10m, true, false)],
            h17);
    }

    private static StatoConteggioHiLo Conteggio(double trueCount) =>
        new((int)Math.Round(trueCount * 3), trueCount, (int)Math.Truncate(trueCount), 156, 156, 312, 3d, 0.5d);

    private static Carta C(Rango rango) => new(rango, Seme.Cuori);

    private sealed class StrategiaSpia : IStrategiaGiocoBlackjack
    {
        public HashSet<bool> RegoleDas { get; } = [];
        public HashSet<int> CarteNonViste { get; } = [];

        private readonly StrategiaBaseBlackjack _base = new();

        public string Nome => "Spia";

        public List<AzioneGiocatoreBlackjack> UndiciControAsso { get; } = [];

        public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
        {
            RegoleDas.Add(contesto.RaddoppioDopoSplitConsentito);
            if (contesto.ConteggioHiLo is { } conteggio)
            {
                CarteNonViste.Add(conteggio.CarteTotali - conteggio.CarteRimanenti - conteggio.CarteVisibiliConteggiate);
            }

            AzioneGiocatoreBlackjack azione = _base.ScegliAzione(contesto);
            if (!contesto.IsSoft &&
                contesto.Totale == 11 &&
                contesto.CartaScopertaBanco.Rango == Rango.Asso &&
                contesto.AzioniConsentite.Contains(Raddoppio))
            {
                UndiciControAsso.Add(azione);
            }

            return azione;
        }
    }

    [Fact]
    public void A6_Margine_DistinguePuntateInizialiETotalePuntato()
    {
        const int Round = 5000;
        var sabot = ConfigurazioneSabot.BlackjackStandard(6, 0.75);
        RegoleRoundBlackjack regole = RegoleRoundBlackjack.StandardS17();
        RisultatoSessioneBlackjack sessione = new RunnerSessioneBlackjack().Esegui(
            new ConfigurazioneSessioneBlackjack(Round, 11, sabot, regole),
            new StrategiaBaseBlackjack(), new StrategiaPuntataFissaBlackjack(10m));
        RisultatoSessioneCasinoBlackjack casino = new RunnerSessioneCasinoBlackjack().Esegui(
            new ConfigurazioneSessioneCasinoBlackjack(
                Round, 11, sabot, RegoleCasinoBlackjack.DidatticheStandard(regole),
                Enumerable.Range(1, 2).Select(numero => new ConfigurazioneGiocatoreCasinoBlackjack(
                    $"G{numero}", new StrategiaBaseBlackjack(), new StrategiaPuntataFissaBlackjack(10m),
                    new StrategiaAssicurazioneSempreBlackjack(), 1m, 1m))));

        Assert.Equal(Round * 10m, sessione.TotalePuntateIniziali);
        Assert.True(sessione.TotalePuntato > sessione.TotalePuntateIniziali);
        // Con puntata fissa il margine iniziale coincide con la perdita media per round in unita.
        Assert.Equal(-sessione.MediaProfittoPerRound / 10d, sessione.MargineBancoPerPuntataIniziale, 9);
        Assert.Equal((double)(sessione.ProfittoBanco / sessione.TotalePuntato), sessione.MargineBancoOsservato, 12);

        // Assicurazione e side bet restano fuori sia dal numeratore sia dal denominatore.
        Assert.Equal(Round * 20m, casino.TotalePuntateIniziali);
        Assert.Equal(
            (double)((casino.PuntatoPrincipale - casino.RestituitoPrincipale) / (Round * 20m)),
            casino.MarginePrincipalePerPuntataIniziale,
            12);

        string[] righeCasino = EsportatoreCsvCasinoBlackjack.Esporta(casino)
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Single(righeCasino.Select(riga => riga.Split(',').Length).Distinct());
    }

    [Theory]
    [InlineData(Rango.Quattro, Rango.Cinque, Dividi, Hit)]
    [InlineData(Rango.Quattro, Rango.Sei, Dividi, Hit)]
    [InlineData(Rango.Due, Rango.Due, Dividi, Hit)]
    [InlineData(Rango.Tre, Rango.Tre, Dividi, Hit)]
    [InlineData(Rango.Sei, Rango.Due, Dividi, Hit)]
    [InlineData(Rango.Due, Rango.Quattro, Dividi, Dividi)]
    [InlineData(Rango.Sei, Rango.Tre, Dividi, Dividi)]
    [InlineData(Rango.Otto, Rango.Dieci, Dividi, Dividi)]
    public void A7_Coppie_SeguonoLaRegolaDas(
        Rango coppia, Rango banco, AzioneGiocatoreBlackjack attesaDas, AzioneGiocatoreBlackjack attesaSenzaDas)
    {
        foreach ((bool das, AzioneGiocatoreBlackjack attesa) in new[] { (true, attesaDas), (false, attesaSenzaDas) })
        {
            // Il raddoppio e offerto sulla coppia iniziale in entrambi i casi.
            ContestoTurnoInterattivoBlackjack turno =
                Turno(C(coppia), C(coppia), C(banco), h17: false, Hit, Stand, Raddoppio, Dividi)
                with { RaddoppioDopoSplitConsentito = das };
            Assert.Equal(attesa, new MotoreAssistenteBlackjack().CreaSuggerimento(
                turno, ProfiloAssistenteBlackjack.StrategiaBase, Conteggio(0)).AzioneConsigliata);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A7_Simulatori_TrasmettonoLaRegolaDas(bool das)
    {
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(), raddoppioDopoSplitConsentito: das);
        var sabot = ConfigurazioneSabot.BlackjackStandard(6, 0.75);
        var spiaRound = new StrategiaSpia();
        var spiaCasino = new StrategiaSpia();
        new RunnerSessioneBlackjack().Esegui(
            new ConfigurazioneSessioneBlackjack(100, 5, sabot, regole),
            spiaRound, new StrategiaPuntataFissaBlackjack(1m));
        new RunnerSessioneCasinoBlackjack().Esegui(new ConfigurazioneSessioneCasinoBlackjack(
            100, 5, sabot, RegoleCasinoBlackjack.DidatticheStandard(regole),
            [new ConfigurazioneGiocatoreCasinoBlackjack(
                "Spia", spiaCasino, new StrategiaPuntataFissaBlackjack(1m),
                new StrategiaAssicurazioneMaiBlackjack(), 0m, 0m)]));
        var interfaccia = new InterfacciaSpia();
        EseguiPartita(5, saldo: 1000m, interfaccia, regole, round: 20);

        Assert.Equal([das], spiaRound.RegoleDas);
        Assert.Equal([das], spiaCasino.RegoleDas);
        Assert.Equal([das], interfaccia.RegoleDas);
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(12, true)]
    public void A8_Assicurazione_OffertaSoloConSaldoResiduo(int saldo, bool offertaAttesa)
    {
        int assiScoperti = 0;
        for (int seed = 1; seed <= 100; seed++)
        {
            var interfaccia = new InterfacciaSpia();
            TrascrizioneRoundBlackjack round = Assert.Single(EseguiPartita(
                seed, saldo, interfaccia, RegoleRoundBlackjack.StandardS17(), round: 1).Round);
            bool asso = round.CarteBancoFinali[0].Rango == Rango.Asso;
            assiScoperti += asso ? 1 : 0;
            Assert.Equal(asso && offertaAttesa, round.DecisioneAssicurazione is not null);
            Assert.Equal(asso && offertaAttesa ? [2m] : Array.Empty<decimal>(), interfaccia.MassimiAssicurazione);
        }

        Assert.True(assiScoperti > 0);
    }

    [Fact]
    public void A9_DestinazioneReport_SiControllaSenzaDataset()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-a9-{Guid.NewGuid():N}");
        string file = Path.Combine(cartella, "esistente.txt");
        EsportatoreReportDidattico.VerificaDestinazione(cartella);
        Assert.False(Directory.Exists(cartella));
        Directory.CreateDirectory(cartella);
        try
        {
            EsportatoreReportDidattico.VerificaDestinazione(cartella);
            File.WriteAllText(file, "x");
            Assert.Throws<IOException>(() => EsportatoreReportDidattico.VerificaDestinazione(cartella));
            Assert.Throws<IOException>(() => EsportatoreReportDidattico.VerificaDestinazione(file, sovrascrivi: true));
            EsportatoreReportDidattico.VerificaDestinazione(cartella, sovrascrivi: true);
            Assert.True(File.Exists(file));
        }
        finally
        {
            Directory.Delete(cartella, recursive: true);
        }
    }

    private static TrascrizioneSessioneBlackjack EseguiPartita(
        int seed, decimal saldo, InterfacciaSpia interfaccia, RegoleRoundBlackjack regole, int round) =>
        new SessioneInterattivaBlackjack().Esegui(
            new ConfigurazionePartitaInterattivaBlackjack(
                "Test", seed, ConfigurazioneSabot.BlackjackStandard(6, 0.75),
                new RegoleCasinoBlackjack(regole, assicurazioneConsentita: true),
                saldo, 10m, round,
                new ConfigurazioneAssistenteBlackjack(
                    ModalitaAssistenteBlackjack.Assistito, ProfiloAssistenteBlackjack.StrategiaBase)),
            interfaccia);

    private sealed class ProviderSpia : IProviderSupportoEvBlackjack
    {
        public HashSet<int> CarteNonViste { get; } = [];

        public SupportoEvDecisioneBlackjack ValutaDecisione(RichiestaSupportoEvDecisioneBlackjack richiesta)
        {
            CarteNonViste.Add(52 - richiesta.CarteVisibiliDalMescolamento.Count - richiesta.CarteRimanentiNelSabot);
            return SupportoEvDecisioneBlackjack.ProviderAssente(Stand);
        }

        public SupportoEvAssicurazioneBlackjack ValutaAssicurazione(RichiestaSupportoEvAssicurazioneBlackjack richiesta)
        {
            CarteNonViste.Add(52 - richiesta.CarteVisibiliDalMescolamento.Count - richiesta.CarteRimanentiNelSabot);
            return SupportoEvAssicurazioneBlackjack.ProviderAssente(false);
        }
    }

    private sealed class InterfacciaSpia : IInterfacciaPartitaBlackjack
    {
        public HashSet<bool> RegoleDas { get; } = [];
        public List<decimal> MassimiAssicurazione { get; } = [];
        public int RimescolamentiScarti { get; private set; }

        public void MostraRimescolamentoScarti(int carteRimanenti) => RimescolamentiScarti++;

        public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto) =>
            SceltaPuntataInterattivaBlackjack.Conferma(10m);

        public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
            ContestoAssicurazioneInterattivaBlackjack contesto,
            ContestoAssistenteAssicurazioneBlackjack assistente)
        {
            MassimiAssicurazione.Add(contesto.PuntataMassima);
            return new(0m, false);
        }

        public SceltaAzioneInterattivaBlackjack RichiediAzione(
            ContestoTurnoInterattivoBlackjack contesto,
            ContestoAssistenteDecisioneBlackjack assistente)
        {
            RegoleDas.Add(contesto.RaddoppioDopoSplitConsentito);
            return new(Stand, false);
        }

        public bool RichiediNuovoRound(int prossimoRound, decimal saldo) => saldo >= 10m;
        public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni) { }
        public void MostraMescolamento(int numeroMescolamento, int carteTotali) { }
        public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback) { }
        public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo) { }
        public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo) { }
        public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo) { }
    }

    private static ComposizioneSabotBlackjack Residua(IEnumerable<Carta> visibili)
    {
        List<Carta> mazzo = [.. new Sabot(ConfigurazioneSabot.BlackjackStandard(1, 0.75)).CopiaOrdineCompleto()];
        foreach (Carta carta in visibili)
        {
            mazzo.RemoveAt(mazzo.FindIndex(altra => altra.Rango == carta.Rango));
        }

        return ComposizioneSabotBlackjack.DaCarte(mazzo);
    }

    private sealed class SpiaPenetrazione : IOsservatoreRoundBlackjack, IOsservatoreRoundCasinoBlackjack
    {
        private readonly List<int> _residuePrimaDelMescolamento = [];
        private int _precedenti = int.MaxValue;

        public int Rimescolamenti => _residuePrimaDelMescolamento.Count;

        public double Media(int totali) => _residuePrimaDelMescolamento.Average(residue => 1d - (residue / (double)totali));

        public void Osserva(CampioneRoundBlackjack campione) => Registra(campione.CarteRimanenti);

        public void Osserva(CampioneRoundCasinoBlackjack campione) => Registra(campione.CarteRimanenti);

        private void Registra(int residue)
        {
            if (residue >= _precedenti)
            {
                _residuePrimaDelMescolamento.Add(_precedenti);
            }

            _precedenti = residue;
        }
    }
}
