using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.ConsoleApp;

internal static class ConsoleCartaWriter
{
    private const int LarghezzaPredefinita = 80;
    private const string Rientro = "  ";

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

    public static void WriteMano(IEnumerable<Carta> carte, bool conCartaCoperta = false)
    {
        // L'ultima colonna resta libera per evitare l'a capo automatico del terminale.
        int larghezza = LarghezzaTerminale() - Rientro.Length - 1;
        foreach (IReadOnlyList<SegmentoCartaAscii> riga in
                 DisegnatoreCarteAscii.ComponiMano(carte, conCartaCoperta, larghezza))
        {
            Console.Write(Rientro);
            foreach (SegmentoCartaAscii segmento in riga)
            {
                ScriviSegmento(segmento);
            }

            Console.WriteLine();
        }
    }

    private static void ScriviSegmento(SegmentoCartaAscii segmento)
    {
        if (Console.IsOutputRedirected)
        {
            Console.Write(segmento.Testo);
            return;
        }

        ConsoleColor coloreOriginale = Console.ForegroundColor;
        try
        {
            Console.ForegroundColor = segmento.Carta is null
                ? ConsoleColor.DarkCyan
                : ColorePer(segmento.Carta);
            Console.Write(segmento.Testo);
        }
        finally
        {
            Console.ForegroundColor = coloreOriginale;
        }
    }

    private static int LarghezzaTerminale()
    {
        if (Console.IsOutputRedirected)
        {
            return LarghezzaPredefinita;
        }

        try
        {
            return Console.WindowWidth > 0 ? Console.WindowWidth : LarghezzaPredefinita;
        }
        catch (IOException)
        {
            return LarghezzaPredefinita;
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
