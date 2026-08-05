using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public sealed record ConfigurazioneReportDidattico
{
    public ConfigurazioneReportDidattico(
        ConfigurazioneSessioneBlackjack sessionePrincipale,
        TipoStrategiaReportDidattico strategiaPrincipale,
        decimal unitaBase,
        int unitaMassimeSpread = 8,
        int numeroSessioniDistribuzione = 100,
        int roundPerSessioneDistribuzione = 1000,
        int massimoPuntiAndamento = 500,
        int numeroGiocatoriCasino = 3,
        decimal puntataPerfectPairs = 1m,
        decimal puntataVentunoPiuTre = 1m)
    {
        ArgumentNullException.ThrowIfNull(sessionePrincipale);
        if (!Enum.IsDefined(typeof(TipoStrategiaReportDidattico), strategiaPrincipale))
        {
            throw new ArgumentOutOfRangeException(nameof(strategiaPrincipale));
        }

        if (unitaBase <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(unitaBase));
        }

        if (unitaMassimeSpread is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(unitaMassimeSpread));
        }

        if (numeroSessioniDistribuzione is < 2 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroSessioniDistribuzione));
        }

        if (roundPerSessioneDistribuzione is < 1 or > 10_000_000)
        {
            throw new ArgumentOutOfRangeException(nameof(roundPerSessioneDistribuzione));
        }

        if (massimoPuntiAndamento is < 10 or > 10000)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoPuntiAndamento));
        }

        if (numeroGiocatoriCasino is < 1 or > 7)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroGiocatoriCasino));
        }

        if (puntataPerfectPairs < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataPerfectPairs));
        }

        if (puntataVentunoPiuTre < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataVentunoPiuTre));
        }

        SessionePrincipale = sessionePrincipale;
        StrategiaPrincipale = strategiaPrincipale;
        UnitaBase = unitaBase;
        UnitaMassimeSpread = unitaMassimeSpread;
        NumeroSessioniDistribuzione = numeroSessioniDistribuzione;
        RoundPerSessioneDistribuzione = roundPerSessioneDistribuzione;
        MassimoPuntiAndamento = massimoPuntiAndamento;
        NumeroGiocatoriCasino = numeroGiocatoriCasino;
        PuntataPerfectPairs = puntataPerfectPairs;
        PuntataVentunoPiuTre = puntataVentunoPiuTre;
    }

    public ConfigurazioneSessioneBlackjack SessionePrincipale { get; }
    public TipoStrategiaReportDidattico StrategiaPrincipale { get; }
    public decimal UnitaBase { get; }
    public int UnitaMassimeSpread { get; }
    public int NumeroSessioniDistribuzione { get; }
    public int RoundPerSessioneDistribuzione { get; }
    public int MassimoPuntiAndamento { get; }
    public int NumeroGiocatoriCasino { get; }
    public decimal PuntataPerfectPairs { get; }
    public decimal PuntataVentunoPiuTre { get; }
}
