using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Probability.SideBets;

public static class EsportatoreDatasetConfrontoSideBetBlackjack
{
    private static readonly JsonSerializerOptions OpzioniJson = CreaOpzioniJson();

    private static readonly string[] IntestazioniCsv =
    [
        "tipo_record",
        "categoria_scenario",
        "scenario_id",
        "descrizione",
        "numero_mazzi",
        "carte_residue",
        "side_bet",
        "carte_combinazione",
        "probabilita_vincita",
        "ev_netto_per_unita",
        "rtp",
        "margine_banco",
        "varianza_profitto_netto",
        "deviazione_standard_profitto_netto",
        "rapporto_volatilita_rendimento",
        "esito_paytable",
        "moltiplicatore_base",
        "probabilita_esito",
        "delta_ev_per_incremento_unitario",
        "delta_rtp_per_incremento_unitario",
        "delta_margine_per_incremento_unitario",
        "delta_varianza_per_incremento_unitario",
        "delta_dev_standard_per_incremento_unitario"
    ];

    public static DatasetDidatticoConfrontoSideBetBlackjack CreaDatasetStandard()
    {
        IReadOnlyList<RisultatoConfrontoSideBetBlackjack> numeroMazzi =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaNumeroMazzi([1, 2, 6, 8]);
        IReadOnlyList<RisultatoConfrontoSideBetBlackjack> composizioni =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione(
            [
                CreaScenarioOttoSimmetrico(),
                CreaScenarioOttoCuoriDepleto()
            ]);
        RisultatoSensibilitaPaytableSideBetBlackjack paytable =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        return CreaDataset(numeroMazzi.Concat(composizioni), paytable.Sensibilita);
    }

    public static DatasetDidatticoConfrontoSideBetBlackjack CreaDataset(
        IEnumerable<RisultatoConfrontoSideBetBlackjack> confronti,
        IEnumerable<SensibilitaPaytableSideBetBlackjack> sensibilitaPaytable)
    {
        ArgumentNullException.ThrowIfNull(confronti);
        ArgumentNullException.ThrowIfNull(sensibilitaPaytable);

        RisultatoConfrontoSideBetBlackjack[] confrontiMaterializzati = confronti.ToArray();
        SensibilitaPaytableSideBetBlackjack[] sensibilitaMaterializzata = sensibilitaPaytable.ToArray();
        if (confrontiMaterializzati.Any(confronto => confronto is null))
        {
            throw new ArgumentException(
                "La collezione non puo contenere confronti nulli.",
                nameof(confronti));
        }

        if (sensibilitaMaterializzata.Any(elemento => elemento is null))
        {
            throw new ArgumentException(
                "La collezione non puo contenere sensibilita nulle.",
                nameof(sensibilitaPaytable));
        }

        RigaDatasetConfrontoSideBetBlackjack[] righe = confrontiMaterializzati
            .SelectMany(confronto => confronto.Metriche.Select(metriche =>
                new RigaDatasetConfrontoSideBetBlackjack(
                    confronto.ScenarioId,
                    confronto.CategoriaScenario,
                    confronto.Descrizione,
                    confronto.NumeroMazzi,
                    metriche)))
            .ToArray();

        return new DatasetDidatticoConfrontoSideBetBlackjack(righe, sensibilitaMaterializzata);
    }

