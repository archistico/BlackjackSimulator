using System.Collections.ObjectModel;

namespace BlackjackSimulator.Probability.Counting;

public sealed record StimaMomentiRendimentoFasciaHiLoBlackjack(
    FasciaTrueCountHiLoBlackjack Fascia,
    int NumeroCampioni,
    double MediaRendimentoPerUnita,
    double SecondoMomentoRendimentoPerUnita,
    double VarianzaRendimentoPerUnita,
    double DeviazioneStandardRendimentoPerUnita,
    double MinimoRendimentoPerUnita,
    double MassimoRendimentoPerUnita);

public sealed class ProfiloMomentiRendimentoFasceHiLoBlackjack
{
    public ProfiloMomentiRendimentoFasceHiLoBlackjack(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        IReadOnlyList<StimaMomentiRendimentoFasciaHiLoBlackjack> stime,
        string origine)
    {
        ArgumentNullException.ThrowIfNull(schemaFasce);
        ArgumentNullException.ThrowIfNull(stime);
        if (string.IsNullOrWhiteSpace(origine))
        {
            throw new ArgumentException("L'origine del profilo e obbligatoria.", nameof(origine));
        }

        StimaMomentiRendimentoFasciaHiLoBlackjack[] copia = stime.ToArray();
        if (copia.Length != schemaFasce.Fasce.Count ||
            copia.Select(stima => stima.Fascia.Id).Distinct(StringComparer.Ordinal).Count() != copia.Length)
        {
            throw new ArgumentException("Il profilo deve contenere esattamente una stima per ogni fascia.", nameof(stime));
        }

        foreach (FasciaTrueCountHiLoBlackjack fascia in schemaFasce.Fasce)
        {
            StimaMomentiRendimentoFasciaHiLoBlackjack? stima = copia.SingleOrDefault(voce =>
                voce.Fascia.Id == fascia.Id &&
                voce.Fascia.MinimoIncluso == fascia.MinimoIncluso &&
                voce.Fascia.MassimoIncluso == fascia.MassimoIncluso);
            if (stima is null ||
                stima.NumeroCampioni <= 0 ||
                !double.IsFinite(stima.MediaRendimentoPerUnita) ||
                !double.IsFinite(stima.SecondoMomentoRendimentoPerUnita) ||
                stima.SecondoMomentoRendimentoPerUnita < 0d ||
                !double.IsFinite(stima.VarianzaRendimentoPerUnita) ||
                stima.VarianzaRendimentoPerUnita < 0d ||
                !double.IsFinite(stima.DeviazioneStandardRendimentoPerUnita) ||
                stima.DeviazioneStandardRendimentoPerUnita < 0d ||
                !double.IsFinite(stima.MinimoRendimentoPerUnita) ||
                !double.IsFinite(stima.MassimoRendimentoPerUnita) ||
                stima.MinimoRendimentoPerUnita > stima.MassimoRendimentoPerUnita)
            {
                throw new ArgumentException("Le stime dei momenti contengono valori non validi.", nameof(stime));
            }
        }

        SchemaFasce = schemaFasce;
        Stime = new ReadOnlyCollection<StimaMomentiRendimentoFasciaHiLoBlackjack>(copia);
        Origine = origine.Trim();
    }

    public const string VersioneSchema = "blackjack-hilo-band-return-moments-v1";

    public SchemaFasceTrueCountHiLoBlackjack SchemaFasce { get; }

    public IReadOnlyList<StimaMomentiRendimentoFasciaHiLoBlackjack> Stime { get; }

    public string Origine { get; }

    public StimaMomentiRendimentoFasciaHiLoBlackjack Trova(string idFascia) =>
        Stime.Single(stima => string.Equals(stima.Fascia.Id, idFascia, StringComparison.Ordinal));
}

public sealed record RisultatoVarianzaSpreadHiLoBlackjack(
    string NomeSpread,
    double UnitaMedie,
    double SecondoMomentoUnita,
    double ProfittoAttesoPerOsservazione,
    double SecondoMomentoProfittoPerOsservazione,
    double VarianzaProfittoPerOsservazione,
    double DeviazioneStandardProfittoPerOsservazione,
    double VarianzaPerUnitaMediaPuntata,
    double DeviazioneStandardPerUnitaMediaPuntata,
    double RapportoDeviazioneSuProfittoAtteso);

public sealed class RisultatoConfrontoVarianzaSpreadHiLoBlackjack
{
    internal RisultatoConfrontoVarianzaSpreadHiLoBlackjack(
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze,
        ProfiloMomentiRendimentoFasceHiLoBlackjack profiloMomenti,
        IReadOnlyList<RisultatoVarianzaSpreadHiLoBlackjack> spread)
    {
        Frequenze = frequenze;
        ProfiloMomenti = profiloMomenti;
        Spread = new ReadOnlyCollection<RisultatoVarianzaSpreadHiLoBlackjack>(spread.ToArray());
    }

    public const string VersioneSchema = "blackjack-hilo-spread-variance-v1";

    public RisultatoFrequenzeTrueCountHiLoBlackjack Frequenze { get; }

    public ProfiloMomentiRendimentoFasceHiLoBlackjack ProfiloMomenti { get; }

    public IReadOnlyList<RisultatoVarianzaSpreadHiLoBlackjack> Spread { get; }

    public RisultatoVarianzaSpreadHiLoBlackjack Trova(string nomeSpread) =>
        Spread.Single(risultato => string.Equals(risultato.NomeSpread, nomeSpread, StringComparison.Ordinal));
}

public sealed record ProiezioneMomentiSessioneHiLoBlackjack(
    string NomeSpread,
    long NumeroOsservazioni,
    double ProfittoAtteso,
    double VarianzaProfitto,
    double DeviazioneStandardProfitto,
    double IntervalloNormale95Inferiore,
    double IntervalloNormale95Superiore,
    string Ipotesi);
