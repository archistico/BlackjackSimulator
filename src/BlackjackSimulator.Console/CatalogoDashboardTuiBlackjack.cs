namespace BlackjackSimulator.ConsoleApp;

internal enum TipoDashboardTuiBlackjack
{
    Sessione,
    ConfrontoStrategie,
    ConfrontoConteggio,
    ConfrontoNumeroMazzi,
    Casino
}

internal sealed record VoceDashboardTuiBlackjack(
    string Id,
    string Titolo,
    string Descrizione,
    TipoDashboardTuiBlackjack Tipo);

internal static class CatalogoDashboardTuiBlackjack
{
    private static readonly IReadOnlyList<VoceDashboardTuiBlackjack> Voci = Array.AsReadOnly(
        new VoceDashboardTuiBlackjack[]
        {
            new(
                "sessione",
                "Sessione singola",
                "Esegue una simulazione con strategia e puntata selezionate.",
                TipoDashboardTuiBlackjack.Sessione),
            new(
                "strategie",
                "Confronto strategie",
                "Confronta casuale, ingenua e strategia base con puntata fissa.",
                TipoDashboardTuiBlackjack.ConfrontoStrategie),
            new(
                "conteggio",
                "Confronto conteggio",
                "Confronta base/fissa, Hi-Lo/fissa e Hi-Lo con spread.",
                TipoDashboardTuiBlackjack.ConfrontoConteggio),
            new(
                "mazzi",
                "Confronto numero mazzi",
                "Confronta Hi-Lo con spread su 1, 2, 4, 6 e 8 mazzi.",
                TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi),
            new(
                "casino",
                "Casino e side bet",
                "Simula tavolo condiviso, assicurazione, Perfect Pairs e 21+3.",
                TipoDashboardTuiBlackjack.Casino)
        });

    public static IReadOnlyList<VoceDashboardTuiBlackjack> Tutte => Voci;

    public static string CreaSnapshot() => string.Join(
        '\n',
        Voci.Select(voce => $"{voce.Id}|{voce.Titolo}|{voce.Tipo}"));
}
