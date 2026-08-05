using System.Collections.ObjectModel;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

public sealed record FasciaTrueCountHiLoBlackjack(
    string Id,
    int? MinimoIncluso,
    int? MassimoIncluso)
{
    public bool Contiene(int trueCount) =>
        (MinimoIncluso is null || trueCount >= MinimoIncluso.Value) &&
        (MassimoIncluso is null || trueCount <= MassimoIncluso.Value);
}

public sealed class SchemaFasceTrueCountHiLoBlackjack
{
    public SchemaFasceTrueCountHiLoBlackjack(IReadOnlyList<FasciaTrueCountHiLoBlackjack> fasce)
    {
        ArgumentNullException.ThrowIfNull(fasce);
        if (fasce.Count == 0)
        {
            throw new ArgumentException("E richiesta almeno una fascia di true count.", nameof(fasce));
        }

        FasciaTrueCountHiLoBlackjack[] copia = fasce.ToArray();
        if (copia.Any(fascia => string.IsNullOrWhiteSpace(fascia.Id)))
        {
            throw new ArgumentException("Ogni fascia deve avere un identificatore.", nameof(fasce));
        }

        if (copia.Select(fascia => fascia.Id).Distinct(StringComparer.Ordinal).Count() != copia.Length)
        {
            throw new ArgumentException("Gli identificatori delle fasce devono essere univoci.", nameof(fasce));
        }

        if (copia[0].MinimoIncluso is not null || copia[^1].MassimoIncluso is not null)
        {
            throw new ArgumentException("Lo schema deve coprire entrambe le code dei true count.", nameof(fasce));
        }

        for (int indice = 0; indice < copia.Length; indice++)
        {
            FasciaTrueCountHiLoBlackjack fascia = copia[indice];
            if (fascia.MinimoIncluso is not null && fascia.MassimoIncluso is not null &&
                fascia.MinimoIncluso.Value > fascia.MassimoIncluso.Value)
            {
                throw new ArgumentException("Una fascia ha estremi invertiti.", nameof(fasce));
            }

            if (indice == 0)
            {
                continue;
            }

            FasciaTrueCountHiLoBlackjack precedente = copia[indice - 1];
            if (precedente.MassimoIncluso is null || fascia.MinimoIncluso is null ||
                (long)fascia.MinimoIncluso.Value != (long)precedente.MassimoIncluso.Value + 1L)
            {
                throw new ArgumentException("Le fasce devono essere ordinate, contigue e non sovrapposte.", nameof(fasce));
            }
        }

        Fasce = new ReadOnlyCollection<FasciaTrueCountHiLoBlackjack>(copia);
    }

    public IReadOnlyList<FasciaTrueCountHiLoBlackjack> Fasce { get; }

    public FasciaTrueCountHiLoBlackjack Trova(int trueCount) =>
        Fasce.First(fascia => fascia.Contiene(trueCount));

    public static SchemaFasceTrueCountHiLoBlackjack CreaStandardM14_4() => new(
    [
        new("tc<=-2", null, -2),
        new("tc=-1", -1, -1),
        new("tc=0", 0, 0),
        new("tc=1", 1, 1),
        new("tc=2", 2, 2),
        new("tc=3", 3, 3),
        new("tc=4", 4, 4),
        new("tc>=5", 5, null)
    ]);
}

public sealed class RichiestaFrequenzeTrueCountHiLoBlackjack
{
    private readonly IReadOnlyDictionary<int, double>? _pesiProfondita;

    public RichiestaFrequenzeTrueCountHiLoBlackjack(
        ComposizioneSabotBlackjack composizioneIniziale,
        double penetrazione,
        int passoCarteOsservate = 1,
        SchemaFasceTrueCountHiLoBlackjack? schemaFasce = null,
        IReadOnlyDictionary<int, double>? pesiProfondita = null,
        MetodoConversioneTrueCountBlackjack metodoConversione = MetodoConversioneTrueCountBlackjack.TroncamentoVersoZero)
    {
        ArgumentNullException.ThrowIfNull(composizioneIniziale);
        if (composizioneIniziale.TotaleCarte <= 1)
        {
            throw new ArgumentException("La composizione iniziale deve contenere almeno due carte.", nameof(composizioneIniziale));
        }

        if (!double.IsFinite(penetrazione) || penetrazione < 0d || penetrazione >= 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(penetrazione));
        }

