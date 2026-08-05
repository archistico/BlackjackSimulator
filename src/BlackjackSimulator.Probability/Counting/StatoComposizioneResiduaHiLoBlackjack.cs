using System.Numerics;

namespace BlackjackSimulator.Probability.Counting;

public sealed record StatoComposizioneResiduaHiLoBlackjack
{
    internal StatoComposizioneResiduaHiLoBlackjack(
        int carteBasseRimaste,
        int carteNeutreRimaste,
        int carteAlteRimaste,
        BigInteger pesoCombinatorio,
        double probabilita)
    {
        if (carteBasseRimaste < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteBasseRimaste));
        }

        if (carteNeutreRimaste < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteNeutreRimaste));
        }

        if (carteAlteRimaste < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteAlteRimaste));
        }

        if (pesoCombinatorio <= BigInteger.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pesoCombinatorio));
        }

        if (!double.IsFinite(probabilita) || probabilita is < 0d or > 1d)
        {
            throw new ArgumentOutOfRangeException(nameof(probabilita));
        }

        CarteBasseRimaste = carteBasseRimaste;
        CarteNeutreRimaste = carteNeutreRimaste;
        CarteAlteRimaste = carteAlteRimaste;
        PesoCombinatorio = pesoCombinatorio;
        Probabilita = probabilita;
    }

    public int CarteBasseRimaste { get; }

    public int CarteNeutreRimaste { get; }

    public int CarteAlteRimaste { get; }

    public int TotaleCarteRimaste => checked(
        CarteBasseRimaste + CarteNeutreRimaste + CarteAlteRimaste);

    /// <summary>
    /// Numero esatto di sottoinsiemi osservati che conducono a questo stato.
    /// </summary>
    public BigInteger PesoCombinatorio { get; }

    public double Probabilita { get; }
}
