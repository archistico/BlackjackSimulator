using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.ConsoleApp;

internal sealed record VoceAzioneTavoloTuiBlackjack(
    AzioneGiocatoreBlackjack Azione,
    string Etichetta,
    string Scorciatoia,
    int Ordine);

internal static class CatalogoAzioniTavoloTuiBlackjack
{
    private static readonly IReadOnlyList<VoceAzioneTavoloTuiBlackjack> Voci = Array.AsReadOnly(
        new VoceAzioneTavoloTuiBlackjack[]
        {
            new(AzioneGiocatoreBlackjack.Hit, "_Carta", "H", 0),
            new(AzioneGiocatoreBlackjack.Stand, "_Stai", "S", 1),
            new(AzioneGiocatoreBlackjack.DoubleDown, "_Raddoppia", "D", 2),
            new(AzioneGiocatoreBlackjack.Split, "S_plit", "P", 3),
            new(AzioneGiocatoreBlackjack.Surrender, "_Resa", "R", 4)
        });

    public static IReadOnlyList<VoceAzioneTavoloTuiBlackjack> Tutte => Voci;

    public static string Descrivi(AzioneGiocatoreBlackjack azione) => azione switch
    {
        AzioneGiocatoreBlackjack.Hit => "HIT / CARTA",
        AzioneGiocatoreBlackjack.Stand => "STAND / STAI",
        AzioneGiocatoreBlackjack.DoubleDown => "DOUBLE DOWN / RADDOPPIA",
        AzioneGiocatoreBlackjack.Split => "SPLIT / DIVIDI",
        AzioneGiocatoreBlackjack.Surrender => "SURRENDER / RESA",
        _ => azione.ToString().ToUpperInvariant()
    };

    public static string CreaSnapshot() => string.Join(
        '\n',
        Voci.Select(voce => $"{voce.Ordine}|{voce.Azione}|{voce.Etichetta}|{voce.Scorciatoia}"));
}
