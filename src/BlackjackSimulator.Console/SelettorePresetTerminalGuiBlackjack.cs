using Terminal.Gui;

namespace BlackjackSimulator.ConsoleApp;

internal static class SelettorePresetTerminalGuiBlackjack
{
    public static PresetBlackjack? Seleziona()
    {
        IReadOnlyList<PresetBlackjack> preset = CatalogoPresetBlackjack.DisponibiliNellaTui;
        PresetBlackjack? risultato = null;
        var apri = new Button("_Apri") { IsDefault = true };
        var annulla = new Button("A_nnulla");
        var dialogo = new Dialog("PRESET DIDATTICI", 88, 24, apri, annulla);
        var elenco = new ListView(preset.Select(voce => voce.Titolo).ToList())
        {
            X = 1,
            Y = 1,
            Width = 28,
            Height = Dim.Fill(2)
        };
        var dettaglio = new TextView
        {
            X = Pos.Right(elenco) + 2,
            Y = 1,
            Width = Dim.Fill(2),
            Height = Dim.Fill(2),
            ReadOnly = true,
            WordWrap = true,
            Text = CreaDettaglio(preset[0])
        };
        dialogo.Add(elenco, dettaglio);

        void Aggiorna()
        {
            int indice = elenco.SelectedItem;
            if (indice >= 0 && indice < preset.Count)
            {
                dettaglio.Text = CreaDettaglio(preset[indice]);
                dettaglio.SetNeedsDisplay();
            }
        }

        elenco.SelectedItemChanged += _ => Aggiorna();
        elenco.OpenSelectedItem += _ => Conferma();
        apri.Clicked += Conferma;
        annulla.Clicked += () => Application.RequestStop();
        Application.Run(dialogo);
        return risultato;

        void Conferma()
        {
            int indice = elenco.SelectedItem;
            if (indice < 0 || indice >= preset.Count)
            {
                return;
            }

            risultato = preset[indice];
            Application.RequestStop();
        }
    }

    private static string CreaDettaglio(PresetBlackjack preset) =>
        $"{preset.Titolo}\n\n{preset.Descrizione}\n\n" +
        $"Destinazione: {preset.Destinazione}\n" +
        $"Comando equivalente:\n  --preset {preset.Id}\n\n" +
        "I valori possono essere modificati nella configurazione successiva.";
}
