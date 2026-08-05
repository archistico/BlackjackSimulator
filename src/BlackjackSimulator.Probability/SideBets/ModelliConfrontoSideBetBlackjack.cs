using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Probability.SideBets;

public enum TipoSideBetBlackjack
{
    PerfectPairs,
    VentunoPiuTre
}

public sealed record MetricheConfrontoSideBetBlackjack(
    TipoSideBetBlackjack TipoSideBet,
    int NumeroCarteCombinazione,
    int CarteResidue,
    double ProbabilitaVincita,
    double ValoreAttesoNettoPerUnita,
    double RitornoAttesoAlGiocatore,
    double MargineBanco,
    double VarianzaProfittoNetto,
    double DeviazioneStandardProfittoNetto,
    double? RapportoVolatilitaRendimento);

public sealed class RisultatoConfrontoSideBetBlackjack
{
    internal RisultatoConfrontoSideBetBlackjack(
        string scenarioId,
        string categoriaScenario,
        string descrizione,
        int? numeroMazzi,
        MetricheConfrontoSideBetBlackjack perfectPairs,
        MetricheConfrontoSideBetBlackjack ventunoPiuTre)
    {
        ScenarioId = scenarioId;
        CategoriaScenario = categoriaScenario;
        Descrizione = descrizione;
        NumeroMazzi = numeroMazzi;
        PerfectPairs = perfectPairs;
        VentunoPiuTre = ventunoPiuTre;
        Metriche = new ReadOnlyCollection<MetricheConfrontoSideBetBlackjack>(
            [perfectPairs, ventunoPiuTre]);
    }

    public const string VersioneSchema = "blackjack-side-bet-comparison-v1";

    public string ScenarioId { get; }

    public string CategoriaScenario { get; }

    public string Descrizione { get; }

    public int? NumeroMazzi { get; }

    public MetricheConfrontoSideBetBlackjack PerfectPairs { get; }

    public MetricheConfrontoSideBetBlackjack VentunoPiuTre { get; }

    public IReadOnlyList<MetricheConfrontoSideBetBlackjack> Metriche { get; }

    public int CarteResidue => PerfectPairs.CarteResidue;

    public double DifferenzaProbabilitaVincitaVentunoPiuTreMenoPerfectPairs =>
        VentunoPiuTre.ProbabilitaVincita - PerfectPairs.ProbabilitaVincita;

    public double DifferenzaMargineBancoVentunoPiuTreMenoPerfectPairs =>
        VentunoPiuTre.MargineBanco - PerfectPairs.MargineBanco;

    public double DifferenzaVarianzaVentunoPiuTreMenoPerfectPairs =>
        VentunoPiuTre.VarianzaProfittoNetto - PerfectPairs.VarianzaProfittoNetto;

    public double? DifferenzaRapportoVolatilitaRendimentoVentunoPiuTreMenoPerfectPairs =>
        PerfectPairs.RapportoVolatilitaRendimento.HasValue &&
        VentunoPiuTre.RapportoVolatilitaRendimento.HasValue
            ? VentunoPiuTre.RapportoVolatilitaRendimento.Value -
              PerfectPairs.RapportoVolatilitaRendimento.Value
            : null;

    public MetricheConfrontoSideBetBlackjack Trova(TipoSideBetBlackjack tipoSideBet) =>
        Metriche.Single(metriche => metriche.TipoSideBet == tipoSideBet);
}

public sealed class ScenarioComposizioneResiduaSideBetBlackjack
{
    public ScenarioComposizioneResiduaSideBetBlackjack(
        string id,
        string descrizione,
        IEnumerable<Carta> carteResidue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(descrizione);
        ArgumentNullException.ThrowIfNull(carteResidue);

        var copia = new List<Carta>();
        foreach (Carta? carta in carteResidue)
        {
            if (carta is null)
            {
                throw new ArgumentException(
                    "La composizione residua non puo contenere carte nulle.",
                    nameof(carteResidue));
            }

            if (carta.IsJolly)
            {
                throw new ArgumentException(
                    "Il confronto delle side bet non ammette jolly.",
                    nameof(carteResidue));
            }

            copia.Add(carta);
        }

        if (copia.Count < 3)
        {
            throw new ArgumentException(
                "Sono necessarie almeno tre carte residue per confrontare entrambe le side bet.",
                nameof(carteResidue));
        }

        Id = id;
        Descrizione = descrizione;
        CarteResidue = new ReadOnlyCollection<Carta>(copia.ToArray());
    }