        if (passoCarteOsservate <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(passoCarteOsservate));
        }

        if (!Enum.IsDefined(metodoConversione))
        {
            throw new ArgumentOutOfRangeException(nameof(metodoConversione));
        }

        int massimoOsservate = Math.Min(
            composizioneIniziale.TotaleCarte - 1,
            checked((int)Math.Floor(composizioneIniziale.TotaleCarte * penetrazione)));

        if (pesiProfondita is not null)
        {
            if (pesiProfondita.Count == 0)
            {
                throw new ArgumentException("I pesi personalizzati non possono essere vuoti.", nameof(pesiProfondita));
            }

            foreach ((int carteOsservate, double peso) in pesiProfondita)
            {
                if (carteOsservate < 0 || carteOsservate > massimoOsservate)
                {
                    throw new ArgumentOutOfRangeException(
                        nameof(pesiProfondita),
                        $"La profondita {carteOsservate} non e compresa nell'intervallo analizzato.");
                }

                if (!double.IsFinite(peso) || peso <= 0d)
                {
                    throw new ArgumentOutOfRangeException(nameof(pesiProfondita), "Ogni peso deve essere finito e positivo.");
                }
            }

            _pesiProfondita = new ReadOnlyDictionary<int, double>(
                pesiProfondita.ToDictionary(coppia => coppia.Key, coppia => coppia.Value));
        }

        ComposizioneIniziale = composizioneIniziale;
        Penetrazione = penetrazione;
        PassoCarteOsservate = passoCarteOsservate;
        SchemaFasce = schemaFasce ?? SchemaFasceTrueCountHiLoBlackjack.CreaStandardM14_4();
        MetodoConversione = metodoConversione;
        MassimoCarteOsservate = massimoOsservate;
    }

    public ComposizioneSabotBlackjack ComposizioneIniziale { get; }

    public double Penetrazione { get; }

    public int PassoCarteOsservate { get; }

    public SchemaFasceTrueCountHiLoBlackjack SchemaFasce { get; }

    public MetodoConversioneTrueCountBlackjack MetodoConversione { get; }

    public int MassimoCarteOsservate { get; }

    public IReadOnlyDictionary<int, double>? PesiProfondita => _pesiProfondita;
}

public sealed record FrequenzaTrueCountHiLoBlackjack(
    int TrueCountIntero,
    double Probabilita);

public sealed record FrequenzaFasciaTrueCountHiLoBlackjack(
    FasciaTrueCountHiLoBlackjack Fascia,
    double Probabilita);

public sealed class DistribuzioneTrueCountAllaProfonditaBlackjack
{
    public DistribuzioneTrueCountAllaProfonditaBlackjack(
        int carteOsservate,
        int carteRimanenti,
        double pesoProfondita,
        IReadOnlyList<FrequenzaTrueCountHiLoBlackjack> frequenze)
    {
        CarteOsservate = carteOsservate;
        CarteRimanenti = carteRimanenti;
        PesoProfondita = pesoProfondita;
        Frequenze = new ReadOnlyCollection<FrequenzaTrueCountHiLoBlackjack>(frequenze.ToArray());
    }

    public int CarteOsservate { get; }

    public int CarteRimanenti { get; }

    public double Penetrazione => CarteOsservate / (double)(CarteOsservate + CarteRimanenti);

    public double PesoProfondita { get; }

    public IReadOnlyList<FrequenzaTrueCountHiLoBlackjack> Frequenze { get; }

    public double SommaProbabilita => Frequenze.Sum(voce => voce.Probabilita);
}

public sealed class RisultatoFrequenzeTrueCountHiLoBlackjack
{
    internal RisultatoFrequenzeTrueCountHiLoBlackjack(
        RichiestaFrequenzeTrueCountHiLoBlackjack richiesta,
        IReadOnlyList<DistribuzioneTrueCountAllaProfonditaBlackjack> profondita,
        IReadOnlyList<FrequenzaTrueCountHiLoBlackjack> frequenze,
        IReadOnlyList<FrequenzaFasciaTrueCountHiLoBlackjack> fasce)
    {
        Richiesta = richiesta;
        Profondita = new ReadOnlyCollection<DistribuzioneTrueCountAllaProfonditaBlackjack>(profondita.ToArray());
        Frequenze = new ReadOnlyCollection<FrequenzaTrueCountHiLoBlackjack>(frequenze.ToArray());
        Fasce = new ReadOnlyCollection<FrequenzaFasciaTrueCountHiLoBlackjack>(fasce.ToArray());
    }

    public const string VersioneSchema = "blackjack-hilo-count-frequency-v1";

    public RichiestaFrequenzeTrueCountHiLoBlackjack Richiesta { get; }

    public IReadOnlyList<DistribuzioneTrueCountAllaProfonditaBlackjack> Profondita { get; }

    public IReadOnlyList<FrequenzaTrueCountHiLoBlackjack> Frequenze { get; }

