namespace BlackjackSimulator.ConsoleApp;

internal static class AiutoConsole
{
    private static readonly string[] Righe =
    [
        "Blackjack Probability Simulator - M17.4",
        "",
        "USO",
        "  dotnet run --project src/BlackjackSimulator.Console -- [comando|opzioni]",
        "",
        "COMANDI LEGGIBILI",
        "  tui                              Avvia Terminal.Gui",
        "  gioca                            Avvia la partita interattiva assistita",
        "  simula                           Usa il preset sessione-didattica",
        "  confronta <strategie|conteggio|mazzi>",
        "  casino                           Avvia una sessione casino",
        "  report <cartella>                Genera il report didattico",
        "  preset <nome>                    Applica un preset; opzioni successive lo sovrascrivono",
        "  presets                          Elenca i preset disponibili",
        "  help <argomento>                 Aiuto contestuale: tui, gioco, simulazione, confronto, casino, report, preset",
        "",
        "INTERFACCIA",
        "  --tui                            Avvia tavolo e dashboard Terminal.Gui nativi",
        "  --help, -h                       Mostra questo aiuto",
        "  --presets                        Elenca i preset didattici",
        "  --preset <nome>                  Applica un preset mantenendo le opzioni legacy",
        "",
        "MODALITA PRINCIPALI",
        "  --gioca, --play                  Partita interattiva assistita",
        "  --casino                         Tavolo condiviso e risultato del casino",
        "  --round <numero>                 Sessione Monte Carlo. Default: 1",
        "  --confronta                      Confronta casuale, ingenua e base",
        "  --confronta-conteggio            Base/fissa, Hi-Lo/fissa e Hi-Lo/spread",
        "  --confronta-mazzi                Confronta Hi-Lo su 1, 2, 4, 6 e 8 mazzi",
        "  --report <cartella>              Genera report HTML, SVG, CSV e JSON",
        "",
        "SABOT E REGOLE",
        "  --mazzi <1-8>                    Default: 6",
        "  --jolly <numero>                 Deve essere 0",
        "  --penetrazione <0-1>             Default: 0.75",
        "  --seed <numero>                  Seed riproducibile",
        "  --pagamento-blackjack <numero>   1.5 equivale a 3:2",
        "  --banco-pesca-soft17             Attiva H17",
        "  --no-double                      Disabilita Double Down",
        "  --no-split                       Disabilita Split",
        "  --resa                           Attiva la resa tardiva",
        "  --max-mani <2-8>                 Default: 4",
        "",
        "GIOCATORE E STRATEGIA",
        "  --saldo <importo>                Default: 100",
        "  --puntata <importo>              Default: 10",
        "  --strategia <base|ingenua|casuale|conteggio>",
        "  --spread-max <1-100>             Unita massime Hi-Lo. Default: 8",
        "  --confidenza <0-1>               Default: 0.95",
        "  --carte <numero>                 Anteprima finale. Default: 5",
        "",
        "PARTITA INTERATTIVA E VALUTAZIONE",
        "  --max-round-partita <numero>     Limite facoltativo della partita",
        "  --trascrizione <file.json>       Esporta la trascrizione strutturata",
        "  --valutazione-json <file.json>   Esporta la valutazione",
        "  --valutazione-csv <file.csv>     Esporta decisioni e riepilogo",
        "  --allenamento-errori             Ripropone soltanto le situazioni errate",
        "  --max-esercizi <1-100>           Default: 10",
        "",
        "CASINO, SIDE BET ED ESPORTAZIONE",
        "  --giocatori <1-7>                Postazioni del tavolo. Default: 3",
        "  --assicurazione <mai|sempre|conteggio>",
        "  --perfect-pairs <importo>        Puntata side bet per giocatore",
        "  --ventuno-piu-tre <importo>      Puntata 21+3 per giocatore",
        "  --csv <percorso>                 Esporta il riepilogo attivo",
        "  --sessioni-report <2-10000>      Default: 100",
        "  --round-sessione-report <n>      Default: 1000",
        "  --punti-report <10-10000>        Default: 500",
        "",
        "ESEMPI PRONTI",
        "  dotnet run --project src/BlackjackSimulator.Console -- tui",
        "  dotnet run --project src/BlackjackSimulator.Console -- preset confronto-conteggio --round 2500",
        "  dotnet run --project src/BlackjackSimulator.Console -- confronta mazzi --round 5000 --seed 42",
        "  dotnet run --project src/BlackjackSimulator.Console -- report blackjack-report --round 10000"
    ];

    public static IReadOnlyList<string> CreaRighe() => Righe;

    public static string CreaTesto(string separatoreRiga) =>
        string.Join(separatoreRiga, Righe);

    public static string CreaTestoArgomento(string argomento, string separatoreRiga)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(argomento);
        string[] righe = argomento.ToLowerInvariant() switch
        {
            "tui" =>
            [
                "AIUTO TUI",
                "  Avvio: tui oppure --tui",
                "  Richiede terminale interattivo, input/output non reindirizzati e almeno 90x34 caratteri.",
                "  Ctrl+P partita, Ctrl+S dashboard, Ctrl+R preset, F1 aiuto, Ctrl+Q uscita."
            ],
            "gioco" or "gioca" or "play" =>
            [
                "AIUTO GIOCO",
                "  Avvio: gioca oppure --gioca",
                "  Preset: preset gioco-assistito",
                "  Trascrizione, valutazione e allenamento errori restano disponibili con le opzioni legacy."
            ],
            "simulazione" or "simula" or "simulate" =>
            [
                "AIUTO SIMULAZIONE",
                "  Avvio rapido: simula",
                "  Preset: sessione-rapida oppure sessione-didattica",
                "  Le opzioni scritte dopo il preset sovrascrivono i valori predefiniti."
            ],
            "confronto" or "confronta" or "compare" =>
            [
                "AIUTO CONFRONTO",
                "  confronta strategie",
                "  confronta conteggio",
                "  confronta mazzi",
                "  Aggiungere --round, --seed, --puntata o --spread-max per personalizzare."
            ],
            "casino" =>
            [
                "AIUTO CASINO",
                "  Avvio: casino oppure --casino",
                "  Preset: preset casino-side-bet",
                "  Assicurazione: mai, sempre o conteggio; side bet configurabili separatamente."
            ],
            "report" =>
            [
                "AIUTO REPORT",
                "  report <cartella>",
                "  Preset: preset report-didattico",
                "  Il preset usa blackjack-report; un successivo --report cambia la destinazione."
            ],
            "preset" or "presets" =>
            [
                "AIUTO PRESET",
                "  presets oppure --presets per l'elenco",
                "  preset <nome> oppure --preset <nome> per applicarlo",
                "  Le opzioni successive hanno precedenza sui valori del preset."
            ],
            _ => throw new ArgumentException(
                $"Argomento di aiuto non riconosciuto: {argomento}. Usare tui, gioco, simulazione, confronto, casino, report oppure preset.")
        };
        return string.Join(separatoreRiga, righe);
    }

    public static string CreaRiepilogoTui() =>
        "Avvio TUI: tui oppure --tui\n" +
        "Partita assistita: gioca oppure --gioca\n" +
        "Preset TUI: Ctrl+R o menu Applicazione > Preset didattici\n" +
        "Dashboard: sessione, confronti, casino ed esportazione CSV\n" +
        "Aiuto contestuale: help <argomento>\n\n" +
        "Usare --help fuori dalla TUI per l'elenco completo.";
}
