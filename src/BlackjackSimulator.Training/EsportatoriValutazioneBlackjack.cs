using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlackjackSimulator.Training;

public static class EsportatoreValutazioneJsonBlackjack
{
    private static readonly JsonSerializerOptions Opzioni = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string Serializza(ValutazioneSessioneBlackjack valutazione)
    {
        ArgumentNullException.ThrowIfNull(valutazione);
        return JsonSerializer.Serialize(valutazione, Opzioni);
    }

    public static void Scrivi(string percorso, ValutazioneSessioneBlackjack valutazione)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorso);
        ArgumentNullException.ThrowIfNull(valutazione);
        string completo = Path.GetFullPath(percorso);
        CreaCartella(completo);
        File.WriteAllText(completo, Serializza(valutazione), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void CreaCartella(string percorsoCompleto)
    {
        string? cartella = Path.GetDirectoryName(percorsoCompleto);
        if (!string.IsNullOrEmpty(cartella))
        {
            Directory.CreateDirectory(cartella);
        }
    }
}

public sealed record PercorsiEsportazioneCsvValutazioneBlackjack(
    string Decisioni,
    string Riepilogo);

public static class EsportatoreValutazioneCsvBlackjack
{
    public static PercorsiEsportazioneCsvValutazioneBlackjack Scrivi(
        string percorsoDecisioni,
        ValutazioneSessioneBlackjack valutazione)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(percorsoDecisioni);
        ArgumentNullException.ThrowIfNull(valutazione);

