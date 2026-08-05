using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Simulation;

public static class ConfrontoNumeroMazziBlackjack
{
    private static readonly int[] NumeriMazzi = [1, 2, 4, 6, 8];

    public static IReadOnlyList<RisultatoSessioneBlackjack> Esegui(
        int numeroRound,
        int seed,
        double penetrazione,
        RegoleRoundBlackjack regole,
        decimal unitaBase,
        int unitaMassime = 8,
        double livelloConfidenza = 0.95)
    {
        ArgumentNullException.ThrowIfNull(regole);
        var runner = new RunnerSessioneBlackjack();
        var risultati = new List<RisultatoSessioneBlackjack>(NumeriMazzi.Length);

        foreach (int numeroMazzi in NumeriMazzi)
        {
            var configurazione = new ConfigurazioneSessioneBlackjack(
                numeroRound,
                seed,
                ConfigurazioneSabot.BlackjackStandard(numeroMazzi, penetrazione),
                regole,
                livelloConfidenza);
            risultati.Add(runner.Esegui(
                configurazione,
                new StrategiaConteggioHiLoBlackjack(),
                new StrategiaPuntataSpreadHiLoBlackjack(unitaBase, unitaMassime)));
        }

        return risultati.AsReadOnly();
    }
}