    public string Id { get; }

    public string Descrizione { get; }

    public IReadOnlyList<Carta> CarteResidue { get; }
}

public sealed record SensibilitaPaytableSideBetBlackjack(
    string ScenarioId,
    string DescrizioneScenario,
    int? NumeroMazzi,
    int CarteResidue,
    TipoSideBetBlackjack TipoSideBet,
    string Esito,
    decimal MoltiplicatoreBase,
    double ProbabilitaEsito,
    double DeltaValoreAttesoPerIncrementoUnitario,
    double DeltaRitornoAttesoPerIncrementoUnitario,
    double DeltaMargineBancoPerIncrementoUnitario,
    double DeltaVarianzaPerIncrementoUnitario,
    double DeltaDeviazioneStandardPerIncrementoUnitario);

public sealed class RisultatoSensibilitaPaytableSideBetBlackjack
{
    internal RisultatoSensibilitaPaytableSideBetBlackjack(
        RisultatoConfrontoSideBetBlackjack riferimento,
        IReadOnlyList<SensibilitaPaytableSideBetBlackjack> sensibilita)
    {
        Riferimento = riferimento;
        Sensibilita = new ReadOnlyCollection<SensibilitaPaytableSideBetBlackjack>(sensibilita.ToArray());
    }

    public const string VersioneSchema = "blackjack-side-bet-paytable-sensitivity-v1";

    public RisultatoConfrontoSideBetBlackjack Riferimento { get; }

    public IReadOnlyList<SensibilitaPaytableSideBetBlackjack> Sensibilita { get; }

    public SensibilitaPaytableSideBetBlackjack Trova(
        TipoSideBetBlackjack tipoSideBet,
        string esito)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(esito);
        return Sensibilita.Single(elemento =>
            elemento.TipoSideBet == tipoSideBet &&
            string.Equals(elemento.Esito, esito, StringComparison.Ordinal));
    }
}

public sealed record RigaDatasetConfrontoSideBetBlackjack(
    string ScenarioId,
    string CategoriaScenario,
    string Descrizione,
    int? NumeroMazzi,
    MetricheConfrontoSideBetBlackjack Metriche);

public sealed class DatasetDidatticoConfrontoSideBetBlackjack
{
    internal DatasetDidatticoConfrontoSideBetBlackjack(
        IReadOnlyList<RigaDatasetConfrontoSideBetBlackjack> confronti,
        IReadOnlyList<SensibilitaPaytableSideBetBlackjack> sensibilitaPaytable)
    {
        Confronti = new ReadOnlyCollection<RigaDatasetConfrontoSideBetBlackjack>(confronti.ToArray());
        SensibilitaPaytable = new ReadOnlyCollection<SensibilitaPaytableSideBetBlackjack>(
            sensibilitaPaytable.ToArray());
    }

    public const string VersioneSchema = "blackjack-side-bet-didactic-dataset-v1";

    public string Schema => VersioneSchema;

    public IReadOnlyList<RigaDatasetConfrontoSideBetBlackjack> Confronti { get; }

    public IReadOnlyList<SensibilitaPaytableSideBetBlackjack> SensibilitaPaytable { get; }

    public string DefinizioneRapportoVolatilitaRendimento =>
        "deviazione standard del profitto netto divisa per il valore assoluto dell'EV netto; null quando l'EV e zero";

    public string NotaNeutralita =>
        "Il dataset confronta proprieta matematiche e non contiene raccomandazioni di puntata.";
}
