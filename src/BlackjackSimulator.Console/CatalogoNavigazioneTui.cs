namespace BlackjackSimulator.ConsoleApp;

internal enum SceltaAvvioTui
{
    Esci,
    PartitaAssistita,
    Dimostrazione
}

internal enum AzioneNavigazioneTui
{
    PartitaAssistita,
    DashboardSimulazioni,
    PresetDidattici,
    Dimostrazione,
    Aiuto,
    Esci
}

internal sealed record VoceNavigazioneTui(
    string Id,
    string Titolo,
    string Descrizione,
    string Scorciatoia,
    AzioneNavigazioneTui Azione);

internal static class CatalogoNavigazioneTui
{
    private static readonly IReadOnlyList<VoceNavigazioneTui> Voci = Array.AsReadOnly(
        new VoceNavigazioneTui[]
        {
            new(
                "partita",
                "Partita assistita",
                "Configura e gioca nel tavolo Terminal.Gui nativo con carte, azioni, saldo e coaching separato.",
                "Alt+P",
                AzioneNavigazioneTui.PartitaAssistita),
            new(
                "dashboard",
                "Dashboard simulazioni",
                "Configura sessioni, confronti e casino; consulta metriche omogenee ed esporta il CSV.",
                "Alt+S",
                AzioneNavigazioneTui.DashboardSimulazioni),
            new(
                "preset",
                "Preset didattici",
                "Avvia scenari pronti per gioco, sessioni, confronti e casino, modificabili prima dell'esecuzione.",
                "Ctrl+R",
                AzioneNavigazioneTui.PresetDidattici),
            new(
                "dimostrazione",
                "Dimostrazione rapida",
                "Esegue il round dimostrativo con i parametri predefiniti della CLI.",
                "Alt+D",
                AzioneNavigazioneTui.Dimostrazione),
            new(
                "aiuto",
                "Aiuto comandi",
                "Mostra il riepilogo delle modalita, dei preset e delle opzioni disponibili.",
                "F1",
                AzioneNavigazioneTui.Aiuto),
            new(
                "esci",
                "Esci",
                "Chiude l'interfaccia senza eseguire simulazioni.",
                "Ctrl+Q",
                AzioneNavigazioneTui.Esci)
        });

    public static IReadOnlyList<VoceNavigazioneTui> Tutte => Voci;

    public static string CreaSnapshot() => string.Join(
        '\n',
        Voci.Select(voce => $"{voce.Id}|{voce.Titolo}|{voce.Scorciatoia}|{voce.Azione}"));
}
