using System.Globalization;
using System.Text;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public static class EsportatoreCsvReportDidattico
{
    public static void Scrivi(string cartellaDati, DatasetReportDidattico dataset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cartellaDati);
        ArgumentNullException.ThrowIfNull(dataset);
        Directory.CreateDirectory(cartellaDati);
        ScriviAndamento(Path.Combine(cartellaDati, "andamento.csv"), dataset.Andamento);
        ScriviDistribuzione(Path.Combine(cartellaDati, "distribuzione_sessioni.csv"), dataset.DistribuzioneSessioni);
        ScriviConfronto(Path.Combine(cartellaDati, "confronto_strategie.csv"), dataset.ConfrontoStrategie);
        ScriviConfronto(Path.Combine(cartellaDati, "confronto_conteggio.csv"), dataset.ConfrontoConteggio);
        ScriviConfronto(Path.Combine(cartellaDati, "confronto_mazzi.csv"), dataset.ConfrontoNumeroMazzi);
        ScriviPenetrazione(Path.Combine(cartellaDati, "confronto_penetrazione.csv"), dataset.ConfrontoPenetrazione);
        ScriviAndamentoCasino(Path.Combine(cartellaDati, "andamento_casino.csv"), dataset.AndamentoCasino);
        ScriviCasino(Path.Combine(cartellaDati, "casino_side_bet.csv"), dataset.AnalisiCasino);
    }

    private static void ScriviAndamento(string percorso, IEnumerable<CampioneRoundBlackjack> campioni)
    {
        var righe = new List<string>
        {
            "round,puntata_round,profitto_round,profitto_cumulativo,totale_puntato,rtp,margine_banco,media_profitto_round,ic_inferiore,ic_superiore,running_count,true_count,carte_rimanenti"
        };
        righe.AddRange(campioni.Select(campione => string.Join(",",
            I(campione.IndiceRound),
            D(campione.PuntataRound),
            D(campione.ProfittoRound),
            D(campione.ProfittoCumulativo),
            D(campione.TotalePuntatoCumulativo),
            F(campione.RtpCumulativo),
            F(campione.MargineBancoCumulativo),
            F(campione.MediaProfittoPerRound),
            F(campione.IntervalloConfidenzaMedia.LimiteInferiore),
            F(campione.IntervalloConfidenzaMedia.LimiteSuperiore),
            I(campione.ConteggioAllaPuntata.RunningCount),
            F(campione.ConteggioAllaPuntata.TrueCount),
            I(campione.CarteRimanenti))));
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }

    private static void ScriviDistribuzione(
        string percorso,
        IEnumerable<RisultatoDistribuzioneSessione> risultati)
    {
        var righe = new List<string> { "sessione,seed,profitto_giocatore,rtp,margine_banco,media_profitto_round" };
        righe.AddRange(risultati.Select(risultato => string.Join(",",
            I(risultato.NumeroSessione), I(risultato.Seed), D(risultato.ProfittoGiocatore),
            F(risultato.Rtp), F(risultato.MargineBanco), F(risultato.MediaProfittoPerRound))));
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }

    private static void ScriviConfronto(
        string percorso,
        IEnumerable<RisultatoSessioneBlackjack> risultati)
    {
        var righe = new List<string>
        {
            "strategia,puntata,mazzi,round,profitto_giocatore,totale_puntato,rtp,margine_banco,deviazione_standard,ic_inferiore,ic_superiore,penetrazione_effettiva,margine_banco_puntata_iniziale"
        };
        righe.AddRange(risultati.Select(risultato => string.Join(",",
            C(risultato.NomeStrategiaGioco), C(risultato.NomeStrategiaPuntata), I(risultato.NumeroMazzi),
            I(risultato.RoundGiocati), D(risultato.ProfittoGiocatore), D(risultato.TotalePuntato),
            F(risultato.Rtp), F(risultato.MargineBancoOsservato),
            F(risultato.DeviazioneStandardProfittoPerRound),
            F(risultato.IntervalloConfidenzaMedia.LimiteInferiore),
            F(risultato.IntervalloConfidenzaMedia.LimiteSuperiore),
            F(risultato.PenetrazioneEffettivaMedia),
            F(risultato.MargineBancoPerPuntataIniziale))));
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }


    private static void ScriviPenetrazione(
        string percorso,
        IEnumerable<RisultatoConfrontoPenetrazione> risultati)
    {
        var righe = new List<string> { "penetrazione,profitto_giocatore,totale_puntato,rtp,margine_banco,true_count_medio,penetrazione_effettiva,margine_banco_puntata_iniziale" };
        righe.AddRange(risultati.Select(voce => string.Join(",",
            F(voce.Penetrazione), D(voce.Risultato.ProfittoGiocatore), D(voce.Risultato.TotalePuntato),
            F(voce.Risultato.Rtp), F(voce.Risultato.MargineBancoOsservato),
            F(voce.Risultato.TrueCountMedioAllaPuntata),
            F(voce.Risultato.PenetrazioneEffettivaMedia),
            F(voce.Risultato.MargineBancoPerPuntataIniziale))));
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }

    private static void ScriviAndamentoCasino(
        string percorso,
        IEnumerable<CampioneRoundCasinoBlackjack> campioni)
    {
        var righe = new List<string> { "round,puntato_round,profitto_casino_round,totale_puntato,profitto_casino_cumulativo,margine_casino,media_profitto_round,ic_inferiore,ic_superiore,true_count" };
        righe.AddRange(campioni.Select(c => string.Join(",",
            I(c.IndiceRound), D(c.TotalePuntatoRound), D(c.ProfittoCasinoRound),
            D(c.TotalePuntatoCumulativo), D(c.ProfittoCasinoCumulativo), F(c.MargineCasinoCumulativo),
            F(c.MediaProfittoCasinoPerRound), F(c.IntervalloConfidenzaMedia.LimiteInferiore),
            F(c.IntervalloConfidenzaMedia.LimiteSuperiore), F(c.ConteggioAllaPuntata.TrueCount))));
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }

    private static void ScriviCasino(string percorso, RisultatoSessioneCasinoBlackjack risultato)
    {
        var righe = new List<string> { "categoria,puntato,restituito,profitto_casino,margine_casino" };
        foreach (CategoriaPuntataCasinoBlackjack categoria in Enum.GetValues<CategoriaPuntataCasinoBlackjack>())
        {
            (decimal puntato, decimal restituito) = ValoriCategoria(risultato, categoria);
            righe.Add(string.Join(",", C(categoria.ToString()), D(puntato), D(restituito),
                D(puntato - restituito), F(risultato.Margine(categoria))));
        }
        File.WriteAllLines(percorso, righe, new UTF8Encoding(false));
    }

    private static (decimal Puntato, decimal Restituito) ValoriCategoria(
        RisultatoSessioneCasinoBlackjack risultato,
        CategoriaPuntataCasinoBlackjack categoria) =>
        categoria switch
        {
            CategoriaPuntataCasinoBlackjack.Principale => (risultato.PuntatoPrincipale, risultato.RestituitoPrincipale),
            CategoriaPuntataCasinoBlackjack.Assicurazione => (risultato.PuntatoAssicurazione, risultato.RestituitoAssicurazione),
            CategoriaPuntataCasinoBlackjack.PerfectPairs => (risultato.PuntatoPerfectPairs, risultato.RestituitoPerfectPairs),
            CategoriaPuntataCasinoBlackjack.VentunoPiuTre => (risultato.PuntatoVentunoPiuTre, risultato.RestituitoVentunoPiuTre),
            _ => throw new ArgumentOutOfRangeException(nameof(categoria))
        };

    private static string I(int valore) => valore.ToString(CultureInfo.InvariantCulture);
    private static string D(decimal valore) => valore.ToString("0.############################", CultureInfo.InvariantCulture);
    private static string F(double valore) => valore.ToString("0.################", CultureInfo.InvariantCulture);
    private static string F(double? valore) => valore is double presente ? F(presente) : string.Empty;
    private static string C(string valore) => $"\"{valore.Replace("\"", "\"\"")}\"";
}