        string completoDecisioni = Path.GetFullPath(percorsoDecisioni);
        string estensione = Path.GetExtension(completoDecisioni);
        string riepilogo = Path.Combine(
            Path.GetDirectoryName(completoDecisioni) ?? Directory.GetCurrentDirectory(),
            $"{Path.GetFileNameWithoutExtension(completoDecisioni)}_riepilogo{(string.IsNullOrEmpty(estensione) ? ".csv" : estensione)}");
        CreaCartella(completoDecisioni);
        ScriviDecisioni(completoDecisioni, valutazione.Decisioni);
        ScriviRiepilogo(riepilogo, valutazione);
        return new PercorsiEsportazioneCsvValutazioneBlackjack(completoDecisioni, riepilogo);
    }

    private static void ScriviDecisioni(
        string percorso,
        IEnumerable<ValutazioneDecisioneBlackjack> decisioni)
    {
        var testo = new StringBuilder();
        testo.AppendLine("round;decisione;tipo;categoria;situazione;scelta;riferimento;corretta;conforme_strategia_base;assistita;aiuto_richiesto;deviazione_hi_lo;punti_autonomia;running_count;true_count;origine_ev;classificazione_ev;ev_scelta;ev_migliore;perdita_ev_per_unita;perdita_ev_stimata;motivazione");
        foreach (ValutazioneDecisioneBlackjack decisione in decisioni)
        {
            testo.Append(decisione.NumeroRound.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(decisione.NumeroDecisione.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(Escapa(decisione.Tipo.ToString())).Append(';')
                .Append(Escapa(decisione.Categoria.ToString())).Append(';')
                .Append(Escapa(decisione.Situazione)).Append(';')
                .Append(Escapa(DescriviScelta(decisione))).Append(';')
                .Append(Escapa(DescriviRiferimento(decisione))).Append(';')
                .Append(Booleana(decisione.SceltaConforme)).Append(';')
                .Append(Booleana(decisione.SceltaConformeStrategiaBase)).Append(';')
                .Append(Booleana(decisione.SuggerimentoMostratoPrimaDellaScelta)).Append(';')
                .Append(Booleana(decisione.SuggerimentoRichiesto)).Append(';')
                .Append(Booleana(decisione.DeviazioneHiLoApplicata)).Append(';')
                .Append(decisione.PuntiAutonomia.ToString("0.0", CultureInfo.InvariantCulture)).Append(';')
                .Append(decisione.RunningCount?.ToString(CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(decisione.TrueCount?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(Escapa(decisione.OrigineEv?.ToString() ?? string.Empty)).Append(';')
                .Append(Escapa(decisione.ClassificazioneEv.ToString())).Append(';')
                .Append(decisione.ValoreAttesoScelta?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(decisione.ValoreAttesoMigliore?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(decisione.PerditaEvPerUnitaPuntata?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(decisione.PerditaEvStimata?.ToString("0.000000", CultureInfo.InvariantCulture) ?? string.Empty).Append(';')
                .Append(Escapa(decisione.Motivazione))
                .AppendLine();
        }

        File.WriteAllText(percorso, testo.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void ScriviRiepilogo(string percorso, ValutazioneSessioneBlackjack valutazione)
    {
        var testo = new StringBuilder();
        testo.AppendLine("metrica;valore");
        Aggiungi(testo, "versione_schema", valutazione.VersioneSchema);
        Aggiungi(testo, "giocatore", valutazione.NomeGiocatore);
        Aggiungi(testo, "seed", valutazione.Seed.ToString(CultureInfo.InvariantCulture));
        Aggiungi(testo, "round", valutazione.RoundGiocati.ToString(CultureInfo.InvariantCulture));
        Aggiungi(testo, "decisioni_totali", valutazione.DecisioniTotali.ToString(CultureInfo.InvariantCulture));
        Aggiungi(testo, "decisioni_corrette", valutazione.DecisioniCorrette.ToString(CultureInfo.InvariantCulture));
        Aggiungi(testo, "decisioni_errate", valutazione.DecisioniErrate.ToString(CultureInfo.InvariantCulture));
        Aggiungi(testo, "aderenza_complessiva_percentuale", valutazione.AderenzaComplessivaPercentuale.ToString("0.0000", CultureInfo.InvariantCulture));
        Aggiungi(testo, "aderenza_strategia_base_percentuale", valutazione.AderenzaStrategiaBasePercentuale.ToString("0.0000", CultureInfo.InvariantCulture));
        Aggiungi(testo, "aderenza_autonoma_percentuale", valutazione.AderenzaAutonomaPercentuale?.ToString("0.0000", CultureInfo.InvariantCulture) ?? string.Empty);
        Aggiungi(testo, "decisioni_assistite_percentuale", valutazione.PercentualeDecisioniAssistite.ToString("0.0000", CultureInfo.InvariantCulture));
        Aggiungi(testo, "indice_autonomia", valutazione.IndiceAutonomia.ToString("0.0000", CultureInfo.InvariantCulture));
        Aggiungi(testo, "livello", valutazione.Livello.ToString());
        Aggiungi(testo, "variazione_economica", valutazione.VariazioneEconomica.ToString("0.00", CultureInfo.InvariantCulture));
        if (valutazione.ValoreAtteso is { } ev)
        {
            Aggiungi(testo, "decisioni_ev_valutate", ev.DecisioniValutate.ToString(CultureInfo.InvariantCulture));
            Aggiungi(testo, "decisioni_ev_non_valutabili", ev.DecisioniNonValutabili.ToString(CultureInfo.InvariantCulture));
            Aggiungi(testo, "decisioni_ev_ottimali", ev.DecisioniOttimali.ToString(CultureInfo.InvariantCulture));
            Aggiungi(testo, "decisioni_ev_quasi_equivalenti", ev.DecisioniQuasiEquivalenti.ToString(CultureInfo.InvariantCulture));
            Aggiungi(testo, "errori_ev_rilevanti", ev.ErroriRilevanti.ToString(CultureInfo.InvariantCulture));
            Aggiungi(testo, "copertura_ev_percentuale", ev.CoperturaPercentuale.ToString("0.0000", CultureInfo.InvariantCulture));
            Aggiungi(testo, "tolleranza_ev_quasi_equivalente", ev.TolleranzaQuasiEquivalentePerUnita.ToString("0.000000", CultureInfo.InvariantCulture));
            Aggiungi(testo, "perdita_ev_cumulativa", ev.PerditaEvCumulativa.ToString("0.000000", CultureInfo.InvariantCulture));
            Aggiungi(testo, "perdita_ev_media", ev.PerditaEvMediaPerDecisioneValutata.ToString("0.000000", CultureInfo.InvariantCulture));
            Aggiungi(testo, "perdita_ev_massima_singola", ev.PerditaEvMassimaSingola.ToString("0.000000", CultureInfo.InvariantCulture));
        }
        File.WriteAllText(percorso, testo.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    private static void Aggiungi(StringBuilder testo, string metrica, string valore) =>
        testo.Append(Escapa(metrica)).Append(';').Append(Escapa(valore)).AppendLine();

    private static string DescriviScelta(ValutazioneDecisioneBlackjack decisione) =>
        decisione.Tipo == TipoDecisioneValutataBlackjack.Assicurazione
            ? decisione.AssicurazioneScelta == true ? "Assicurazione" : "No assicurazione"
            : decisione.AzioneScelta?.ToString() ?? string.Empty;

    private static string DescriviRiferimento(ValutazioneDecisioneBlackjack decisione) =>
        decisione.Tipo == TipoDecisioneValutataBlackjack.Assicurazione
            ? decisione.AssicurazioneConsigliata == true ? "Assicurazione" : "No assicurazione"
            : decisione.AzioneConsigliata?.ToString() ?? string.Empty;

    private static string Booleana(bool valore) => valore ? "true" : "false";

    private static string Escapa(string valore) =>
        "\"" + valore.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static void CreaCartella(string percorsoCompleto)
    {
        string? cartella = Path.GetDirectoryName(percorsoCompleto);
        if (!string.IsNullOrEmpty(cartella))
        {
            Directory.CreateDirectory(cartella);
        }
    }
}
