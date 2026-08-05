using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Strategies;

/// <summary>
/// Politica volutamente semplice: chiede carta sotto 17 e sta da 17 in su.
/// Ignora split, raddoppio e resa, cosi costituisce un riferimento didattico.
/// </summary>
public sealed class StrategiaIngenuaBlackjack : IStrategiaGiocoBlackjack
{
    public string Nome => "Ingenua: Hit sotto 17";

    public AzioneGiocatoreBlackjack ScegliAzione(ContestoDecisioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);

        if (contesto.Totale < 17 &&
            contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Hit))
        {
            return AzioneGiocatoreBlackjack.Hit;
        }

        if (contesto.AzioniConsentite.Contains(AzioneGiocatoreBlackjack.Stand))
        {
            return AzioneGiocatoreBlackjack.Stand;
        }

        return contesto.AzioniConsentite.First();
    }
}
