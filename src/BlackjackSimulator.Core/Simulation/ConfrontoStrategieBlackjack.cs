using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Simulation;

public static class ConfrontoStrategieBlackjack
{
    public static IReadOnlyList<RisultatoSessioneBlackjack> Esegui(
        ConfigurazioneSessioneBlackjack configurazione,
        IStrategiaPuntataBlackjack strategiaPuntata)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        ArgumentNullException.ThrowIfNull(strategiaPuntata);

        var runner = new RunnerSessioneBlackjack();
        IStrategiaGiocoBlackjack[] strategie =
        [
            new StrategiaCasualeBlackjack(new Random(configurazione.Seed ^ 0x4B1AC)),
            new StrategiaIngenuaBlackjack(),
            new StrategiaBaseBlackjack()
        ];

        return Array.AsReadOnly(strategie
            .Select(strategia => runner.Esegui(configurazione, strategia, strategiaPuntata))
            .ToArray());
    }
}
