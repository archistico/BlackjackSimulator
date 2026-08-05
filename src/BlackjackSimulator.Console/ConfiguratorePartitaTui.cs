using Terminal.Gui;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal static class ConfiguratorePartitaTui
{
    public static ConfigurazionePartitaInterattivaBlackjack? Configura(
        OpzioniConsole opzioni,
        int seedPredefinito)
    {
        ArgumentNullException.ThrowIfNull(opzioni);
        CampiConfigurazionePartitaTuiBlackjack predefiniti =
            ModelloConfigurazionePartitaTuiBlackjack.CreaPredefiniti(opzioni, seedPredefinito);

        ConfigurazionePartitaInterattivaBlackjack? risultato = null;
        var avvia = new Button("_Avvia") { IsDefault = true };
        var annulla = new Button("A_nnulla");
        var dialogo = new Dialog("CONFIGURAZIONE PARTITA TUI", 0, 0, avvia, annulla);

        var nome = CreaCampo(dialogo, "Nome", predefiniti.NomeGiocatore, 1, 1);
        var mazzi = CreaCampo(dialogo, "Mazzi (1-8)", predefiniti.NumeroMazzi, 1, 3);
        var penetrazione = CreaCampo(dialogo, "Penetrazione %", predefiniti.PenetrazionePercentuale, 1, 5);
        var seed = CreaCampo(dialogo, "Seed", predefiniti.Seed, 1, 7);
        var saldo = CreaCampo(dialogo, "Saldo", predefiniti.SaldoIniziale, 1, 9);

        var puntata = CreaCampo(dialogo, "Puntata", predefiniti.PuntataPredefinita, 42, 1);
        var massimoMani = CreaCampo(dialogo, "Max mani (2-8)", predefiniti.NumeroMassimoMani, 42, 3);
        var massimoRound = CreaCampo(dialogo, "Max round (0=∞)", predefiniti.NumeroMassimoRound, 42, 5);
        var modalita = CreaCampo(dialogo, "Assistente (0-3)", predefiniti.ModalitaAssistente, 42, 7);
        var profilo = CreaCampo(dialogo, "Profilo (0-2)", predefiniti.ProfiloAssistente, 42, 9);

        var h17 = new CheckBox(1, 12, "Banco pesca su soft 17 (H17)", predefiniti.BancoPescaSuSoft17);
        var raddoppio = new CheckBox(1, 14, "Double Down", predefiniti.RaddoppioConsentito);
        var split = new CheckBox(25, 14, "Split", predefiniti.SplitConsentito);
        var resa = new CheckBox(42, 14, "Resa tardiva", predefiniti.ResaConsentita);
        var legenda = new Label(
            "Assistente: 0 disattivato, 1 richiesta, 2 assistito, 3 esame\n" +
            "Profilo: 0 strategia base, 1 Hi-Lo, 2 EV esatto")
        {
            X = 1,
            Y = 17,
            Width = Dim.Fill(2),
            Height = 2
        };
        dialogo.Add(h17, raddoppio, split, resa, legenda);

        avvia.Clicked += () =>
        {
            var campi = new CampiConfigurazionePartitaTuiBlackjack(
                nome.Text.ToString() ?? string.Empty,
                mazzi.Text.ToString() ?? string.Empty,
                penetrazione.Text.ToString() ?? string.Empty,
                seed.Text.ToString() ?? string.Empty,
                saldo.Text.ToString() ?? string.Empty,
                puntata.Text.ToString() ?? string.Empty,
                h17.Checked,
                raddoppio.Checked,
                split.Checked,
                resa.Checked,
                massimoMani.Text.ToString() ?? string.Empty,
                massimoRound.Text.ToString() ?? string.Empty,
                modalita.Text.ToString() ?? string.Empty,
                profilo.Text.ToString() ?? string.Empty);

            if (!ModelloConfigurazionePartitaTuiBlackjack.ProvaCreare(
                    campi,
                    opzioni,
                    out ConfigurazionePartitaInterattivaBlackjack? configurazione,
                    out string errore))
            {
                MessageBox.Query("Configurazione non valida", errore, "OK");
                return;
            }

            int conferma = MessageBox.Query(
                "Conferma partita",
                ModelloConfigurazionePartitaTuiBlackjack.CreaRiepilogo(configurazione!),
                "Avvia",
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

    private static TextField CreaCampo(
        View contenitore,
        string etichetta,
        string valore,
        int x,
        int y)
    {
        var label = new Label(etichetta)
        {
            X = x,
            Y = y,
            Width = 18
        };
        var campo = new TextField(valore)
        {
            X = x + 19,
            Y = y,
            Width = 18
        };
        contenitore.Add(label, campo);
        return campo;
    }
}
