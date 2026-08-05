namespace BlackjackSimulator.Core.Cards;

public sealed record Carta
{
    public Carta(Rango rango, Seme? seme)
    {
        if (!Enum.IsDefined(rango))
        {
            throw new ArgumentOutOfRangeException(nameof(rango), rango, "Rango non riconosciuto.");
        }

        if (seme.HasValue && !Enum.IsDefined(seme.Value))
        {
            throw new ArgumentOutOfRangeException(nameof(seme), seme, "Seme non riconosciuto.");
        }

        if (rango == Rango.Jolly && seme.HasValue)
        {
            throw new ArgumentException("Un jolly non deve avere un seme.", nameof(seme));
        }

        if (rango != Rango.Jolly && !seme.HasValue)
        {
            throw new ArgumentException("Una carta ordinaria deve avere un seme.", nameof(seme));
        }

        Rango = rango;
        Seme = seme;
    }

    public Rango Rango { get; }

    public Seme? Seme { get; }

    public bool IsJolly => Rango == Rango.Jolly;

    public int Valore => Rango switch
    {
        Rango.Jolly => 0,
        Rango.Fante or Rango.Donna or Rango.Re => 10,
        _ => (int)Rango
    };

    public static Carta CreaJolly() => new(Rango.Jolly, null);

    public override string ToString()
    {
        if (IsJolly)
        {
            return "🃏 Jolly";
        }

        Seme seme = Seme!.Value;
        return $"{Rango} di {seme.Simbolo()} {seme}";
    }
}
