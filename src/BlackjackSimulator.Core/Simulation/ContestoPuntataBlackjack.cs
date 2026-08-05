using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Simulation;

public sealed record ContestoPuntataBlackjack
{
    public ContestoPuntataBlackjack(
        int indiceRound,
        decimal profittoCumulativo,
        decimal totalePuntato,
        int roundDallUltimoMescolamento,
        StatoConteggioHiLo? conteggioHiLo = null)
    {
        if (indiceRound < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(indiceRound));
        }

        if (totalePuntato < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(totalePuntato));
        }

        if (roundDallUltimoMescolamento < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(roundDallUltimoMescolamento));
        }

        IndiceRound = indiceRound;
        ProfittoCumulativo = profittoCumulativo;
        TotalePuntato = totalePuntato;
        RoundDallUltimoMescolamento = roundDallUltimoMescolamento;
        ConteggioHiLo = conteggioHiLo;
    }

    public int IndiceRound { get; }

    public decimal ProfittoCumulativo { get; }

    public decimal TotalePuntato { get; }

    public int RoundDallUltimoMescolamento { get; }

    public StatoConteggioHiLo? ConteggioHiLo { get; }
}
