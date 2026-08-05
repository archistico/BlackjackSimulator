using BlackjackSimulator.ConsoleApp;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Core.Tests;

public sealed class TavoloTuiM17_2Tests
{
    [Fact]
    public void CatalogoAzioni_MantieneLeCinqueAzioniInOrdineStabile()
    {
        Assert.Equal(5, CatalogoAzioniTavoloTuiBlackjack.Tutte.Count);
        Assert.Equal(
            [
                AzioneGiocatoreBlackjack.Hit,
                AzioneGiocatoreBlackjack.Stand,
                AzioneGiocatoreBlackjack.DoubleDown,
                AzioneGiocatoreBlackjack.Split,
                AzioneGiocatoreBlackjack.Surrender
            ],
            CatalogoAzioniTavoloTuiBlackjack.Tutte.Select(voce => voce.Azione).ToArray());
    }

    [Fact]
    public void CatalogoAzioni_CorrispondeAlloSnapshotM17_2()
    {
        Assert.Equal(
            LeggiSnapshot("M17_2_TUI_ACTIONS.txt"),
            CatalogoAzioniTavoloTuiBlackjack.CreaSnapshot());
    }

    [Theory]
    [InlineData(Rango.Asso, Seme.Cuori, "A♥")]
    [InlineData(Rango.Dieci, Seme.Quadri, "10♦")]
    [InlineData(Rango.Fante, Seme.Fiori, "J♣")]
    [InlineData(Rango.Re, Seme.Picche, "K♠")]
    public void Presentatore_FormattaLeCarteInFormaCompatta(
        Rango rango,
        Seme seme,
        string atteso)
    {
        Assert.Equal(atteso, PresentatoreTavoloTuiBlackjack.FormattaCarta(new Carta(rango, seme)));
    }

    [Fact]
    public void Presentatore_FormattaUnaManoSenzaDescrizioniRidondanti()
    {
        Carta[] carte = [new(Rango.Asso, Seme.Picche), new(Rango.Re, Seme.Cuori)];

        Assert.Equal("A♠ K♥", PresentatoreTavoloTuiBlackjack.FormattaCarte(carte));
    }

    [Fact]
    public void Configurazione_PredefinitiDerivanoDalleOpzioniCli()
    {
        OpzioniConsole opzioni = OpzioniConsole.Parse([]) with
        {
            NumeroMazzi = 8,
            Penetrazione = 0.8,
            SaldoIniziale = 250m,
            Puntata = 25m
        };

        CampiConfigurazionePartitaTuiBlackjack campi =
            ModelloConfigurazionePartitaTuiBlackjack.CreaPredefiniti(opzioni, 12345);

        Assert.Equal("8", campi.NumeroMazzi);
        Assert.Equal("80", campi.PenetrazionePercentuale);
        Assert.Equal("250.00", campi.SaldoIniziale);
        Assert.Equal("25.00", campi.PuntataPredefinita);
        Assert.Equal("12345", campi.Seed);
    }

    [Fact]
    public void Configurazione_ValidaCreaIlContrattoDiPartitaEsistente()
    {
        CampiConfigurazionePartitaTuiBlackjack campi = CreaCampiValidi() with
        {
            PenetrazionePercentuale = "72,5",
            BancoPescaSuSoft17 = true,
            ResaConsentita = true
        };

        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            campi,
            OpzioniConsole.Parse([]),
            out ConfigurazionePartitaInterattivaBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        Assert.NotNull(configurazione);
        Assert.Equal("Ada", configurazione.NomeGiocatore);
        Assert.Equal(0.725, configurazione.ConfigurazioneSabot.Penetrazione, 12);
        Assert.True(configurazione.Regole.RegoleRound.RegoleBanco.PescaSuSoft17);
        Assert.True(configurazione.Regole.RegoleRound.ResaTardivaConsentita);
    }

    [Fact]
    public void Configurazione_RifiutaIlNomeVuoto()
    {
        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { NomeGiocatore = "   " },
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains("1 a 60", errore, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("9")]
    public void Configurazione_RifiutaNumeroMazziFuoriContratto(string numeroMazzi)
    {
        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { NumeroMazzi = numeroMazzi },
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains("Numero di mazzi", errore, StringComparison.Ordinal);
    }

    [Fact]
    public void Configurazione_RifiutaLaPuntataSuperioreAlSaldo()
    {
        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { SaldoIniziale = "50", PuntataPredefinita = "51" },
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains("Puntata predefinita", errore, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("-1")]
    [InlineData("4")]
    public void Configurazione_RifiutaModalitaAssistenteFuoriContratto(string modalita)
    {
        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with { ModalitaAssistente = modalita },
            OpzioniConsole.Parse([]),
            out _,
            out string errore);

        Assert.False(riuscita);
        Assert.Contains("Modalita assistente", errore, StringComparison.Ordinal);
    }

    [Fact]
    public void Configurazione_ZeroRoundProduceUnaSessioneSenzaLimite()
    {
        bool riuscita = ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
            CreaCampiValidi() with
            {
                NumeroMassimoRound = "0",
                ModalitaAssistente = "0",
                ProfiloAssistente = "2"
            },
            OpzioniConsole.Parse([]),
            out ConfigurazionePartitaInterattivaBlackjack? configurazione,
            out string errore);

        Assert.True(riuscita, errore);
        Assert.Null(configurazione!.NumeroMassimoRound);
        Assert.Equal(ModalitaAssistenteBlackjack.Disattivato, configurazione.Assistente.Modalita);
        Assert.Equal(ProfiloAssistenteBlackjack.StrategiaBase, configurazione.Assistente.Profilo);
    }

