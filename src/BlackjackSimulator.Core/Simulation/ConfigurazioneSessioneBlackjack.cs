using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Simulation;

public sealed record ConfigurazioneSessioneBlackjack
{
    public ConfigurazioneSessioneBlackjack(
        int numeroRound,
        int seed,
        ConfigurazioneSabot configurazioneSabot,
        RegoleRoundBlackjack regoleRound,
        double livelloConfidenza = 0.95)
    {
        if (numeroRound <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numeroRound),
                numeroRound,
                "Il numero di round deve essere positivo.");
        }

        ArgumentNullException.ThrowIfNull(configurazioneSabot);
        ArgumentNullException.ThrowIfNull(regoleRound);
        configurazioneSabot.Valida();

        if (!double.IsFinite(livelloConfidenza) || livelloConfidenza <= 0 || livelloConfidenza >= 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(livelloConfidenza),
                livelloConfidenza,
                "Il livello di confidenza deve essere compreso tra 0 e 1, estremi esclusi.");
        }

        NumeroRound = numeroRound;
        Seed = seed;
        ConfigurazioneSabot = configurazioneSabot;
        RegoleRound = regoleRound;
        LivelloConfidenza = livelloConfidenza;
    }

    public int NumeroRound { get; }

    public int Seed { get; }

    public ConfigurazioneSabot ConfigurazioneSabot { get; }

    public RegoleRoundBlackjack RegoleRound { get; }

    public double LivelloConfidenza { get; }
}
