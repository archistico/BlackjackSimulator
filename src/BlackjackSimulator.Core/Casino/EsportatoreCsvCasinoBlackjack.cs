using System.Globalization;
using System.Text;

namespace BlackjackSimulator.Core.Casino;

public static class EsportatoreCsvCasinoBlackjack
{
    private static readonly string[] Intestazioni =
    [
        "ambito", "giocatore", "strategia_gioco", "strategia_puntata", "strategia_assicurazione",
        "seed", "mazzi", "round", "mani", "totale_puntato", "restituzione", "profitto_casino", "rtp",
        "puntato_principale", "profitto_casino_principale", "margine_principale",
        "puntato_assicurazione", "profitto_casino_assicurazione", "margine_assicurazione",
        "puntato_perfect_pairs", "profitto_casino_perfect_pairs", "margine_perfect_pairs",
        "puntato_21_piu_3", "profitto_casino_21_piu_3", "margine_21_piu_3",
        "media_profitto_casino_round", "deviazione_standard_round", "errore_standard_round",
        "livello_confidenza", "ic_media_inferiore", "ic_media_superiore", "true_count_medio_puntata",
        "penetrazione_effettiva_media", "mescolamenti_anticipati",
        "totale_puntate_iniziali", "margine_principale_puntata_iniziale",
        "rimescolamenti_scarti"
    ];

    public static string Esporta(RisultatoSessioneCasinoBlackjack risultato)
    {
        ArgumentNullException.ThrowIfNull(risultato);
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(',', Intestazioni));
        csv.AppendLine(RigaAggregata(risultato));
        foreach (RisultatoGiocatoreCasinoBlackjack giocatore in risultato.Giocatori)
        {
            csv.AppendLine(RigaGiocatore(risultato, giocatore));
        }

        return csv.ToString();
    }

    public static void Scrivi(string percorso, RisultatoSessioneCasinoBlackjack risultato)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        File.WriteAllText(percorso, Esporta(risultato), new UTF8Encoding(false));
    }

    private static string RigaAggregata(RisultatoSessioneCasinoBlackjack r)
    {
        string[] valori =
        [
            "casino", "TOTALE", string.Empty, string.Empty, string.Empty,
            F(r.Seed), F(r.NumeroMazzi), F(r.RoundGiocati), F(r.Giocatori.Sum(g => g.ManiGiocate)),
            F(r.TotalePuntato), F(r.RestituzioneTotale), F(r.ProfittoCasino), F(r.RtpComplessivo),
            F(r.PuntatoPrincipale), F(r.PuntatoPrincipale - r.RestituitoPrincipale), F(r.Margine(CategoriaPuntataCasinoBlackjack.Principale)),
            F(r.PuntatoAssicurazione), F(r.PuntatoAssicurazione - r.RestituitoAssicurazione), F(r.Margine(CategoriaPuntataCasinoBlackjack.Assicurazione)),
            F(r.PuntatoPerfectPairs), F(r.PuntatoPerfectPairs - r.RestituitoPerfectPairs), F(r.Margine(CategoriaPuntataCasinoBlackjack.PerfectPairs)),
            F(r.PuntatoVentunoPiuTre), F(r.PuntatoVentunoPiuTre - r.RestituitoVentunoPiuTre), F(r.Margine(CategoriaPuntataCasinoBlackjack.VentunoPiuTre)),
            F(r.MediaProfittoCasinoPerRound), F(r.DeviazioneStandardProfittoCasinoPerRound), F(r.ErroreStandardProfittoCasinoPerRound),
            F(r.IntervalloConfidenzaMedia.Livello), F(r.IntervalloConfidenzaMedia.LimiteInferiore), F(r.IntervalloConfidenzaMedia.LimiteSuperiore),
            F(r.TrueCountMedioAllaPuntata), F(r.PenetrazioneEffettivaMedia), F(r.MescolamentiAnticipati),
            F(r.TotalePuntateIniziali), F(r.MarginePrincipalePerPuntataIniziale), F(r.RimescolamentiScarti)
        ];
        return string.Join(',', valori.Select(Proteggi));
    }

    private static string RigaGiocatore(
        RisultatoSessioneCasinoBlackjack sessione,
        RisultatoGiocatoreCasinoBlackjack g)
    {
        double marginePrincipale = Margine(g.PuntatoPrincipale, g.RestituitoPrincipale);
        double margineAssicurazione = Margine(g.PuntatoAssicurazione, g.RestituitoAssicurazione);
        double marginePerfectPairs = Margine(g.PuntatoPerfectPairs, g.RestituitoPerfectPairs);
        double margineVentunoPiuTre = Margine(g.PuntatoVentunoPiuTre, g.RestituitoVentunoPiuTre);
        string[] valori =
        [
            "giocatore", g.Nome, g.StrategiaGioco, g.StrategiaPuntata, g.StrategiaAssicurazione,
            F(sessione.Seed), F(sessione.NumeroMazzi), F(g.RoundGiocati), F(g.ManiGiocate),
            F(g.TotalePuntato), F(g.RestituzioneTotale), F(g.ProfittoCasino), F(g.Rtp),
            F(g.PuntatoPrincipale), F(g.PuntatoPrincipale - g.RestituitoPrincipale), F(marginePrincipale),
            F(g.PuntatoAssicurazione), F(g.PuntatoAssicurazione - g.RestituitoAssicurazione), F(margineAssicurazione),
            F(g.PuntatoPerfectPairs), F(g.PuntatoPerfectPairs - g.RestituitoPerfectPairs), F(marginePerfectPairs),
            F(g.PuntatoVentunoPiuTre), F(g.PuntatoVentunoPiuTre - g.RestituitoVentunoPiuTre), F(margineVentunoPiuTre),
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty, string.Empty,
            string.Empty, string.Empty, string.Empty, string.Empty, string.Empty
        ];
        return string.Join(',', valori.Select(Proteggi));
    }

    private static double Margine(decimal puntato, decimal restituito) =>
        puntato == 0m ? 0d : (double)((puntato - restituito) / puntato);

    private static string Proteggi(string valore) =>
        valore.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{valore.Replace("\"", "\"\"")}\""
            : valore;

    private static string F(int valore) => valore.ToString(CultureInfo.InvariantCulture);
    private static string F(decimal valore) => valore.ToString(CultureInfo.InvariantCulture);
    private static string F(double? valore) => valore is double presente ? F(presente) : string.Empty;
    private static string F(double valore) => valore.ToString("R", CultureInfo.InvariantCulture);
}