    public IReadOnlyList<FrequenzaFasciaTrueCountHiLoBlackjack> Fasce { get; }

    public double SommaProbabilita => Frequenze.Sum(voce => voce.Probabilita);

    public double ProbabilitaTrueCountPositivo => Frequenze
        .Where(voce => voce.TrueCountIntero > 0)
        .Sum(voce => voce.Probabilita);

    public double ProbabilitaTrueCountAlmeno(int soglia) => Frequenze
        .Where(voce => voce.TrueCountIntero >= soglia)
        .Sum(voce => voce.Probabilita);

    public double ProbabilitaTrueCount(int trueCount) => Frequenze
        .FirstOrDefault(voce => voce.TrueCountIntero == trueCount)?.Probabilita ?? 0d;
}

public sealed record CampioneRendimentoConteggioHiLoBlackjack(
    int TrueCountIntero,
    double RendimentoPerUnita);

public sealed record StimaVantaggioFasciaHiLoBlackjack(
    FasciaTrueCountHiLoBlackjack Fascia,
    int NumeroCampioni,
    double VantaggioMedioPerUnita,
    double DeviazioneStandard,
    double ErroreStandard,
    double IntervalloConfidenza95Inferiore,
    double IntervalloConfidenza95Superiore);

public sealed class ProfiloVantaggioFasceHiLoBlackjack
{
    public ProfiloVantaggioFasceHiLoBlackjack(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        IReadOnlyList<StimaVantaggioFasciaHiLoBlackjack> stime,
        string origine)
    {
        ArgumentNullException.ThrowIfNull(schemaFasce);
        ArgumentNullException.ThrowIfNull(stime);
        if (string.IsNullOrWhiteSpace(origine))
        {
            throw new ArgumentException("L'origine del profilo e obbligatoria.", nameof(origine));
        }

        StimaVantaggioFasciaHiLoBlackjack[] copia = stime.ToArray();
        if (copia.Any(stima =>
                stima.NumeroCampioni <= 0 ||
                !double.IsFinite(stima.VantaggioMedioPerUnita) ||
                !double.IsFinite(stima.DeviazioneStandard) || stima.DeviazioneStandard < 0d ||
                !double.IsFinite(stima.ErroreStandard) || stima.ErroreStandard < 0d ||
                !double.IsFinite(stima.IntervalloConfidenza95Inferiore) ||
                !double.IsFinite(stima.IntervalloConfidenza95Superiore) ||
                stima.IntervalloConfidenza95Inferiore > stima.IntervalloConfidenza95Superiore))
        {
            throw new ArgumentException("Le stime del vantaggio contengono valori non validi.", nameof(stime));
        }

        if (copia.Length != schemaFasce.Fasce.Count ||
            copia.Select(stima => stima.Fascia.Id).Distinct(StringComparer.Ordinal).Count() != copia.Length ||
            schemaFasce.Fasce.Any(fascia => copia.All(stima =>
                stima.Fascia.Id != fascia.Id ||
                stima.Fascia.MinimoIncluso != fascia.MinimoIncluso ||
                stima.Fascia.MassimoIncluso != fascia.MassimoIncluso)))
        {
            throw new ArgumentException("Il profilo deve contenere esattamente una stima per ogni fascia.", nameof(stime));
        }

        SchemaFasce = schemaFasce;
        Stime = new ReadOnlyCollection<StimaVantaggioFasciaHiLoBlackjack>(copia);
        Origine = origine.Trim();
    }

    public const string VersioneSchema = "blackjack-hilo-band-edge-profile-v1";

    public SchemaFasceTrueCountHiLoBlackjack SchemaFasce { get; }

    public IReadOnlyList<StimaVantaggioFasciaHiLoBlackjack> Stime { get; }

    public string Origine { get; }

    public StimaVantaggioFasciaHiLoBlackjack Trova(string idFascia) =>
        Stime.Single(stima => string.Equals(stima.Fascia.Id, idFascia, StringComparison.Ordinal));
}

public sealed class SpreadPuntataFasceHiLoBlackjack
{
    private readonly IReadOnlyDictionary<string, int> _unitaPerFascia;

