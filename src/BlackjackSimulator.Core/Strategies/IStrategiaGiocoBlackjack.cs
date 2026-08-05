using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Strategies;

public interface IStrategiaGiocoBlackjack
{
    string Nome { get; }

    AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto);
}
