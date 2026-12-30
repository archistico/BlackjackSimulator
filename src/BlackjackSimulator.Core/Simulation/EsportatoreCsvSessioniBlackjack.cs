using System.Globalization;
using System.Text;

namespace BlackjackSimulator.Core.Simulation;

public static class EsportatoreCsvSessioniBlackjack
{
    private static readonly string[] Intestazioni =
    [
        "strategia_gioco",
        "strategia_puntata",
        "seed",
        "round",
        "mani",
        "vittorie",
        "perdite",
        "push",
        "blackjack",
        "double",
        "split",
        "surrender",
        "mescolamenti",
        "totale_puntato",
        "profitto_giocatore",
        "profitto_banco",
        "rtp",
        "margine_banco",
        "ev_unita",
        "media_round",
        "varianza_round",
        "deviazione_standard_round",
        "errore_standard_round",
        "livello_confidenza",
        "ic_media_inferiore",
        "ic_media_superiore",
        "numero_mazzi",
        "puntata_media",
        "true_count_medio_puntata",
        "true_count_minimo_puntata",
        "true_count_massimo_puntata",
        "round_true_count_positivo",
        "percentuale_round_true_count_positivo",
        "penetrazione_effettiva_media",
        "mescolamenti_anticipati",
        "totale_puntate_iniziali",
        "margine_banco_puntata_iniziale",
        "rimescolamenti_scarti"
    ];

    public static string Esporta(IEnumerable<RisultatoSessioneBlackjack> risultati)
    {
        ArgumentNullException.ThrowIfNull(risultati);
        RisultatoSessioneBlackjack[] elenco = risultati.ToArray();

        var csv = new StringBuilder();
        csv.AppendLine(string.Join(',', Intestazioni));
        foreach (RisultatoSessioneBlackjack risultato in elenco)
        {
            string[] valori =
            [
                Proteggi(risultato.NomeStrategiaGioco),
                Proteggi(risultato.NomeStrategiaPuntata),
                Formatta(risultato.Seed),
                Formatta(risultato.RoundGiocati),
                Formatta(risultato.ManiGiocate),
                Formatta(risultato.Vittorie),
                Formatta(risultato.Perdite),
                Formatta(risultato.Push),
                Formatta(risultato.Blackjack),
                Formatta(risultato.DoubleDown),
                Formatta(risultato.Split),
                Formatta(risultato.Surrender),
                Formatta(risultato.NumeroMescolamenti),
                Formatta(risultato.TotalePuntato),
                Formatta(risultato.ProfittoGiocatore),
                Formatta(risultato.ProfittoBanco),
                Formatta(risultato.Rtp),
                Formatta(risultato.MargineBancoOsservato),
                Formatta(risultato.ValoreAttesoPerUnitaPuntata),
                Formatta(risultato.MediaProfittoPerRound),
                Formatta(risultato.VarianzaProfittoPerRound),
                Formatta(risultato.DeviazioneStandardProfittoPerRound),
                Formatta(risultato.ErroreStandardProfittoPerRound),
                Formatta(risultato.IntervalloConfidenzaMedia.Livello),
                Formatta(risultato.IntervalloConfidenzaMedia.LimiteInferiore),
                Formatta(risultato.IntervalloConfidenzaMedia.LimiteSuperiore),
                Formatta(risultato.NumeroMazzi),
                Formatta(risultato.PuntataMedia),
                Formatta(risultato.TrueCountMedioAllaPuntata),
                Formatta(risultato.TrueCountMinimoAllaPuntata),
                Formatta(risultato.TrueCountMassimoAllaPuntata),
                Formatta(risultato.RoundConTrueCountPositivo),
                Formatta(risultato.PercentualeRoundConTrueCountPositivo),
                risultato.PenetrazioneEffettivaMedia is double penetrazione ? Formatta(penetrazione) : string.Empty,
                Formatta(risultato.MescolamentiAnticipati),
                Formatta(risultato.TotalePuntateIniziali),
                Formatta(risultato.MargineBancoPerPuntataIniziale),
                Formatta(risultato.RimescolamentiScarti)
            ];
            csv.AppendLine(string.Join(',', valori));
        }

        return csv.ToString();
    }

    public static void Scrivi(
        string percorso,
        IEnumerable<RisultatoSessioneBlackjack> risultati)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        File.WriteAllText(percorso, Esporta(risultati), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static string Proteggi(string valore) =>
        valore.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? $"\"{valore.Replace("\"", "\"\"")}\""
            : valore;

    private static string Formatta(int valore) => valore.ToString(CultureInfo.InvariantCulture);

    private static string Formatta(decimal valore) => valore.ToString(CultureInfo.InvariantCulture);

    private static string Formatta(double valore) => valore.ToString("R", CultureInfo.InvariantCulture);
}
