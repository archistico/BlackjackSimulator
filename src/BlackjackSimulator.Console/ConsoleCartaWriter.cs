using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.ConsoleApp;

internal static class ConsoleCartaWriter
{
    public static void Write(Carta carta)
    {
        if (Console.IsOutputRedirected)
        {
            Console.Write(carta);
            return;
        }

        ConsoleColor coloreOriginale = Console.ForegroundColor;

        try
        {
            Console.ForegroundColor = ColorePer(carta);
            Console.Write(carta);
        }
        finally
        {
            Console.ForegroundColor = coloreOriginale;
        }
    }

    private static ConsoleColor ColorePer(Carta carta)
    {
        if (carta.IsJolly)
        {
            return ConsoleColor.Yellow;
        }

        return carta.Seme switch
        {
            Seme.Cuori or Seme.Quadri => ConsoleColor.Red,
            Seme.Fiori or Seme.Picche => ConsoleColor.Gray,
            _ => ConsoleColor.Gray
        };
    }
}
