using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public sealed class CampionatoreRoundBlackjack : IOsservatoreRoundBlackjack
{
    private readonly int _numeroRoundTotali;
    private readonly HashSet<int> _indiciDaCampionare;
    private readonly List<CampioneRoundBlackjack> _campioni = [];

    public CampionatoreRoundBlackjack(int numeroRoundTotali, int massimoPunti)
    {
        _indiciDaCampionare = PianificatoreCampionamentoRound.CreaIndici(
            numeroRoundTotali,
            massimoPunti);
        _numeroRoundTotali = numeroRoundTotali;
    }

    public IReadOnlyList<CampioneRoundBlackjack> Campioni => _campioni.AsReadOnly();

    public void Osserva(CampioneRoundBlackjack campione)
    {
        ArgumentNullException.ThrowIfNull(campione);
        if (campione.IndiceRound <= 0 || campione.IndiceRound > _numeroRoundTotali)
        {
            throw new ArgumentOutOfRangeException(nameof(campione));
        }

        if (_indiciDaCampionare.Contains(campione.IndiceRound))
        {
            _campioni.Add(campione);
        }
    }

}
