namespace BlackjackSimulator.Core.Casino;

public interface IStrategiaAssicurazioneBlackjack
{
    string Nome { get; }

    decimal DeterminaPuntata(ContestoAssicurazioneBlackjack contesto);
}
