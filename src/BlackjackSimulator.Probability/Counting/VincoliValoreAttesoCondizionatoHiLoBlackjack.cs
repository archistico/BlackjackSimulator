namespace BlackjackSimulator.Probability.Counting;

public enum MetodoIntegrazioneEvCondizionatoHiLoBlackjack
{
    Esatto = 0,
    CampionamentoPosteriore = 1
}

/// <summary>
/// Limiti dell'integrazione M14.2. Nessun metodo approssimato viene scelto implicitamente:
/// il chiamante dichiara enumerazione esatta oppure campionamento posteriore.
/// </summary>
public sealed class VincoliValoreAttesoCondizionatoHiLoBlackjack
{
    public VincoliValoreAttesoCondizionatoHiLoBlackjack(
        MetodoIntegrazioneEvCondizionatoHiLoBlackjack metodo,
        int massimoStatiPosterioriEsatti = 10_000,
        int numeroCampioni = 256,
        int seed = 12_345,
        int? massimoStatiMotorePerComposizione = 5_000_000,
        CancellationToken cancellationToken = default)
    {
        if (!Enum.IsDefined(metodo))
        {
            throw new ArgumentOutOfRangeException(nameof(metodo));
        }

        if (massimoStatiPosterioriEsatti <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massimoStatiPosterioriEsatti),
                massimoStatiPosterioriEsatti,
                "Il limite degli stati posteriori esatti deve essere positivo.");
        }

        if (numeroCampioni < 2)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numeroCampioni),
                numeroCampioni,
                "Il campionamento richiede almeno due composizioni.");
        }

        if (massimoStatiMotorePerComposizione is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(massimoStatiMotorePerComposizione),
                massimoStatiMotorePerComposizione,
                "Il budget M12 per composizione deve essere positivo quando specificato.");
        }

        Metodo = metodo;
        MassimoStatiPosterioriEsatti = massimoStatiPosterioriEsatti;
        NumeroCampioni = numeroCampioni;
        Seed = seed;
        MassimoStatiMotorePerComposizione = massimoStatiMotorePerComposizione;
        CancellationToken = cancellationToken;
    }

    public MetodoIntegrazioneEvCondizionatoHiLoBlackjack Metodo { get; }

    public int MassimoStatiPosterioriEsatti { get; }

    public int NumeroCampioni { get; }

    public int Seed { get; }

    public int? MassimoStatiMotorePerComposizione { get; }

    public CancellationToken CancellationToken { get; }

    public static VincoliValoreAttesoCondizionatoHiLoBlackjack CreaEsatti(
        int massimoStatiPosterioriEsatti = 10_000,
        int? massimoStatiMotorePerComposizione = 5_000_000,
        CancellationToken cancellationToken = default) => new(
            MetodoIntegrazioneEvCondizionatoHiLoBlackjack.Esatto,
            massimoStatiPosterioriEsatti: massimoStatiPosterioriEsatti,
            numeroCampioni: 2,
            seed: 12_345,
            massimoStatiMotorePerComposizione: massimoStatiMotorePerComposizione,
            cancellationToken: cancellationToken);

    public static VincoliValoreAttesoCondizionatoHiLoBlackjack CreaCampionamento(
        int numeroCampioni = 256,
        int seed = 12_345,
        int? massimoStatiMotorePerComposizione = 5_000_000,
        CancellationToken cancellationToken = default) => new(
            MetodoIntegrazioneEvCondizionatoHiLoBlackjack.CampionamentoPosteriore,
            massimoStatiPosterioriEsatti: 1,
            numeroCampioni: numeroCampioni,
            seed: seed,
            massimoStatiMotorePerComposizione: massimoStatiMotorePerComposizione,
            cancellationToken: cancellationToken);
}