    public SpreadPuntataFasceHiLoBlackjack(
        string nome,
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        IReadOnlyDictionary<string, int> unitaPerFascia)
    {
        if (string.IsNullOrWhiteSpace(nome))
        {
            throw new ArgumentException("Il nome dello spread e obbligatorio.", nameof(nome));
        }

        ArgumentNullException.ThrowIfNull(schemaFasce);
        ArgumentNullException.ThrowIfNull(unitaPerFascia);
        if (unitaPerFascia.Count != schemaFasce.Fasce.Count ||
            schemaFasce.Fasce.Any(fascia => !unitaPerFascia.ContainsKey(fascia.Id)))
        {
            throw new ArgumentException("Lo spread deve definire le unita per ogni fascia.", nameof(unitaPerFascia));
        }

        foreach (int unita in unitaPerFascia.Values)
        {
            if (unita is < 1 or > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(unitaPerFascia), "Le unita devono essere comprese tra 1 e 100.");
            }
        }

        Nome = nome.Trim();
        SchemaFasce = schemaFasce;
        _unitaPerFascia = new ReadOnlyDictionary<string, int>(
            unitaPerFascia.ToDictionary(
                coppia => coppia.Key,
                coppia => coppia.Value,
                StringComparer.Ordinal));
    }

    public string Nome { get; }

    public SchemaFasceTrueCountHiLoBlackjack SchemaFasce { get; }

    public int Unita(string idFascia) => _unitaPerFascia[idFascia];

    public static SpreadPuntataFasceHiLoBlackjack CreaFisso(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        int unita = 1) => new(
            $"Fisso {unita}",
            schemaFasce,
            schemaFasce.Fasce.ToDictionary(fascia => fascia.Id, _ => unita, StringComparer.Ordinal));

    public static SpreadPuntataFasceHiLoBlackjack CreaM6(
        SchemaFasceTrueCountHiLoBlackjack schemaFasce,
        int unitaMassime = 8)
    {
        if (unitaMassime is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(unitaMassime));
        }

        var unita = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (FasciaTrueCountHiLoBlackjack fascia in schemaFasce.Fasce)
        {
            int estremoBasso = fascia.MinimoIncluso ?? fascia.MassimoIncluso ?? 0;
            int estremoAlto = fascia.MassimoIncluso ?? fascia.MinimoIncluso ?? 0;
            int unitaBasso = CalcolaUnitaM6(estremoBasso, unitaMassime);
            int unitaAlto = CalcolaUnitaM6(estremoAlto, unitaMassime);
            if (unitaBasso != unitaAlto)
            {
                throw new ArgumentException(
                    $"La fascia {fascia.Id} attraversa piu soglie dello spread M6.",
                    nameof(schemaFasce));
            }

            unita[fascia.Id] = unitaBasso;
        }

        return new SpreadPuntataFasceHiLoBlackjack($"Hi-Lo M6 1-{unitaMassime}", schemaFasce, unita);
    }

    private static int CalcolaUnitaM6(int trueCount, int unitaMassime)
    {
        int richieste = trueCount switch
        {
            <= 1 => 1,
            2 => 2,
            3 => 4,
            4 => 6,
            _ => 8
        };
        return Math.Min(unitaMassime, richieste);
    }
}

public sealed record RisultatoSpreadHiLoBlackjack(
    string NomeSpread,
    double UnitaMedie,
    double SecondoMomentoUnita,
    double DeviazioneStandardUnita,
    double ProfittoAttesoPerOsservazione,
    double VantaggioSulTotalePuntato,
    double ErroreStandardProfittoStimato,
    double IntervalloConfidenza95ProfittoInferiore,
    double IntervalloConfidenza95ProfittoSuperiore,
    double ProbabilitaPuntataMassima,
    double ProbabilitaFasceConVantaggioPositivo);

public sealed class RisultatoConfrontoSpreadHiLoBlackjack
{
    internal RisultatoConfrontoSpreadHiLoBlackjack(
        RisultatoFrequenzeTrueCountHiLoBlackjack frequenze,
        ProfiloVantaggioFasceHiLoBlackjack profiloVantaggio,
        IReadOnlyList<RisultatoSpreadHiLoBlackjack> spread)
    {
        Frequenze = frequenze;
        ProfiloVantaggio = profiloVantaggio;
        Spread = new ReadOnlyCollection<RisultatoSpreadHiLoBlackjack>(spread.ToArray());
    }

    public const string VersioneSchema = "blackjack-hilo-spread-comparison-v1";

    public RisultatoFrequenzeTrueCountHiLoBlackjack Frequenze { get; }

    public ProfiloVantaggioFasceHiLoBlackjack ProfiloVantaggio { get; }

    public IReadOnlyList<RisultatoSpreadHiLoBlackjack> Spread { get; }
}

public sealed record CostoIndicePonderatoHiLoBlackjack(
    double CoperturaProbabilita,
    double PerditaEvPerOsservazione,
    double PerditaEvMediaCondizionataAllaCopertura,
    double PerditaEvMassimaPerUnita,
    int PuntiCurvaConFrequenza);
