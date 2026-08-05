using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Simulation;

public static class ConfrontoConteggioBlackjack
{
    public static IReadOnlyList<RisultatoSessioneBlackjack> Esegui(
        ConfigurazioneSessioneBlackjack configurazione,
        decimal unitaBase,
        int unitaMassime = 8)
    {
        ArgumentNullException.ThrowIfNull(configurazione);
        var runner = new RunnerSessioneBlackjack();
        var puntataFissa = new StrategiaPuntataFissaBlackjack(unitaBase);
        var spread = new StrategiaPuntataSpreadHiLoBlackjack(unitaBase, unitaMassime);

        return Array.AsReadOnly(new[]
        {
            runner.Esegui(configurazione, new StrategiaBaseBlackjack(), puntataFissa),
            runner.Esegui(configurazione, new StrategiaConteggioHiLoBlackjack(), puntataFissa),
            runner.Esegui(configurazione, new StrategiaConteggioHiLoBlackjack(), spread)
        });
    }
}
