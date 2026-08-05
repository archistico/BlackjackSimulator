namespace BlackjackSimulator.Core.Casino;

public sealed class StrategiaAssicurazioneMaiBlackjack : IStrategiaAssicurazioneBlackjack
{
    public string Nome => "Mai assicurazione";

    public decimal DeterminaPuntata(ContestoAssicurazioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return 0m;
    }
}

public sealed class StrategiaAssicurazioneSempreBlackjack : IStrategiaAssicurazioneBlackjack
{
    public string Nome => "Sempre assicurazione massima";

    public decimal DeterminaPuntata(ContestoAssicurazioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return contesto.PuntataMassima;
    }
}

public sealed class StrategiaAssicurazioneHiLoBlackjack : IStrategiaAssicurazioneBlackjack
{
    public StrategiaAssicurazioneHiLoBlackjack(int sogliaTrueCount = 3)
    {
        SogliaTrueCount = sogliaTrueCount;
    }

    public int SogliaTrueCount { get; }

    public string Nome => $"Assicurazione Hi-Lo TC>={SogliaTrueCount}";

    public decimal DeterminaPuntata(ContestoAssicurazioneBlackjack contesto)
    {
        ArgumentNullException.ThrowIfNull(contesto);
        return contesto.ConteggioHiLo?.TrueCountIntero >= SogliaTrueCount
            ? contesto.PuntataMassima
            : 0m;
    }
}
