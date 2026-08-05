using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Strategies;

public sealed class StrategiaCasualeBlackjack : IStrategiaGiocoBlackjack
{
    private readonly Random _random;

    public StrategiaCasualeBlackjack(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _random = random;
    }

    public string Nome => "Casuale";

    public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        AzioneGiocatoreBlackjack[] azioni = contesto.AzioniConsentite.ToArray();
        return azioni[_random.Next(azioni.Length)];
    }
}
