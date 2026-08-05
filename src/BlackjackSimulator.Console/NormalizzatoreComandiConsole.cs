namespace BlackjackSimulator.ConsoleApp;

internal static class NormalizzatoreComandiConsole
{
    public static string[] Normalizza(string[] args)
    {
        ArgumentNullException.ThrowIfNull(args);
        string[] sottocomando = NormalizzaSottocomando(args);
        return EspandiPreset(sottocomando);
    }

    private static string[] NormalizzaSottocomando(string[] args)
    {
        if (args.Length == 0 || args[0].StartsWith("-", StringComparison.Ordinal))
        {
            return args.ToArray();
        }

        string comando = args[0].ToLowerInvariant();
        string[] resto = args.Skip(1).ToArray();
        return comando switch
        {
            "tui" => Preponi("--tui", resto),
            "gioca" or "play" => Preponi("--gioca", resto),
            "simula" or "simulate" => Preponi("--preset", "sessione-didattica", resto),
            "casino" => Preponi("--casino", resto),
            "report" => NormalizzaReport(resto),
            "confronta" or "compare" => NormalizzaConfronto(resto),
            "preset" => Preponi("--preset", resto),
            "presets" => Preponi("--presets", resto),
            "help" or "aiuto" => NormalizzaAiuto(resto),
            _ => args.ToArray()
        };
    }

    private static string[] NormalizzaReport(string[] resto)
    {
        if (resto.Length == 0)
        {
            throw new ArgumentException("Il sottocomando report richiede una cartella di destinazione.");
        }

        return Preponi("--report", resto[0], resto.Skip(1).ToArray());
    }

    private static string[] NormalizzaConfronto(string[] resto)
    {
        if (resto.Length == 0)
        {
            throw new ArgumentException(
                "Il sottocomando confronta richiede: strategie, conteggio oppure mazzi.");
        }

        string tipo = resto[0].ToLowerInvariant();
        string opzione = tipo switch
        {
            "strategie" or "strategies" => "--confronta",
            "conteggio" or "count" => "--confronta-conteggio",
            "mazzi" or "decks" => "--confronta-mazzi",
            _ => throw new ArgumentException(
                $"Confronto non riconosciuto: {resto[0]}. Usare strategie, conteggio oppure mazzi.")
        };
        return Preponi(opzione, resto.Skip(1).ToArray());
    }

    private static string[] NormalizzaAiuto(string[] resto) => resto.Length == 0
        ? ["--help"]
        : Preponi("--help-argomento", resto[0], resto.Skip(1).ToArray());

    private static string[] EspandiPreset(string[] args)
    {
        var risultato = new List<string>();
        for (int indice = 0; indice < args.Length; indice++)
        {
            string argomento = args[indice];
            if (argomento != "--preset")
            {
                risultato.Add(argomento);
                continue;
            }

            if (indice + 1 >= args.Length)
            {
                throw new ArgumentException("L'opzione --preset richiede il nome del preset.");
            }

            PresetBlackjack preset = CatalogoPresetBlackjack.Trova(args[++indice]);
            risultato.AddRange(preset.Argomenti);
        }

        return risultato.ToArray();
    }

    private static string[] Preponi(string primo, string[] resto) => [primo, .. resto];

    private static string[] Preponi(string primo, string secondo, string[] resto) =>
        [primo, secondo, .. resto];
}
