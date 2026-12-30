using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public static class EsportatoreReportDidattico
{
    /// <summary>
    /// Controlla che il report possa essere scritto senza modificare nulla.
    /// Va chiamato prima delle simulazioni, che possono durare a lungo.
    /// </summary>
    public static void VerificaDestinazione(string cartellaDestinazione, bool sovrascrivi = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cartellaDestinazione);
        string cartella = Path.GetFullPath(cartellaDestinazione);
        if (File.Exists(cartella))
        {
            throw new IOException($"Il percorso del report e un file, non una cartella: {cartella}");
        }

        if (!sovrascrivi && Directory.Exists(cartella) && Directory.EnumerateFileSystemEntries(cartella).Any())
        {
            throw new IOException($"La cartella del report non e vuota: {cartella}");
        }
    }

    public static void Scrivi(
        string cartellaDestinazione,
        DatasetReportDidattico dataset,
        bool sovrascrivi = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cartellaDestinazione);
        ArgumentNullException.ThrowIfNull(dataset);
        VerificaDestinazione(cartellaDestinazione, sovrascrivi);
        string cartella = Path.GetFullPath(cartellaDestinazione);
        if (sovrascrivi && Directory.Exists(cartella))
        {
            Directory.Delete(cartella, recursive: true);
        }

        string dati = Path.Combine(cartella, "dati");
        string grafici = Path.Combine(cartella, "grafici");
        Directory.CreateDirectory(dati);
        Directory.CreateDirectory(grafici);
        EsportatoreCsvReportDidattico.Scrivi(dati, dataset);
        File.WriteAllText(Path.Combine(grafici, "andamento_capitale.svg"), GeneratoreGraficiSvg.AndamentoCapitale(dataset.Andamento), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "convergenza.svg"), GeneratoreGraficiSvg.Convergenza(dataset.Andamento), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "distribuzione_sessioni.svg"), GeneratoreGraficiSvg.Distribuzione(dataset.IstogrammaSessioni), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "confronto_strategie.svg"), GeneratoreGraficiSvg.ConfrontoStrategie(dataset.ConfrontoStrategie), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "confronto_conteggio.svg"), GeneratoreGraficiSvg.ConfrontoConteggio(dataset.ConfrontoConteggio), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "confronto_mazzi.svg"), GeneratoreGraficiSvg.ConfrontoMazzi(dataset.ConfrontoNumeroMazzi), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "confronto_penetrazione.svg"), GeneratoreGraficiSvg.ConfrontoPenetrazione(dataset.ConfrontoPenetrazione), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "andamento_casino.svg"), GeneratoreGraficiSvg.AndamentoCasino(dataset.AndamentoCasino), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(grafici, "margini_casino.svg"), GeneratoreGraficiSvg.MarginiCasino(dataset.AnalisiCasino), new UTF8Encoding(false));

        var jsonOptions = new JsonSerializerOptions { WriteIndented = true };
        File.WriteAllText(
            Path.Combine(dati, "report.json"),
            JsonSerializer.Serialize(dataset, jsonOptions),
            new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(cartella, "index.html"), CreaHtml(dataset), new UTF8Encoding(false));
        File.WriteAllText(Path.Combine(cartella, "LEGGIMI.txt"), CreaLeggimi(), new UTF8Encoding(false));
    }

    private static string CreaHtml(DatasetReportDidattico dataset)
    {
        RisultatoSessioneBlackjack principale = dataset.SessionePrincipale;
        string significativita = principale.IntervalloConfidenzaMedia.LimiteInferiore <= 0d &&
                                 principale.IntervalloConfidenzaMedia.LimiteSuperiore >= 0d
            ? "L'intervallo di confidenza include lo zero: il segno osservato non e ancora conclusivo."
            : "L'intervallo di confidenza non include lo zero per questo campione e questa configurazione.";
        var html = new StringBuilder();
        html.AppendLine("<!doctype html><html lang=\"it\"><head><meta charset=\"utf-8\">");
        html.AppendLine("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        html.AppendLine("<title>Blackjack Probability Simulator — Report didattico M8</title>");
        html.AppendLine("<style>body{margin:0;background:#e9eef5;color:#172033;font-family:Segoe UI,Arial,sans-serif}header{background:#172033;color:white;padding:2rem max(4vw,1rem)}main{max-width:1180px;margin:auto;padding:1.4rem}.grid{display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:1rem}.card,section{background:white;border-radius:12px;padding:1rem;box-shadow:0 2px 8px #17203320;margin-bottom:1rem}.metric{font-size:1.55rem;font-weight:700}.note{border-left:5px solid #d97706;background:#fffbeb}.good{border-left:5px solid #0f766e}.chart{width:100%;border:0;min-height:360px}table{width:100%;border-collapse:collapse;font-size:.92rem}th,td{padding:.55rem;border-bottom:1px solid #dbe3ec;text-align:right}th:first-child,td:first-child{text-align:left}code{background:#eef2f7;padding:.15rem .3rem;border-radius:4px}a{color:#0f5b8d}</style></head><body>");
        html.AppendLine("<header><h1>Blackjack Probability Simulator</h1><p>Report didattico M8: probabilita, varianza, conteggio e margine del casino.</p></header><main>");
        html.AppendLine("<div class=\"grid\">");
        Card(html, "Strategia", principale.NomeStrategiaGioco);
        Card(html, "Round", principale.RoundGiocati.ToString("N0", CultureInfo.GetCultureInfo("it-IT")));
        Card(html, "Profitto giocatore", Importo(principale.ProfittoGiocatore));
        Card(html, "RTP osservato", principale.Rtp.ToString("P4", CultureInfo.GetCultureInfo("it-IT")));
        Card(html, "Margine banco per puntata iniziale", principale.MargineBancoPerPuntataIniziale.ToString("P4", CultureInfo.GetCultureInfo("it-IT")));
        Card(html, "Margine banco sul totale puntato", principale.MargineBancoOsservato.ToString("P4", CultureInfo.GetCultureInfo("it-IT")));
        Card(html, "Deviazione standard/round", principale.DeviazioneStandardProfittoPerRound.ToString("0.0000", CultureInfo.GetCultureInfo("it-IT")));
        html.AppendLine("</div>");
        html.AppendLine($"<section class=\"note\"><h2>Come leggere il risultato</h2><p>{H(significativita)}</p><p>Il saldo finale misura anche la fortuna. La qualita delle decisioni verra valutata separatamente nelle milestone CLI e coaching.</p></section>");
        SezioneGrafico(html, "1. Capitale e volatilita", "Ogni oscillazione e reale nel campione, ma non dimostra da sola che una strategia sia vincente.", "grafici/andamento_capitale.svg");
        SezioneGrafico(html, "2. Convergenza e intervallo di confidenza", "La stima tende a stabilizzarsi aumentando i round; le bande mostrano l'incertezza statistica della media.", "grafici/convergenza.svg");
        SezioneGrafico(html, "3. Distribuzione delle sessioni", "Sessioni indipendenti con le stesse regole possono terminare con profitti molto diversi.", "grafici/distribuzione_sessioni.svg");
        SezioneGrafico(html, "4. Confronto delle strategie", "Il confronto usa lo stesso seed e la stessa configurazione; il margine resta una stima Monte Carlo.", "grafici/confronto_strategie.svg");
        SezioneGrafico(html, "5. Conteggio Hi-Lo", "Le deviazioni di gioco e lo spread di puntata sono mostrati separatamente.", "grafici/confronto_conteggio.svg");
        SezioneGrafico(html, "6. Numero di mazzi", "Il numero di mazzi modifica frequenza e ampiezza dei true count, ma un singolo campione puo non essere monotono. Penetrazione effettiva: " +
            string.Join(", ", dataset.ConfrontoNumeroMazzi.Select(r => $"{r.NumeroMazzi} mazzi {Percentuale(r.PenetrazioneEffettivaMedia)}").Distinct()) +
            ". Con pochi mazzi la riserva di sicurezza anticipa il mescolamento.", "grafici/confronto_mazzi.svg");
        SezioneGrafico(html, "7. Penetrazione del sabot", "Una penetrazione maggiore lascia emergere true count piu estremi prima del rimescolamento, ma aumenta anche la dispersione del campione. Penetrazione configurata ed effettiva: " +
            string.Join(", ", dataset.ConfrontoPenetrazione.Select(r => $"{Percentuale(r.Penetrazione)} / {Percentuale(r.Risultato.PenetrazioneEffettivaMedia)}")) + ".", "grafici/confronto_penetrazione.svg");
        SezioneGrafico(html, "8. Profitto cumulativo del casino", "Il casino puo attraversare periodi in perdita pur mantenendo un margine medio positivo nel lungo periodo.", "grafici/andamento_casino.svg");
        SezioneGrafico(html, "9. Casino e side bet", "Gioco principale, assicurazione, Perfect Pairs e 21+3 hanno contabilità separata.", "grafici/margini_casino.svg");
        html.AppendLine("<section><h2>Dati esportati</h2><ul><li><a href=\"dati/andamento.csv\">andamento.csv</a></li><li><a href=\"dati/distribuzione_sessioni.csv\">distribuzione_sessioni.csv</a></li><li><a href=\"dati/confronto_strategie.csv\">confronto_strategie.csv</a></li><li><a href=\"dati/confronto_conteggio.csv\">confronto_conteggio.csv</a></li><li><a href=\"dati/confronto_mazzi.csv\">confronto_mazzi.csv</a></li><li><a href=\"dati/confronto_penetrazione.csv\">confronto_penetrazione.csv</a></li><li><a href=\"dati/andamento_casino.csv\">andamento_casino.csv</a></li><li><a href=\"dati/casino_side_bet.csv\">casino_side_bet.csv</a></li><li><a href=\"dati/report.json\">report.json</a></li></ul></section>");
        html.AppendLine("<section class=\"good\"><h2>Limiti metodologici</h2><p>Questi grafici descrivono simulazioni, non garantiscono vincite future. La strategia base riduce il margine del banco; il conteggio richiede regole, penetrazione e disciplina coerenti. Le side bet sono analizzate come prodotti separati ad alta varianza.</p></section>");
        html.AppendLine("</main></body></html>");
        return html.ToString();
    }

    private static void Card(StringBuilder html, string titolo, string valore) =>
        html.AppendLine($"<div class=\"card\"><div>{H(titolo)}</div><div class=\"metric\">{H(valore)}</div></div>");

    private static void SezioneGrafico(StringBuilder html, string titolo, string testo, string sorgente) =>
        html.AppendLine($"<section><h2>{H(titolo)}</h2><p>{H(testo)}</p><object class=\"chart\" data=\"{H(sorgente)}\" type=\"image/svg+xml\"></object></section>");

    private static string CreaLeggimi() =>
        "Aprire index.html in un browser moderno.\n" +
        "I file SVG sono autonomi e possono essere aperti singolarmente.\n" +
        "I CSV usano virgola come separatore e punto come separatore decimale.\n" +
        "report.json contiene il dataset strutturato completo.\n";

    private static string Importo(decimal valore) =>
        valore.ToString("+0.00;-0.00;0.00", CultureInfo.GetCultureInfo("it-IT"));

    private static string Percentuale(double? valore) =>
        valore?.ToString("P1", CultureInfo.GetCultureInfo("it-IT")) ?? "n.d.";

    private static string H(string valore) => WebUtility.HtmlEncode(valore) ?? string.Empty;
}
