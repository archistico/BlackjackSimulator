using Terminal.Gui;

namespace BlackjackSimulator.ConsoleApp;

internal static class DashboardTerminalGuiBlackjack
{
    public static void Apri(OpzioniConsole opzioni)
    {
        ArgumentNullException.ThrowIfNull(opzioni);
        int seedPredefinito = opzioni.Seed ?? Random.Shared.Next();
        ConfigurazioneDashboardTuiBlackjack? configurazione = Configura(opzioni, seedPredefinito);
        if (configurazione is null)
        {
            return;
        }

        try
        {
            int confermaEsecuzione = MessageBox.Query(
                "Simulazione",
                CompatibilitaUxTuiBlackjack.CreaAvvisoEsecuzione(configurazione),
                "Avvia",
                "Annulla");
            if (confermaEsecuzione != 0)
            {
                return;
            }

            RisultatoDashboardTuiBlackjack risultato = EsecutoreDashboardTuiBlackjack.Esegui(configurazione);
            MostraRisultato(risultato);
        }
        catch (Exception eccezione) when (
            eccezione is ArgumentException or InvalidOperationException or OverflowException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Query("Errore dashboard", eccezione.Message, "OK");
        }
    }

    private static ConfigurazioneDashboardTuiBlackjack? Configura(
        OpzioniConsole opzioni,
        int seedPredefinito)
    {
        CampiConfigurazioneDashboardTuiBlackjack predefiniti =
            ModelloConfigurazioneDashboardTuiBlackjack.CreaPredefiniti(opzioni, seedPredefinito);
        ConfigurazioneDashboardTuiBlackjack? risultato = null;
        var esegui = new Button("_Esegui") { IsDefault = true };
        var annulla = new Button("A_nnulla");
        var dialogo = new Dialog("DASHBOARD SIMULAZIONI - CONFIGURAZIONE", 0, 0, esegui, annulla);

        var tipi = new RadioGroup(
            1,
            1,
            [
                "_Sessione singola",
                "Confronto _strategie",
                "Confronto _conteggio",
                "Confronto _mazzi",
                "_Casino e side bet"
            ],
            int.Parse(predefiniti.TipoDashboard, System.Globalization.CultureInfo.InvariantCulture));
        int tipoPredefinito = int.Parse(predefiniti.TipoDashboard, System.Globalization.CultureInfo.InvariantCulture);
        var descrizione = new Label(CatalogoDashboardTuiBlackjack.Tutte[tipoPredefinito].Descrizione)
        {
            X = 34,
            Y = 1,
            Width = Dim.Fill(2),
            Height = 4
        };
        tipi.SelectedItemChanged += args =>
        {
            descrizione.Text = CatalogoDashboardTuiBlackjack.Tutte[args.SelectedItem].Descrizione;
            descrizione.SetNeedsDisplay();
        };

        var round = CreaCampo(dialogo, "Round", predefiniti.NumeroRound, 1, 8);
        var seed = CreaCampo(dialogo, "Seed", predefiniti.Seed, 1, 10);
        var mazzi = CreaCampo(dialogo, "Mazzi (1-8)", predefiniti.NumeroMazzi, 1, 12);
        var penetrazione = CreaCampo(dialogo, "Penetrazione %", predefiniti.PenetrazionePercentuale, 1, 14);
        var puntata = CreaCampo(dialogo, "Puntata", predefiniti.Puntata, 1, 16);

        var confidenza = CreaCampo(dialogo, "Confidenza %", predefiniti.LivelloConfidenzaPercentuale, 43, 8);
        var spread = CreaCampo(dialogo, "Spread max", predefiniti.UnitaMassimeSpread, 43, 10);
        var giocatori = CreaCampo(dialogo, "Giocatori", predefiniti.NumeroGiocatori, 43, 12);
        var perfectPairs = CreaCampo(dialogo, "Perfect Pairs", predefiniti.PuntataPerfectPairs, 43, 14);
        var ventunoPiuTre = CreaCampo(dialogo, "21+3", predefiniti.PuntataVentunoPiuTre, 43, 16);

        var strategie = new RadioGroup(
            1,
            19,
            ["_Base", "_Ingenua", "_Casuale", "_Conteggio Hi-Lo"],
            int.Parse(predefiniti.Strategia, System.Globalization.CultureInfo.InvariantCulture));
        var h17 = new CheckBox(43, 19, "Banco pesca su soft 17 (H17)", predefiniti.BancoPescaSuSoft17);
        var assicurazione = new RadioGroup(
            43,
            21,
            ["Assicurazione: _Mai", "Assicurazione: _Sempre", "Assicurazione: _Conteggio"],
            int.Parse(predefiniti.Assicurazione, System.Globalization.CultureInfo.InvariantCulture));
        var nota = new Label(
            "Le colonne usano profitto ed EV del giocatore; il margine resta del banco.\n" +
            "Nel confronto mazzi il campo Mazzi e ignorato. L'assicurazione si applica al casino.")
        {
            X = 43,
            Y = 25,
            Width = Dim.Fill(2),
            Height = 3
        };
        dialogo.Add(tipi, descrizione, strategie, h17, assicurazione, nota);

        esegui.Clicked += () =>
        {
            var campi = new CampiConfigurazioneDashboardTuiBlackjack(
                tipi.SelectedItem.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Testo(round),
                Testo(seed),
                Testo(mazzi),
                Testo(penetrazione),
                Testo(puntata),
                Testo(confidenza),
                strategie.SelectedItem.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Testo(spread),
                Testo(giocatori),
                Testo(perfectPairs),
                Testo(ventunoPiuTre),
                assicurazione.SelectedItem.ToString(System.Globalization.CultureInfo.InvariantCulture),
                h17.Checked);
            if (!ModelloConfigurazioneDashboardTuiBlackjack.ProvaCreare(
                    campi,
                    opzioni,
                    out ConfigurazioneDashboardTuiBlackjack? configurazione,
                    out string errore))
            {
                MessageBox.Query("Configurazione non valida", errore, "OK");
                return;
            }

            int conferma = MessageBox.Query(
                "Conferma dashboard",
                ModelloConfigurazioneDashboardTuiBlackjack.CreaRiepilogo(configurazione!),
                "Esegui",
                "Modifica");
            if (conferma == 0)
            {
                risultato = configurazione;
                Application.RequestStop();
            }
        };
        annulla.Clicked += () => Application.RequestStop();
        Application.Run(dialogo);
        return risultato;
    }

