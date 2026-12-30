using BlackjackSimulator.ConsoleApp;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;
using BlackjackSimulator.Play;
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
        private readonly StrategiaBaseBlackjack _base = new();

        public string Nome => "Spia";

        public List<AzioneGiocatoreBlackjack> UndiciControAsso { get; } = [];

        public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
        {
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
}