    [Fact]
    public void StatoTavolo_ConservaMescolamentoEPuntataFuoriDalleView()
    {
        var stato = new StatoTavoloTuiBlackjack();
        stato.RegistraMescolamento(2, 312);
        stato.RegistraPuntata(new ContestoPuntataInterattivaBlackjack(3, 90m, 10m, 205, true));

        Assert.Equal(2, stato.NumeroMescolamento);
        Assert.Equal(312, stato.CarteTotaliUltimoMescolamento);
        Assert.Equal(205, stato.UltimaPuntata!.CarteRimanenti);
    }

    [Fact]
    public void Presentatore_EvidenziaLaManoAttivaDopoLoSplit()
    {
        ContestoTurnoInterattivoBlackjack contesto = CreaContestoTurno();

        string pannello = PresentatoreTavoloTuiBlackjack.CreaPannelloMani(contesto);

        Assert.Contains("  Mano 1", pannello, StringComparison.Ordinal);
        Assert.Contains("> Mano 2 SPLIT", pannello, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_BarraInformazioniEsponeIlSabotSenzaInventareIlConteggio()
    {
        var stato = new StatoTavoloTuiBlackjack();
        stato.RegistraPuntata(new ContestoPuntataInterattivaBlackjack(1, 100m, 10m, 280, false));

        string barra = PresentatoreTavoloTuiBlackjack.CreaBarraInformazioni(
            stato,
            CreaContestoTurno(),
            suggerimento: null);

        Assert.Contains("Sabot prima round: 280 carte", barra, StringComparison.Ordinal);
        Assert.Contains("Conteggio: non esposto", barra, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_BarraInformazioniEsponeConteggioSoloQuandoDisponibile()
    {
        var stato = new StatoTavoloTuiBlackjack();
        var suggerimento = new SuggerimentoDecisioneBlackjack(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            true,
            "Deviazione didattica.",
            6,
            2.5,
            2);

        string barra = PresentatoreTavoloTuiBlackjack.CreaBarraInformazioni(
            stato,
            CreaContestoTurno(),
            suggerimento);

        Assert.Contains("RC +6 | TC 2.50", barra, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_SuggerimentoNascostoNonMescolaConsiglioECarte()
    {
        string pannello = PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(null);

        Assert.Contains("Suggerimento non mostrato", pannello, StringComparison.Ordinal);
        Assert.DoesNotContain("A♠", pannello, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_RiepilogoRoundMostraBancoManiEVariazione()
    {
        var riepilogo = new RiepilogoRoundInterattivoBlackjack(
            4,
            [new Carta(Rango.Dieci, Seme.Picche), new Carta(Rango.Sette, Seme.Cuori)],
            17,
            false,
            false,
            false,
            [
                new RiepilogoManoTerminataBlackjack(
                    0,
                    [new Carta(Rango.Dieci, Seme.Cuori), new Carta(Rango.Nove, Seme.Fiori)],
                    19,
                    false,
                    10m,
                    EsitoRoundBlackjack.VittoriaGiocatore,
                    CausaEsitoRoundBlackjack.PunteggioGiocatoreSuperiore,
                    20m,
                    10m)
            ],
            0m,
            0m,
            10m,
            20m,
            10m,
            110m);

        string testo = PresentatoreTavoloTuiBlackjack.CreaRiepilogoRound(riepilogo);

        Assert.Contains("Banco: 10♠ 7♥ = 17", testo, StringComparison.Ordinal);
        Assert.Contains("Mano 1: 10♥ 9♣ = 19", testo, StringComparison.Ordinal);
        Assert.Contains("Round +10.00 | Saldo 110.00", testo, StringComparison.Ordinal);
    }

    [Fact]
    public void Presentatore_RiepilogoFineDistingueIlLimiteRound()
    {
        string testo = PresentatoreTavoloTuiBlackjack.CreaRiepilogoFine(
            new RiepilogoFineSessioneBlackjack(5, 1, 100m, 112.5m, 12.5m, false, false, true));

        Assert.Contains("Variazione: +12.50", testo, StringComparison.Ordinal);
        Assert.Contains("limite round raggiunto", testo, StringComparison.Ordinal);
    }

    [Fact]
    public void Navigazione_DescriveIlTavoloTerminalGuiNativo()
    {
        Assert.Contains("tavolo Terminal.Gui nativo", CatalogoNavigazioneTui.Tutte[0].Descrizione, StringComparison.Ordinal);
    }

    private static CampiConfigurazionePartitaTuiBlackjack CreaCampiValidi() => new(
        "Ada",
        "6",
        "75",
        "12345",
        "100",
        "10",
        false,
        true,
        true,
        false,
        "4",
        "10",
        "2",
        "0");

    private static ContestoTurnoInterattivoBlackjack CreaContestoTurno() => new(
        2,
        1,
        2,
        [new Carta(Rango.Otto, Seme.Cuori), new Carta(Rango.Tre, Seme.Picche)],
        11,
        false,
        new Carta(Rango.Sei, Seme.Quadri),
        [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
        10m,
        70m,
        [
            new RiepilogoManoInCorsoBlackjack(
                0,
                [new Carta(Rango.Dieci, Seme.Fiori), new Carta(Rango.Sette, Seme.Picche)],
                17,
                false,
                10m,
                false,
                false),
            new RiepilogoManoInCorsoBlackjack(
                1,
                [new Carta(Rango.Otto, Seme.Cuori), new Carta(Rango.Tre, Seme.Picche)],
                11,
                false,
                10m,
                true,
                true)
        ],
        false);

    private static string LeggiSnapshot(string nomeFile)
    {
        string percorso = Path.Combine(AppContext.BaseDirectory, "Snapshots", nomeFile);
        return File.ReadAllText(percorso).ReplaceLineEndings("\n").TrimEnd('\n');
    }
}
