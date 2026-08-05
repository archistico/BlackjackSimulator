using BlackjackSimulator.Core.Simulation;
using BlackjackSimulator.Core.Strategies;

namespace BlackjackSimulator.Core.Casino;

public sealed record ConfigurazioneGiocatoreCasinoBlackjack
{
    public ConfigurazioneGiocatoreCasinoBlackjack(
        string nome,
        IStrategiaGiocoBlackjack strategiaGioco,
        IStrategiaPuntataBlackjack strategiaPuntata,
        IStrategiaAssicurazioneBlackjack? strategiaAssicurazione = null,
        decimal puntataPerfectPairs = 0m,
        decimal puntataVentunoPiuTre = 0m)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        ArgumentNullException.ThrowIfNull(strategiaGioco);
        ArgumentNullException.ThrowIfNull(strategiaPuntata);
        if (puntataPerfectPairs < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataPerfectPairs));
        }

        if (puntataVentunoPiuTre < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataVentunoPiuTre));
        }

        Nome = nome.Trim();
        StrategiaGioco = strategiaGioco;
        StrategiaPuntata = strategiaPuntata;
        StrategiaAssicurazione = strategiaAssicurazione ?? new StrategiaAssicurazioneMaiBlackjack();
        PuntataPerfectPairs = puntataPerfectPairs;
        PuntataVentunoPiuTre = puntataVentunoPiuTre;
    }

    public string Nome { get; }

    public IStrategiaGiocoBlackjack StrategiaGioco { get; }

    public IStrategiaPuntataBlackjack StrategiaPuntata { get; }

    public IStrategiaAssicurazioneBlackjack StrategiaAssicurazione { get; }

    public decimal PuntataPerfectPairs { get; }

    public decimal PuntataVentunoPiuTre { get; }
}
