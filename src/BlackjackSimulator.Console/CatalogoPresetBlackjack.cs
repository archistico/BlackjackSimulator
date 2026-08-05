namespace BlackjackSimulator.ConsoleApp;

internal enum DestinazionePresetBlackjack
{
    Partita,
    Dashboard,
    Report
}

internal sealed record PresetBlackjack(
    string Id,
    string Titolo,
    string Descrizione,
    DestinazionePresetBlackjack Destinazione,
    IReadOnlyList<string> Argomenti,
    bool DisponibileNellaTui);

internal static class CatalogoPresetBlackjack
{
    private static readonly IReadOnlyList<PresetBlackjack> Voci = Array.AsReadOnly(
        new PresetBlackjack[]
        {
            new(
                "gioco-assistito",
                "Gioco assistito",
                "Partita interattiva con sei mazzi, saldo 100 e puntata base 10.",
                DestinazionePresetBlackjack.Partita,
                ["--gioca", "--mazzi", "6", "--penetrazione", "0.75", "--saldo", "100", "--puntata", "10", "--strategia", "base"],
                true),
            new(
                "sessione-rapida",
                "Sessione rapida",
                "Mille round riproducibili con strategia base e puntata fissa.",
                DestinazionePresetBlackjack.Dashboard,
                ["--round", "1000", "--seed", "12345", "--mazzi", "6", "--puntata", "10", "--strategia", "base"],
                true),
            new(
                "sessione-didattica",
                "Sessione didattica",
                "Diecimila round riproducibili per osservare EV, RTP e intervallo di confidenza.",
                DestinazionePresetBlackjack.Dashboard,
                ["--round", "10000", "--seed", "12345", "--mazzi", "6", "--puntata", "10", "--strategia", "base"],
                true),
            new(
                "confronto-strategie",
                "Confronto strategie",
                "Confronta casuale, ingenua e strategia base sullo stesso scenario.",
                DestinazionePresetBlackjack.Dashboard,
                ["--round", "10000", "--seed", "12345", "--puntata", "10", "--confronta"],
                true),
            new(
                "confronto-conteggio",
                "Confronto conteggio",
                "Confronta puntata fissa e Hi-Lo con spread massimo otto unita.",
                DestinazionePresetBlackjack.Dashboard,
                ["--round", "10000", "--seed", "12345", "--puntata", "10", "--confronta-conteggio", "--spread-max", "8"],
                true),
            new(
                "confronto-mazzi",
                "Confronto numero mazzi",
                "Confronta Hi-Lo su 1, 2, 4, 6 e 8 mazzi con parametri comuni.",
                DestinazionePresetBlackjack.Dashboard,
                ["--round", "10000", "--seed", "12345", "--puntata", "10", "--confronta-mazzi", "--spread-max", "8"],
                true),
            new(
                "casino-side-bet",
                "Casino e side bet",
                "Tavolo a tre giocatori con Perfect Pairs e 21+3 da una unita.",
                DestinazionePresetBlackjack.Dashboard,
                ["--casino", "--round", "10000", "--seed", "12345", "--giocatori", "3", "--puntata", "10", "--assicurazione", "mai", "--perfect-pairs", "1", "--ventuno-piu-tre", "1"],
                true),
            new(
                "report-didattico",
                "Report didattico",
                "Genera il report completo nella cartella blackjack-report.",
                DestinazionePresetBlackjack.Report,
                ["--report", "blackjack-report", "--round", "10000", "--seed", "12345", "--puntata", "1", "--strategia", "base", "--giocatori", "2", "--perfect-pairs", "0.25", "--ventuno-piu-tre", "0.25"],
                false)
        });

    public static IReadOnlyList<PresetBlackjack> Tutti => Voci;

    public static IReadOnlyList<PresetBlackjack> DisponibiliNellaTui =>
        Voci.Where(voce => voce.DisponibileNellaTui).ToArray();

    public static PresetBlackjack Trova(string id)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        return Voci.FirstOrDefault(voce => string.Equals(voce.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException(
                $"Preset non riconosciuto: {id}. Usare --presets per visualizzare i preset disponibili.");
    }

    public static OpzioniConsole CreaOpzioni(string id) =>
        OpzioniConsole.Parse(Trova(id).Argomenti.ToArray());

    public static string CreaSnapshot() => string.Join(
        '\n',
        Voci.Select(voce =>
            $"{voce.Id}|{voce.Titolo}|{voce.Destinazione}|{voce.DisponibileNellaTui}|{string.Join(" ", voce.Argomenti)}"));

    public static string CreaTesto(string separatoreRiga) => string.Join(
        separatoreRiga,
        Voci.Select(voce =>
            $"  {voce.Id,-22} {voce.Descrizione}"));
}
