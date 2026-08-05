namespace BlackjackSimulator.Core.Cards;

public sealed record ConfigurazioneSabot
{
    public const int MinimoMazzi = 1;
    public const int MassimoMazzi = 8;

    public int NumeroMazzi { get; init; } = 6;

    public int JollyPerMazzo { get; init; }

    public double Penetrazione { get; init; } = 0.75;

    public int CartePerMazzo => 52 + JollyPerMazzo;

    public int CarteTotali => checked(NumeroMazzi * CartePerMazzo);

    public static ConfigurazioneSabot BlackjackStandard(
        int numeroMazzi = 6,
        double penetrazione = 0.75) => new()
        {
            NumeroMazzi = numeroMazzi,
            JollyPerMazzo = 0,
            Penetrazione = penetrazione
        };

    public void Valida()
    {
        if (NumeroMazzi is < MinimoMazzi or > MassimoMazzi)
        {
            throw new ArgumentOutOfRangeException(
                nameof(NumeroMazzi),
                NumeroMazzi,
                $"Il numero di mazzi deve essere compreso tra {MinimoMazzi} e {MassimoMazzi}.");
        }

        if (JollyPerMazzo < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(JollyPerMazzo),
                JollyPerMazzo,
                "Il numero di jolly non puo essere negativo.");
        }

        if (!double.IsFinite(Penetrazione) || Penetrazione <= 0 || Penetrazione > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(Penetrazione),
                Penetrazione,
                "La penetrazione deve essere maggiore di 0 e minore o uguale a 1.");
        }
    }
}
