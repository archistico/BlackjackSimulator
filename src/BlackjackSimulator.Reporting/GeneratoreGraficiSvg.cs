using System.Globalization;
using System.Net;
using System.Text;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public static class GeneratoreGraficiSvg
{
    private const int Larghezza = 1000;
    private const int Altezza = 500;
    private const int MargineSinistro = 84;
    private const int MargineDestro = 28;
    private const int MargineSuperiore = 58;
    private const int MargineInferiore = 66;

    public static string AndamentoCapitale(IReadOnlyList<CampioneRoundBlackjack> campioni) =>
        CreaGraficoLinee(
            "Andamento cumulativo del giocatore",
            "Round",
            "Profitto cumulativo",
            campioni.Select(c => (X: (double)c.IndiceRound, Y: (double)c.ProfittoCumulativo)).ToArray(),
            null,
            null,
            "Profitto");

    public static string Convergenza(IReadOnlyList<CampioneRoundBlackjack> campioni) =>
        CreaGraficoLinee(
            "Convergenza della media per round e intervallo di confidenza",
            "Round",
            "Profitto medio per round",
            campioni.Select(c => (X: (double)c.IndiceRound, Y: c.MediaProfittoPerRound)).ToArray(),
            campioni.Select(c => (X: (double)c.IndiceRound, Y: c.IntervalloConfidenzaMedia.LimiteInferiore)).ToArray(),
            campioni.Select(c => (X: (double)c.IndiceRound, Y: c.IntervalloConfidenzaMedia.LimiteSuperiore)).ToArray(),
            "Media");

    public static string Distribuzione(IReadOnlyList<IntervalloIstogramma> intervalli) =>
        CreaBarre(
            "Distribuzione del profitto tra sessioni indipendenti",
            intervalli.Select(i => $"{N(i.LimiteInferiore)}…{N(i.LimiteSuperiore)}").ToArray(),
            intervalli.Select(i => (double)i.Frequenza).ToArray(),
            "Frequenza");

    public static string ConfrontoStrategie(IReadOnlyList<RisultatoSessioneBlackjack> risultati) =>
        CreaBarre(
            "Margine osservato del banco per strategia",
            risultati.Select(r => r.NomeStrategiaGioco).ToArray(),
            risultati.Select(r => r.MargineBancoOsservato * 100d).ToArray(),
            "Margine banco sul totale puntato (%)");

    public static string ConfrontoConteggio(IReadOnlyList<RisultatoSessioneBlackjack> risultati) =>
        CreaBarre(
            "Effetto di conteggio e spread",
            risultati.Select(r => $"{r.NomeStrategiaGioco} / {r.NomeStrategiaPuntata}").ToArray(),
            risultati.Select(r => r.ValoreAttesoPerUnitaPuntata * 100d).ToArray(),
            "Rendimento osservato per 100 unita puntate");

    public static string ConfrontoMazzi(IReadOnlyList<RisultatoSessioneBlackjack> risultati) =>
        CreaBarre(
            "Confronto Hi-Lo al variare dei mazzi",
            risultati.Select(r => $"{r.NumeroMazzi} mazzi").ToArray(),
            risultati.Select(r => r.MargineBancoOsservato * 100d).ToArray(),
            "Margine banco sul totale puntato (%)");

    public static string AndamentoCasino(IReadOnlyList<CampioneRoundCasinoBlackjack> campioni) =>
        CreaGraficoLinee(
            "Andamento cumulativo del profitto del casino",
            "Round",
            "Profitto casino cumulativo",
            campioni.Select(c => (X: (double)c.IndiceRound, Y: (double)c.ProfittoCasinoCumulativo)).ToArray(),
            null,
            null,
            "Profitto casino");

    public static string ConfrontoPenetrazione(IReadOnlyList<RisultatoConfrontoPenetrazione> risultati) =>
        CreaBarre(
            "Effetto della penetrazione del sabot",
            risultati.Select(r => $"{N(r.Penetrazione * 100d)}%").ToArray(),
            risultati.Select(r => r.Risultato.MargineBancoOsservato * 100d).ToArray(),
            "Margine banco sul totale puntato (%)");

    public static string MarginiCasino(RisultatoSessioneCasinoBlackjack risultato)
    {
        CategoriaPuntataCasinoBlackjack[] categorie = Enum.GetValues<CategoriaPuntataCasinoBlackjack>();
        return CreaBarre(
            "Margine osservato del casino per categoria",
            categorie.Select(NomeCategoria).ToArray(),
            categorie.Select(categoria => risultato.Margine(categoria) * 100d).ToArray(),
            "Margine casino sul totale puntato (%)");
    }

    private static string CreaGraficoLinee(
        string titolo,
        string etichettaX,
        string etichettaY,
        IReadOnlyList<(double X, double Y)> principale,
        IReadOnlyList<(double X, double Y)>? inferiore,
        IReadOnlyList<(double X, double Y)>? superiore,
        string legenda)
    {
        if (principale.Count == 0)
        {
            throw new ArgumentException("La serie principale non puo essere vuota.", nameof(principale));
        }

        IEnumerable<(double X, double Y)> tutte = principale;
        if (inferiore is not null) tutte = tutte.Concat(inferiore);
        if (superiore is not null) tutte = tutte.Concat(superiore);
        (double minX, double maxX, double minY, double maxY) = Estremi(tutte);
        var svg = IniziaSvg(titolo);
        DisegnaAssi(svg, minX, maxX, minY, maxY, etichettaX, etichettaY);

        if (inferiore is not null && superiore is not null && inferiore.Count == superiore.Count)
        {
            string area = string.Join(" ", superiore.Select(p => Punto(p.X, p.Y, minX, maxX, minY, maxY))
                .Concat(inferiore.Reverse().Select(p => Punto(p.X, p.Y, minX, maxX, minY, maxY))));
            svg.AppendLine($"<polygon points=\"{area}\" fill=\"#93c5fd\" fill-opacity=\"0.32\" stroke=\"none\" />");
            svg.AppendLine(Polilinea(inferiore, minX, maxX, minY, maxY, "#60a5fa", "2", "6 5"));
            svg.AppendLine(Polilinea(superiore, minX, maxX, minY, maxY, "#60a5fa", "2", "6 5"));
        }

        svg.AppendLine(Polilinea(principale, minX, maxX, minY, maxY, "#0f766e", "3", null));
        svg.AppendLine($"<text x=\"{MargineSinistro + 12}\" y=\"{MargineSuperiore + 20}\" class=\"legend\">{WebUtility.HtmlEncode(legenda)}</text>");
        return TerminaSvg(svg);
    }

    private static string CreaBarre(
        string titolo,
        IReadOnlyList<string> etichette,
        IReadOnlyList<double> valori,
        string etichettaY)
    {
        if (etichette.Count == 0 || etichette.Count != valori.Count)
        {
            throw new ArgumentException("Etichette e valori devono avere la stessa dimensione non nulla.");
        }

        double minimo = Math.Min(0d, valori.Min());
        double massimo = Math.Max(0d, valori.Max());
        EspandiIntervallo(ref minimo, ref massimo);
        var svg = IniziaSvg(titolo);
        DisegnaAssi(svg, 0d, etichette.Count, minimo, massimo, "", etichettaY, mostraTaccheX: false);
        double area = Larghezza - MargineSinistro - MargineDestro;
        double larghezzaCella = area / etichette.Count;
        double zeroY = ScalaY(0d, minimo, massimo);

        for (int indice = 0; indice < valori.Count; indice++)
        {
            double valoreY = ScalaY(valori[indice], minimo, massimo);
            double x = MargineSinistro + (indice * larghezzaCella) + (larghezzaCella * 0.14d);
            double y = Math.Min(zeroY, valoreY);
            double altezza = Math.Max(1d, Math.Abs(zeroY - valoreY));
            double larghezza = larghezzaCella * 0.72d;
            string classe = valori[indice] >= 0d ? "bar-positive" : "bar-negative";
            svg.AppendLine($"<rect x=\"{N(x)}\" y=\"{N(y)}\" width=\"{N(larghezza)}\" height=\"{N(altezza)}\" class=\"{classe}\" />");
            svg.AppendLine($"<text x=\"{N(x + larghezza / 2d)}\" y=\"{N(Math.Max(MargineSuperiore + 12, y - 7))}\" text-anchor=\"middle\" class=\"value\">{N(valori[indice])}</text>");
            double labelY = Altezza - MargineInferiore + 18;
            svg.AppendLine($"<text x=\"{N(x + larghezza / 2d)}\" y=\"{N(labelY)}\" text-anchor=\"middle\" class=\"category\">{WebUtility.HtmlEncode(Abbrevia(etichette[indice], 24))}</text>");
        }

        return TerminaSvg(svg);
    }

    private static StringBuilder IniziaSvg(string titolo)
    {
        var svg = new StringBuilder();
        svg.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {Larghezza} {Altezza}\" role=\"img\" aria-label=\"{WebUtility.HtmlEncode(titolo)}\">");
        svg.AppendLine("<style>text{font-family:Segoe UI,Arial,sans-serif;fill:#172033}.title{font-size:22px;font-weight:700}.axis{stroke:#334155;stroke-width:1.4}.grid{stroke:#cbd5e1;stroke-width:1}.tick{font-size:12px}.label{font-size:14px;font-weight:600}.legend{font-size:13px}.value{font-size:11px;font-weight:600}.category{font-size:10px}.bar-positive{fill:#0f766e}.bar-negative{fill:#b91c1c}</style>");
        svg.AppendLine("<rect width=\"100%\" height=\"100%\" fill=\"#f8fafc\" rx=\"12\" />");
        svg.AppendLine($"<text x=\"{Larghezza / 2}\" y=\"32\" text-anchor=\"middle\" class=\"title\">{WebUtility.HtmlEncode(titolo)}</text>");
        return svg;
    }

    private static string TerminaSvg(StringBuilder svg)
    {
        svg.AppendLine("</svg>");
        return svg.ToString();
    }

    private static void DisegnaAssi(
        StringBuilder svg,
        double minX,
        double maxX,
        double minY,
        double maxY,
        string etichettaX,
        string etichettaY,
        bool mostraTaccheX = true)
    {
        for (int indice = 0; indice <= 5; indice++)
        {
            double frazione = indice / 5d;
            double y = MargineSuperiore + ((Altezza - MargineSuperiore - MargineInferiore) * frazione);
            double valore = maxY - ((maxY - minY) * frazione);
            svg.AppendLine($"<line x1=\"{MargineSinistro}\" y1=\"{N(y)}\" x2=\"{Larghezza - MargineDestro}\" y2=\"{N(y)}\" class=\"grid\" />");
            svg.AppendLine($"<text x=\"{MargineSinistro - 10}\" y=\"{N(y + 4)}\" text-anchor=\"end\" class=\"tick\">{N(valore)}</text>");
        }

        if (mostraTaccheX)
        {
            for (int indice = 0; indice <= 5; indice++)
            {
                double frazione = indice / 5d;
                double x = MargineSinistro + ((Larghezza - MargineSinistro - MargineDestro) * frazione);
                double valore = minX + ((maxX - minX) * frazione);
                svg.AppendLine($"<text x=\"{N(x)}\" y=\"{Altezza - MargineInferiore + 20}\" text-anchor=\"middle\" class=\"tick\">{N(valore)}</text>");
            }
        }

        svg.AppendLine($"<line x1=\"{MargineSinistro}\" y1=\"{MargineSuperiore}\" x2=\"{MargineSinistro}\" y2=\"{Altezza - MargineInferiore}\" class=\"axis\" />");
        svg.AppendLine($"<line x1=\"{MargineSinistro}\" y1=\"{Altezza - MargineInferiore}\" x2=\"{Larghezza - MargineDestro}\" y2=\"{Altezza - MargineInferiore}\" class=\"axis\" />");
        if (!string.IsNullOrEmpty(etichettaX))
        {
            svg.AppendLine($"<text x=\"{Larghezza / 2}\" y=\"{Altezza - 12}\" text-anchor=\"middle\" class=\"label\">{WebUtility.HtmlEncode(etichettaX)}</text>");
        }
        svg.AppendLine($"<text x=\"18\" y=\"{Altezza / 2}\" text-anchor=\"middle\" transform=\"rotate(-90 18 {Altezza / 2})\" class=\"label\">{WebUtility.HtmlEncode(etichettaY)}</text>");
    }

    private static string Polilinea(
        IReadOnlyList<(double X, double Y)> punti,
        double minX,
        double maxX,
        double minY,
        double maxY,
        string colore,
        string spessore,
        string? tratteggio)
    {
        string coordinate = string.Join(" ", punti.Select(p => Punto(p.X, p.Y, minX, maxX, minY, maxY)));
        string dash = tratteggio is null ? string.Empty : $" stroke-dasharray=\"{tratteggio}\"";
        return $"<polyline points=\"{coordinate}\" fill=\"none\" stroke=\"{colore}\" stroke-width=\"{spessore}\" stroke-linejoin=\"round\" stroke-linecap=\"round\"{dash} />";
    }

    private static string Punto(double x, double y, double minX, double maxX, double minY, double maxY) =>
        $"{N(ScalaX(x, minX, maxX))},{N(ScalaY(y, minY, maxY))}";

    private static double ScalaX(double valore, double minimo, double massimo) =>
        MargineSinistro + ((valore - minimo) / (massimo - minimo) * (Larghezza - MargineSinistro - MargineDestro));

    private static double ScalaY(double valore, double minimo, double massimo) =>
        Altezza - MargineInferiore - ((valore - minimo) / (massimo - minimo) * (Altezza - MargineSuperiore - MargineInferiore));

    private static (double MinX, double MaxX, double MinY, double MaxY) Estremi(
        IEnumerable<(double X, double Y)> punti)
    {
        (double X, double Y)[] elenco = punti.ToArray();
        double minX = elenco.Min(p => p.X);
        double maxX = elenco.Max(p => p.X);
        double minY = Math.Min(0d, elenco.Min(p => p.Y));
        double maxY = Math.Max(0d, elenco.Max(p => p.Y));
        EspandiIntervallo(ref minX, ref maxX);
        EspandiIntervallo(ref minY, ref maxY);
        return (minX, maxX, minY, maxY);
    }

    private static void EspandiIntervallo(ref double minimo, ref double massimo)
    {
        if (minimo == massimo)
        {
            double delta = Math.Max(1d, Math.Abs(minimo) * 0.1d);
            minimo -= delta;
            massimo += delta;
            return;
        }

        double margine = (massimo - minimo) * 0.08d;
        minimo -= margine;
        massimo += margine;
    }

    private static string NomeCategoria(CategoriaPuntataCasinoBlackjack categoria) =>
        categoria switch
        {
            CategoriaPuntataCasinoBlackjack.Principale => "Gioco principale",
            CategoriaPuntataCasinoBlackjack.Assicurazione => "Assicurazione",
            CategoriaPuntataCasinoBlackjack.PerfectPairs => "Perfect Pairs",
            CategoriaPuntataCasinoBlackjack.VentunoPiuTre => "21+3",
            _ => categoria.ToString()
        };

    private static string Abbrevia(string testo, int massimo) =>
        testo.Length <= massimo ? testo : $"{testo[..(massimo - 1)]}…";

    private static string N(double valore) => valore.ToString("0.###", CultureInfo.InvariantCulture);
}
