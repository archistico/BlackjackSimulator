namespace BlackjackSimulator.ConsoleApp;

internal enum ProfiloDimensioniTuiBlackjack
{
    NonSupportato,
    Compatto,
    Completo
}

internal enum CaricoSimulazioneTuiBlackjack
{
    Ordinario,
    Significativo,
    Elevato
}

internal sealed record VoceCompatibilitaUxTuiBlackjack(
    string Ambiente,
    string Avvio,
    string Stato,
    string VerificaManuale);

internal static class CompatibilitaUxTuiBlackjack
{
    public const int LarghezzaMinima = 90;
    public const int AltezzaMinima = 34;
    public const int LarghezzaCompleta = 120;
    public const int AltezzaCompleta = 40;

    private static readonly IReadOnlyList<VoceCompatibilitaUxTuiBlackjack> Ambienti = Array.AsReadOnly(
        new VoceCompatibilitaUxTuiBlackjack[]
        {
            new("Windows Terminal", "PowerShell 7 / Windows PowerShell", "Contratto supportato", "Da validare manualmente"),
            new("Visual Studio 2022", "Terminale integrato", "Contratto supportato", "Da validare manualmente"),
            new("Console esterna", "dotnet run -- --tui", "Contratto supportato", "Da validare manualmente"),
            new("Linux", "Terminale UTF-8 interattivo", "Contratto supportato", "Da validare manualmente"),
            new("macOS", "Terminale UTF-8 interattivo", "Contratto supportato", "Da validare manualmente"),
            new("Input/output reindirizzati", "pipe, file o CI", "Non supportato", "Rifiuto automatico")
        });

    public static IReadOnlyList<VoceCompatibilitaUxTuiBlackjack> Matrice => Ambienti;

    public static ProfiloDimensioniTuiBlackjack ValutaDimensioni(int larghezza, int altezza)
    {
        if (larghezza < LarghezzaMinima || altezza < AltezzaMinima)
        {
            return ProfiloDimensioniTuiBlackjack.NonSupportato;
        }

        return larghezza >= LarghezzaCompleta && altezza >= AltezzaCompleta
            ? ProfiloDimensioniTuiBlackjack.Completo
            : ProfiloDimensioniTuiBlackjack.Compatto;
    }

    public static string CreaMessaggioDimensioni(int larghezza, int altezza) =>
        $"Dimensioni terminale: {larghezza}x{altezza}. Minimo richiesto: {LarghezzaMinima}x{AltezzaMinima}.";

    public static CaricoSimulazioneTuiBlackjack ClassificaCarico(
        TipoDashboardTuiBlackjack tipo,
        int numeroRound,
        int numeroGiocatori)
    {
        if (numeroRound <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroRound));
        }

        if (numeroGiocatori <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroGiocatori));
        }

        long moltiplicatore = tipo switch
        {
            TipoDashboardTuiBlackjack.Sessione => 1,
            TipoDashboardTuiBlackjack.ConfrontoStrategie => 3,
            TipoDashboardTuiBlackjack.ConfrontoConteggio => 3,
            TipoDashboardTuiBlackjack.ConfrontoNumeroMazzi => 5,
            TipoDashboardTuiBlackjack.Casino => numeroGiocatori,
            _ => throw new ArgumentOutOfRangeException(nameof(tipo))
        };
        long lavoro = checked((long)numeroRound * moltiplicatore);
        return lavoro switch
        {
            <= 25_000 => CaricoSimulazioneTuiBlackjack.Ordinario,
            <= 250_000 => CaricoSimulazioneTuiBlackjack.Significativo,
            _ => CaricoSimulazioneTuiBlackjack.Elevato
        };
    }

    public static string CreaAvvisoEsecuzione(ConfigurazioneDashboardTuiBlackjack configurazione)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        CaricoSimulazioneTuiBlackjack carico = ClassificaCarico(
            configurazione.Tipo,
            configurazione.NumeroRound,
            configurazione.NumeroGiocatori);
        string nota = carico switch
        {
            CaricoSimulazioneTuiBlackjack.Ordinario => "Carico ordinario.",
            CaricoSimulazioneTuiBlackjack.Significativo => "Carico significativo: la TUI resta occupata fino al completamento.",
            CaricoSimulazioneTuiBlackjack.Elevato => "Carico elevato: ridurre i round per una verifica esplorativa.",
            _ => throw new ArgumentOutOfRangeException(nameof(carico))
        };
        return "La simulazione usa sincronicamente i motori gia validati.\n" + nota;
    }

    public static string CreaSnapshot() => string.Join(
        '\n',
        Ambienti.Select(voce =>
            $"{voce.Ambiente}|{voce.Avvio}|{voce.Stato}|{voce.VerificaManuale}"));
}
