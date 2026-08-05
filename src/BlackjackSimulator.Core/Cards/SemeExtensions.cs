namespace BlackjackSimulator.Core.Cards;

public static class SemeExtensions
{
    public static string Simbolo(this Seme seme) => seme switch
    {
        Seme.Cuori => "♥",
        Seme.Quadri => "♦",
        Seme.Fiori => "♣",
        Seme.Picche => "♠",
        _ => throw new ArgumentOutOfRangeException(nameof(seme), seme, "Seme non riconosciuto.")
    };
}
