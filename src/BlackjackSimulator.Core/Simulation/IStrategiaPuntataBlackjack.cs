namespace BlackjackSimulator.Core.Simulation;

public interface IStrategiaPuntataBlackjack
{
    string Nome { get; }

    decimal DeterminaPuntata(ContestoPuntataBlackjack contesto);
}