    public static string EsportaJson(DatasetDidatticoConfrontoSideBetBlackjack dataset)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        return JsonSerializer.Serialize(dataset, OpzioniJson);
    }

    public static string EsportaCsv(DatasetDidatticoConfrontoSideBetBlackjack dataset)
    {
        ArgumentNullException.ThrowIfNull(dataset);
        var csv = new StringBuilder();
        csv.Append(string.Join(',', IntestazioniCsv)).Append('\n');

        foreach (RigaDatasetConfrontoSideBetBlackjack riga in dataset.Confronti)
        {
            MetricheConfrontoSideBetBlackjack metriche = riga.Metriche;
            string[] valori =
            [
                "confronto",
                riga.CategoriaScenario,
                riga.ScenarioId,
                riga.Descrizione,
                Formatta(riga.NumeroMazzi),
                Formatta(metriche.CarteResidue),
                NomeTipo(metriche.TipoSideBet),
                Formatta(metriche.NumeroCarteCombinazione),
                Formatta(metriche.ProbabilitaVincita),
                Formatta(metriche.ValoreAttesoNettoPerUnita),
                Formatta(metriche.RitornoAttesoAlGiocatore),
                Formatta(metriche.MargineBanco),
                Formatta(metriche.VarianzaProfittoNetto),
                Formatta(metriche.DeviazioneStandardProfittoNetto),
                Formatta(metriche.RapportoVolatilitaRendimento),
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty
            ];
            csv.Append(string.Join(',', valori.Select(Proteggi))).Append('\n');
        }

        foreach (SensibilitaPaytableSideBetBlackjack sensibilita in dataset.SensibilitaPaytable)
        {
            string[] valori =
            [
                "sensibilita_paytable",
                "paytable",
                sensibilita.ScenarioId,
                sensibilita.DescrizioneScenario,
                Formatta(sensibilita.NumeroMazzi),
                Formatta(sensibilita.CarteResidue),
                NomeTipo(sensibilita.TipoSideBet),
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                string.Empty,
                sensibilita.Esito,
                Formatta(sensibilita.MoltiplicatoreBase),
                Formatta(sensibilita.ProbabilitaEsito),
                Formatta(sensibilita.DeltaValoreAttesoPerIncrementoUnitario),
                Formatta(sensibilita.DeltaRitornoAttesoPerIncrementoUnitario),
                Formatta(sensibilita.DeltaMargineBancoPerIncrementoUnitario),
                Formatta(sensibilita.DeltaVarianzaPerIncrementoUnitario),
                Formatta(sensibilita.DeltaDeviazioneStandardPerIncrementoUnitario)
            ];
            csv.Append(string.Join(',', valori.Select(Proteggi))).Append('\n');
        }

        return csv.ToString();
    }

    public static void ScriviJson(
        string percorso,
        DatasetDidatticoConfrontoSideBetBlackjack dataset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        File.WriteAllText(percorso, EsportaJson(dataset), new UTF8Encoding(false));
    }

    public static void ScriviCsv(
        string percorso,
        DatasetDidatticoConfrontoSideBetBlackjack dataset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        File.WriteAllText(percorso, EsportaCsv(dataset), new UTF8Encoding(false));
    }

    private static ScenarioComposizioneResiduaSideBetBlackjack CreaScenarioOttoSimmetrico()
    {
        List<Carta> carte = CreaSabotCompleto(6);
        foreach (Seme seme in Enum.GetValues<Seme>())
        {
            RimuoviUna(carte, new Carta(Rango.Otto, seme));
        }

        return new ScenarioComposizioneResiduaSideBetBlackjack(
            "sei-mazzi-meno-un-otto-per-seme",
            "Sei mazzi dopo la rimozione di un Otto per ciascun seme.",
            carte);
    }

    private static ScenarioComposizioneResiduaSideBetBlackjack CreaScenarioOttoCuoriDepleto()
    {
        List<Carta> carte = CreaSabotCompleto(6);
        for (int indice = 0; indice < 5; indice++)
        {
            RimuoviUna(carte, new Carta(Rango.Otto, Seme.Cuori));
        }

        return new ScenarioComposizioneResiduaSideBetBlackjack(
            "sei-mazzi-otto-cuori-una-copia",
            "Sei mazzi con una sola copia residua dell'Otto di Cuori.",
            carte);
    }

    private static List<Carta> CreaSabotCompleto(int numeroMazzi)
    {
        var carte = new List<Carta>(52 * numeroMazzi);
        for (int mazzo = 0; mazzo < numeroMazzi; mazzo++)
        {
            foreach (Rango rango in Enum.GetValues<Rango>().Where(rango => rango != Rango.Jolly))
            {
                foreach (Seme seme in Enum.GetValues<Seme>())
                {
                    carte.Add(new Carta(rango, seme));
                }
            }
        }

        return carte;
    }

    private static void RimuoviUna(List<Carta> carte, Carta carta)
    {
        int indice = carte.FindIndex(elemento => elemento == carta);
        if (indice < 0)
        {
            throw new InvalidOperationException($"La carta {carta} non e disponibile nello scenario didattico.");
        }

        carte.RemoveAt(indice);
    }

    private static JsonSerializerOptions CreaOpzioniJson()
    {
        var opzioni = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        };
        opzioni.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return opzioni;
    }

    private static string NomeTipo(TipoSideBetBlackjack tipo) => tipo switch
    {
        TipoSideBetBlackjack.PerfectPairs => "perfectPairs",
        TipoSideBetBlackjack.VentunoPiuTre => "ventunoPiuTre",
        _ => throw new ArgumentOutOfRangeException(nameof(tipo), tipo, "Side bet non riconosciuta.")
    };

    private static string Proteggi(string valore) =>
        valore.IndexOfAny([',', '"', '\r', '\n']) >= 0
            ? "\"" + valore.Replace("\"", "\"\"") + "\""
            : valore;

    private static string Formatta(int valore) => valore.ToString(CultureInfo.InvariantCulture);

    private static string Formatta(int? valore) => valore.HasValue
        ? Formatta(valore.Value)
        : string.Empty;

    private static string Formatta(decimal valore) => valore.ToString(CultureInfo.InvariantCulture);

    private static string Formatta(double valore) => valore.ToString("R", CultureInfo.InvariantCulture);

    private static string Formatta(double? valore) => valore.HasValue
        ? Formatta(valore.Value)
        : string.Empty;
}