    private static void MostraRisultato(RisultatoDashboardTuiBlackjack risultato)
    {
        IReadOnlyList<string> righeTabella = PresentatoreDashboardTuiBlackjack.CreaTabella(risultato.Righe);
        var chiudi = new Button("_Chiudi");
        var dettaglio = new Button("_Dettaglio") { IsDefault = true };
        var esporta = new Button("_Esporta CSV") { Enabled = risultato.PuoEsportare };
        var dialogo = new Dialog("DASHBOARD SIMULAZIONI - RISULTATI", 0, 0, dettaglio, esporta, chiudi);

        var intestazione = new Label(PresentatoreDashboardTuiBlackjack.Intestazione)
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = 1
        };
        var elenco = new ListView(righeTabella.ToList())
        {
            X = 0,
            Y = 1,
            Width = Dim.Fill(),
            Height = Dim.Percent(48)
        };
        var pannelloDettaglio = new FrameView("DETTAGLIO RIGA SELEZIONATA")
        {
            X = 0,
            Y = Pos.Bottom(elenco),
            Width = Dim.Fill(),
            Height = Dim.Fill()
        };
        var testoDettaglio = new TextView
        {
            X = 0,
            Y = 0,
            Width = Dim.Fill(),
            Height = Dim.Fill(),
            ReadOnly = true,
            WordWrap = true,
            Text = risultato.Righe.Count == 0
                ? "Nessun risultato."
                : risultato.Righe[0].Dettaglio
        };
        pannelloDettaglio.Add(testoDettaglio);
        dialogo.Add(intestazione, elenco, pannelloDettaglio);

        void AggiornaDettaglio()
        {
            int indice = elenco.SelectedItem;
            if (indice < 0 || indice >= risultato.Righe.Count)
            {
                return;
            }

            testoDettaglio.Text = risultato.Righe[indice].Dettaglio;
            testoDettaglio.SetNeedsDisplay();
        }

        dettaglio.Clicked += AggiornaDettaglio;
        elenco.SelectedItemChanged += _ => AggiornaDettaglio();
        elenco.OpenSelectedItem += _ => AggiornaDettaglio();
        esporta.Clicked += () => Esporta(risultato);
        chiudi.Clicked += () => Application.RequestStop();
        Application.Run(dialogo);
    }

    private static void Esporta(RisultatoDashboardTuiBlackjack risultato)
    {
        string? percorso = null;
        var salva = new Button("_Salva") { IsDefault = true };
        var annulla = new Button("A_nnulla");
        var dialogo = new Dialog("ESPORTA DASHBOARD CSV", 72, 12, salva, annulla);
        var etichetta = new Label("Percorso file") { X = 1, Y = 2, Width = 18 };
        var campo = new TextField(EsecutoreDashboardTuiBlackjack.CreaNomeFilePredefinito(
            risultato.Configurazione.Tipo))
        {
            X = 20,
            Y = 2,
            Width = Dim.Fill(2)
        };
        var nota = new Label("Il file e UTF-8 senza BOM e usa formati invariant.")
        {
            X = 1,
            Y = 5,
            Width = Dim.Fill(2)
        };
        dialogo.Add(etichetta, campo, nota);
        salva.Clicked += () =>
        {
            string valore = Testo(campo).Trim();
            if (string.IsNullOrWhiteSpace(valore))
            {
                MessageBox.Query("Percorso non valido", "Specificare il percorso del file CSV.", "OK");
                return;
            }

            percorso = valore;
            Application.RequestStop();
        };
        annulla.Clicked += () => Application.RequestStop();
        Application.Run(dialogo);
        if (percorso is null)
        {
            return;
        }

        try
        {
            EsecutoreDashboardTuiBlackjack.EsportaCsv(percorso, risultato);
            MessageBox.Query("Esportazione completata", Path.GetFullPath(percorso), "OK");
        }
        catch (Exception eccezione) when (
            eccezione is ArgumentException or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            MessageBox.Query("Esportazione non riuscita", eccezione.Message, "OK");
        }
    }

    private static TextField CreaCampo(
        View contenitore,
        string etichetta,
        string valore,
        int x,
        int y)
    {
        var label = new Label(etichetta) { X = x, Y = y, Width = 18 };
        var campo = new TextField(valore) { X = x + 19, Y = y, Width = 18 };
        contenitore.Add(label, campo);
        return campo;
    }

    private static string Testo(TextField campo) => campo.Text.ToString() ?? string.Empty;
}
