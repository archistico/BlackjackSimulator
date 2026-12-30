using System.Globalization;
using System.Text;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Play;
using Terminal.Gui;

namespace BlackjackSimulator.ConsoleApp;

internal sealed class InterfacciaPartitaTerminalGuiBlackjack : IInterfacciaPartitaBlackjack
{
    private readonly StatoTavoloTuiBlackjack _stato;

    public InterfacciaPartitaTerminalGuiBlackjack(StatoTavoloTuiBlackjack? stato = null)
    {
        _stato = stato ?? new StatoTavoloTuiBlackjack();
    }

    public void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni)
    {
        _stato.Inizia(informazioni);
        MessageBox.Query(
            "PARTITA AVVIATA",
            $"Giocatore: {informazioni.NomeGiocatore}\n" +
            $"Sabot: {informazioni.NumeroMazzi} mazzi | penetrazione {informazioni.Penetrazione:P0}\n" +
            $"Saldo: {informazioni.SaldoIniziale:0.00} | puntata: {informazioni.PuntataPredefinita:0.00}\n" +
            $"Regole: {informazioni.RegolaSoft17}, BJ {informazioni.MoltiplicatoreBlackjack:0.##}:1\n" +
            $"Assistente: {informazioni.ModalitaAssistente} / {informazioni.ProfiloAssistente}",
            "Continua");
    }

    public void MostraMescolamento(int numeroMescolamento, int carteTotali)
    {
        _stato.RegistraMescolamento(numeroMescolamento, carteTotali);
        MessageBox.Query(
            "SABOT MESCOLATO",
            $"Mescolamento n. {numeroMescolamento}\nCarte nel sabot: {carteTotali}",
            "Continua");
    }

    public void MostraRimescolamentoScarti(int carteRimanenti) =>
        MessageBox.Query(
            "SCARTI RIMESCOLATI",
            $"Il sabot e finito a meta round.\nCarte di nuovo disponibili: {carteRimanenti}\nIl conteggio riparte dalle carte sul tavolo.",
            "Continua");

    public SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        _stato.RegistraPuntata(contesto);
        SceltaPuntataInterattivaBlackjack scelta = SceltaPuntataInterattivaBlackjack.Esci();

        var conferma = new Button("_Conferma") { IsDefault = true };
        var termina = new Button("_Termina sessione");
        var dialogo = new Dialog($"ROUND {contesto.NumeroRound} - PUNTATA", 66, 16, conferma, termina);
        var informazioni = new Label(
            $"Saldo disponibile: {contesto.Saldo:0.00}\n" +
            $"Carte rimanenti: {contesto.CarteRimanenti}\n" +
            $"Mescolato prima del round: {(contesto.MescolatoPrimaDelRound ? "SI" : "NO")}")
        {
            X = 1,
            Y = 1,
            Width = Dim.Fill(2),
            Height = 3
        };
        var etichetta = new Label("Puntata") { X = 1, Y = 6, Width = 16 };
        var campo = new TextField(contesto.PuntataPredefinita.ToString("0.00", CultureInfo.InvariantCulture))
        {
            X = 18,
            Y = 6,
            Width = 22
        };
        var vincolo = new Label($"Valore consentito: 0.01 - {contesto.Saldo:0.00}")
        {
            X = 1,
            Y = 8,
            Width = Dim.Fill(2)
        };
        dialogo.Add(informazioni, etichetta, campo, vincolo);

        conferma.Clicked += () =>
        {
            string testo = (campo.Text.ToString() ?? string.Empty).Trim().Replace(',', '.');
            if (!decimal.TryParse(testo, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal puntata) ||
                puntata <= 0m || puntata > contesto.Saldo)
            {
                MessageBox.Query(
                    "Puntata non valida",
                    $"Inserire un importo positivo non superiore a {contesto.Saldo:0.00}.",
                    "OK");
                return;
            }

            scelta = SceltaPuntataInterattivaBlackjack.Conferma(puntata);
            Application.RequestStop();
        };
        termina.Clicked += () => Application.RequestStop();
        Application.Run(dialogo);
        return scelta;
    }

    public SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
        ContestoAssicurazioneInterattivaBlackjack contesto,
        ContestoAssistenteAssicurazioneBlackjack assistente)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        ArgumentNullException.ThrowIfNull(assistente);
        _stato.RegistraAssicurazione(contesto, assistente.SuggerimentoDisponibile);
        bool suggerimentoRichiesto = false;
        decimal importo = 0m;

        var dialogo = new Dialog($"ROUND {contesto.NumeroRound} - ASSICURAZIONE", 0, 0);
        var tavolo = new FrameView("TAVOLO")
        {
            X = 0,
            Y = 0,
            Width = Dim.Percent(48),
            Height = 7
        };
        tavolo.Add(CreaTesto(
            $"Giocatore: {PresentatoreTavoloTuiBlackjack.FormattaCarte(contesto.CarteGiocatore)}\n" +
            $"Banco: {PresentatoreTavoloTuiBlackjack.FormattaCarta(contesto.CartaScopertaBanco)} [COPERTA]\n" +
            $"Puntata: {contesto.PuntataPrincipale:0.00}"));

        var finanze = new FrameView("SALDO E LIMITE")
        {
            X = Pos.Right(tavolo),
            Y = 0,
            Width = Dim.Fill(),
            Height = 7
        };
        finanze.Add(CreaTesto(
            $"Saldo libero: {contesto.SaldoDisponibile:0.00}\n" +
            $"Assicurazione massima: {contesto.PuntataMassima:0.00}\n" +
            "L'assicurazione e una puntata separata."));

        var pannelloConsiglio = new FrameView("CONSIGLIO / EV - SEPARATO DALLE CARTE")
        {
            X = 0,
            Y = Pos.Bottom(tavolo),
            Width = Dim.Fill(),
            Height = Dim.Fill(8)
        };
        bool mostraAutomaticamente = assistente.Modalita == ModalitaAssistenteBlackjack.Assistito;
        var testoConsiglio = CreaTesto(mostraAutomaticamente
            ? PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimentoAssicurazione(
                assistente.SuggerimentoDisponibile)
            : "Suggerimento non mostrato.");
        pannelloConsiglio.Add(testoConsiglio);

        var etichettaImporto = new Label("Importo (0 = no)")
        {
            X = 1,
            Y = Pos.AnchorEnd(5),
            Width = 20
        };
        var campoImporto = new TextField("0.00")
        {
            X = 22,
            Y = Pos.Top(etichettaImporto),
            Width = 18
        };
        var limiteImporto = new Label($"Massimo {contesto.PuntataMassima:0.00}")
        {
            X = Pos.Right(campoImporto) + 2,
            Y = Pos.Top(etichettaImporto),
            Width = Dim.Fill(1)
        };
        var conferma = new Button("_Conferma")
        {
            X = 1,
            Y = Pos.AnchorEnd(2),
            IsDefault = true
        };
        var no = new Button("_No") { X = Pos.Right(conferma) + 2, Y = Pos.Top(conferma) };
        var massimo = new Button("_Massimo") { X = Pos.Right(no) + 2, Y = Pos.Top(conferma) };
        var consiglio = new Button("_Consiglio")
        {
            X = Pos.Right(massimo) + 2,
            Y = Pos.Top(conferma),
            Enabled = assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                      assistente.SuggerimentoDisponibile is not null
        };
        conferma.Clicked += () =>
        {
            string testo = (campoImporto.Text.ToString() ?? string.Empty).Trim().Replace(',', '.');
            if (!decimal.TryParse(testo, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal valore) ||
                valore < 0m || valore > contesto.PuntataMassima)
            {
                MessageBox.Query(
                    "Assicurazione non valida",
                    $"Inserire un importo tra 0 e {contesto.PuntataMassima:0.00}.",
                    "OK");
                return;
            }

            importo = valore;
            Application.RequestStop();
        };
        no.Clicked += () =>
        {
            importo = 0m;
            Application.RequestStop();
        };
        massimo.Clicked += () =>
        {
            importo = contesto.PuntataMassima;
            Application.RequestStop();
        };
        consiglio.Clicked += () =>
        {
            suggerimentoRichiesto = true;
            testoConsiglio.Text = PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimentoAssicurazione(
                assistente.SuggerimentoDisponibile);
            testoConsiglio.SetNeedsDisplay();
        };

        dialogo.Add(
            tavolo,
            finanze,
            pannelloConsiglio,
            etichettaImporto,
            campoImporto,
            limiteImporto,
            conferma,
            no,
            massimo,
            consiglio);
        Application.Run(dialogo);
        return new SceltaAssicurazioneInterattivaBlackjack(importo, suggerimentoRichiesto);
    }

    public SceltaAzioneInterattivaBlackjack RichiediAzione(
        ContestoTurnoInterattivoBlackjack contesto,
        ContestoAssistenteDecisioneBlackjack assistente)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        ArgumentNullException.ThrowIfNull(assistente);
        if (contesto.AzioniConsentite.Count == 0)
        {
            throw new InvalidOperationException("Il motore non ha fornito azioni consentite per la mano attiva.");
        }

        _stato.RegistraTurno(contesto, assistente.SuggerimentoDisponibile);
        AzioneGiocatoreBlackjack? scelta = null;
        bool suggerimentoRichiesto = false;
        bool mostraAutomaticamente = assistente.Modalita == ModalitaAssistenteBlackjack.Assistito;

        var dialogo = new DialogoSceltaObbligatoria(
            $"TAVOLO BLACKJACK - ROUND {contesto.NumeroRound} - MANO {contesto.IndiceMano + 1}/{contesto.NumeroMani}",
            0,
            0);
        var informazioni = new FrameView("SESSIONE / SABOT / CONTEGGIO")
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 5
        };
        informazioni.Add(CreaTesto(PresentatoreTavoloTuiBlackjack.CreaBarraInformazioni(
            _stato,
            contesto,
            mostraAutomaticamente ? assistente.SuggerimentoDisponibile : null)));

        var banco = new FrameView("BANCO")
        {
            X = 0,
            Y = Pos.Bottom(informazioni),
            Width = Dim.Percent(36),
            Height = 6
        };
        banco.Add(CreaTesto(PresentatoreTavoloTuiBlackjack.CreaPannelloBanco(contesto)));

        var giocatore = new FrameView("GIOCATORE - MANO ATTIVA IN PRIMO PIANO")
        {
            X = Pos.Right(banco),
            Y = Pos.Top(banco),
            Width = Dim.Fill(),
            Height = 6
        };
        giocatore.Add(CreaTesto(PresentatoreTavoloTuiBlackjack.CreaPannelloMani(contesto)));

        var consiglioFrame = new FrameView("CONSIGLIO / EV - SEPARATO DALLE CARTE")
        {
            X = 0,
            Y = Pos.Bottom(banco),
            Width = Dim.Fill(),
            Height = Dim.Fill(7)
        };
        var testoConsiglio = CreaTesto(mostraAutomaticamente
            ? PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(assistente.SuggerimentoDisponibile)
            : PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(null));
        consiglioFrame.Add(testoConsiglio);

        var pulsanti = new List<Button>(CatalogoAzioniTavoloTuiBlackjack.Tutte.Count);
        int[] posizioni = [1, 13, 24, 42, 55];
        for (int indice = 0; indice < CatalogoAzioniTavoloTuiBlackjack.Tutte.Count; indice++)
        {
            VoceAzioneTavoloTuiBlackjack voce = CatalogoAzioniTavoloTuiBlackjack.Tutte[indice];
            var pulsante = new Button(voce.Etichetta)
            {
                X = posizioni[indice],
                Y = Pos.AnchorEnd(5),
                Enabled = contesto.AzioniConsentite.Contains(voce.Azione),
                IsDefault = voce.Azione == contesto.AzioniConsentite[0]
            };
            AzioneGiocatoreBlackjack azione = voce.Azione;
            pulsante.Clicked += () =>
            {
                scelta = azione;
                Application.RequestStop();
            };
            pulsanti.Add(pulsante);
        }

        var mostraConsiglio = new Button("_Consiglio")
        {
            X = 1,
            Y = Pos.AnchorEnd(2),
            Enabled = assistente.Modalita == ModalitaAssistenteBlackjack.Suggerimento &&
                      assistente.SuggerimentoDisponibile is not null
        };
        var azioniConsentite = new Label(
            "Consentite: " + string.Join(
                ", ",
                contesto.AzioniConsentite.Select(CatalogoAzioniTavoloTuiBlackjack.Descrivi)))
        {
            X = Pos.Right(mostraConsiglio) + 2,
            Y = Pos.Top(mostraConsiglio),
            Width = Dim.Fill(1)
        };
        mostraConsiglio.Clicked += () =>
        {
            suggerimentoRichiesto = true;
            testoConsiglio.Text = PresentatoreTavoloTuiBlackjack.CreaPannelloSuggerimento(
                assistente.SuggerimentoDisponibile);
            testoConsiglio.SetNeedsDisplay();
        };

        dialogo.Add(informazioni, banco, giocatore, consiglioFrame);
        foreach (Button pulsante in pulsanti)
        {
            dialogo.Add(pulsante);
        }

        dialogo.Add(mostraConsiglio, azioniConsentite);
        Application.Run(dialogo);
        if (!scelta.HasValue)
        {
            throw new InvalidOperationException("Il dialogo del tavolo e terminato senza selezionare un'azione.");
        }

        return new SceltaAzioneInterattivaBlackjack(scelta.Value, suggerimentoRichiesto);
    }

    public void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback)
    {
        ArgumentNullException.ThrowIfNull(feedback);
        string esito = feedback.SceltaConforme
            ? "Scelta coerente con il riferimento didattico."
            : $"Hai scelto {CatalogoAzioniTavoloTuiBlackjack.Descrivi(feedback.AzioneScelta)}; " +
              $"il riferimento indicava {CatalogoAzioniTavoloTuiBlackjack.Descrivi(feedback.Suggerimento.AzioneConsigliata)}.";
        MessageBox.Query("FEEDBACK DECISIONE", esito, "Continua");
    }

    public void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo)
    {
        MessageBox.Query(
            $"ESITO ROUND {riepilogo.NumeroRound}",
            PresentatoreTavoloTuiBlackjack.CreaRiepilogoRound(riepilogo),
            "Continua");
    }

    public void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo)
    {
        ArgumentNullException.ThrowIfNull(riepilogo);
        var testo = new StringBuilder();
        testo.AppendLine($"Decisioni corrette: {riepilogo.DecisioniCorrette}/{riepilogo.DecisioniTotali}");
        foreach (FeedbackDecisioneBlackjack decisione in riepilogo.Decisioni)
        {
            testo.Append("Mano ")
                .Append(decisione.IndiceMano + 1)
                .Append(" - scelta ")
                .Append(CatalogoAzioniTavoloTuiBlackjack.Descrivi(decisione.AzioneScelta))
                .Append(" - riferimento ")
                .Append(CatalogoAzioniTavoloTuiBlackjack.Descrivi(decisione.Suggerimento.AzioneConsigliata))
                .AppendLine(decisione.SceltaConforme ? " - OK" : " - DA RIVEDERE");
        }

        if (riepilogo.Assicurazione is not null)
        {
            testo.Append("Assicurazione: ")
                .AppendLine(riepilogo.Assicurazione.SceltaConforme ? "OK" : "DA RIVEDERE");
        }

        MessageBox.Query($"REVISIONE ROUND {riepilogo.NumeroRound}", testo.ToString().TrimEnd(), "Continua");
    }

    public bool RichiediNuovoRound(int prossimoRound, decimal saldo)
    {
        int scelta = MessageBox.Query(
            "NUOVO ROUND",
            $"Saldo disponibile: {saldo:0.00}\nAvviare il round {prossimoRound}?",
            "Continua",
            "Termina");
        return scelta == 0;
    }

    public void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo)
    {
        MessageBox.Query(
            "FINE SESSIONE",
            PresentatoreTavoloTuiBlackjack.CreaRiepilogoFine(riepilogo),
            "Torna al menu");
    }

    /// <summary>
    /// Durante una mano attiva la scelta e obbligatoria: Esc e il tasto di uscita
    /// non devono chiudere il dialogo e interrompere la sessione.
    /// </summary>
    private sealed class DialogoSceltaObbligatoria : Dialog
    {
        public DialogoSceltaObbligatoria(string titolo, int larghezza, int altezza)
            : base(titolo, larghezza, altezza)
        {
        }

        public override bool ProcessKey(KeyEvent evento) =>
            evento.Key == Key.Esc || evento.Key == Application.QuitKey || base.ProcessKey(evento);
    }

    private static TextView CreaTesto(string testo) => new()
    {
        X = 0,
        Y = 0,
        Width = Dim.Fill(),
        Height = Dim.Fill(),
        ReadOnly = true,
        WordWrap = true,
        Text = testo
    };
}
