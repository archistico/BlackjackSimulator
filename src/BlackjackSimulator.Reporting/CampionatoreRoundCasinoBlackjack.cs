using BlackjackSimulator.Core.Casino;

namespace BlackjackSimulator.Reporting;

public sealed class CampionatoreRoundCasinoBlackjack : IOsservatoreRoundCasinoBlackjack
{
    private readonly int _numeroRoundTotali;
    private readonly HashSet<int> _indiciDaCampionare;
    private readonly List<CampioneRoundCasinoBlackjack> _campioni = [];

    public CampionatoreRoundCasinoBlackjack(int numeroRoundTotali, int massimoPunti)
    {
        _indiciDaCampionare = PianificatoreCampionamentoRound.CreaIndici(
            numeroRoundTotali,
            massimoPunti);
        _numeroRoundTotali = numeroRoundTotali;
    }

    public IReadOnlyList<CampioneRoundCasinoBlackjack> Campioni => _campioni.AsReadOnly();

    public void Osserva(CampioneRoundCasinoBlackjack campione)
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
