using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.ConsoleApp;

internal readonly record struct SegmentoCartaAscii(string Testo, Carta? Carta);

/// <summary>
/// Compone le carte come disegni testuali, senza scrivere sulla console.
/// Molti terminali mostrano i semi come emoji larghe quasi due colonne: ogni seme e quindi
/// sempre seguito da uno spazio, altrimenti coprirebbe il carattere alla sua destra.
/// </summary>
internal static class DisegnatoreCarteAscii
{
    public const int LarghezzaCarta = 11;
    public const int AltezzaCarta = 7;

    // Colonne lasciate visibili di una carta coperta in parte dalla successiva: bordo, rango, seme e spazio.
    private const int ColonneVisibiliSovrapposta = 5;
    private const int LarghezzaInterna = LarghezzaCarta - 2;

    public static IReadOnlyList<string> DisegnaCarta(Carta carta)
    {
        ArgumentNullException.ThrowIfNull(carta);
        string angolo = carta.IsJolly ? "JOLLY" : PresentatoreTavoloTuiBlackjack.FormattaCarta(carta);
        string[] figura = DisegnaFigura(carta);
        return Incornicia(
            angolo.PadRight(LarghezzaInterna),
            figura[0],
            figura[1],
            figura[2],
            (angolo + " ").PadLeft(LarghezzaInterna));
    }

    public static IReadOnlyList<string> DisegnaDorso()
    {
        string trama = new('░', LarghezzaInterna);
        return Incornicia(trama, trama, "░░░ ? ░░░", trama, trama);
    }

    /// <summary>
    /// Affianca le carte; se non entrano nella larghezza le sovrappone e, solo come ultima risorsa, va a capo.
    /// </summary>
    public static IReadOnlyList<IReadOnlyList<SegmentoCartaAscii>> ComponiMano(
        IEnumerable<Carta> carte,
        bool conCartaCoperta,
        int larghezzaMassima)
    {
        ArgumentNullException.ThrowIfNull(carte);
        var elementi = new List<(Carta? Carta, IReadOnlyList<string> Righe)>();
        foreach (Carta carta in carte)
        {
            elementi.Add((carta, DisegnaCarta(carta)));
        }

        if (conCartaCoperta)
        {
            elementi.Add((null, DisegnaDorso()));
        }

        bool affiancate = (elementi.Count * (LarghezzaCarta + 1)) - 1 <= larghezzaMassima;
        int cartePerFila = affiancate
            ? Math.Max(1, elementi.Count)
            : Math.Max(1, ((larghezzaMassima - LarghezzaCarta) / ColonneVisibiliSovrapposta) + 1);

        var risultato = new List<IReadOnlyList<SegmentoCartaAscii>>();
        foreach ((Carta? Carta, IReadOnlyList<string> Righe)[] fila in elementi.Chunk(cartePerFila))
        {
            for (int riga = 0; riga < AltezzaCarta; riga++)
            {
                var segmenti = new List<SegmentoCartaAscii>(fila.Length);
                for (int indice = 0; indice < fila.Length; indice++)
                {
                    string testo = fila[indice].Righe[riga];
                    if (indice < fila.Length - 1)
                    {
                        testo = affiancate ? testo + " " : RitagliaSovrapposta(testo);
                    }

                    segmenti.Add(new SegmentoCartaAscii(testo, fila[indice].Carta));
                }

                risultato.Add(segmenti);
            }
        }

        return risultato;
    }

    private static string RitagliaSovrapposta(string riga)
    {
        string visibile = riga[..ColonneVisibiliSovrapposta];

        // Un seme sull'ultima colonna visibile coprirebbe il bordo della carta successiva.
        return Enum.GetValues<Seme>().Any(seme => visibile.EndsWith(seme.Simbolo(), StringComparison.Ordinal))
            ? visibile[..^1] + " "
            : visibile;
    }

    private static string[] Incornicia(params string[] righeInterne)
    {
        string bordo = new('─', LarghezzaInterna);
        return
        [
            $"┌{bordo}┐",
            .. righeInterne.Select(riga => $"│{riga}│"),
            $"└{bordo}┘"
        ];
    }

    private static string[] DisegnaFigura(Carta carta)
    {
        // Il simbolo # indica la posizione del seme.
        string[] modello = carta.Rango switch
        {
            Rango.Jolly => ["  \\o/o/  ", "  (^_^)  ", "   \\_/   "],
            Rango.Asso => [Semi(0), Semi(1), Semi(0)],
            Rango.Due => [Semi(1), Semi(0), Semi(1)],
            Rango.Tre => [Semi(1), Semi(1), Semi(1)],
            Rango.Quattro => [Semi(2), Semi(0), Semi(2)],
            Rango.Cinque => [Semi(2), Semi(1), Semi(2)],
            Rango.Sei => [Semi(2), Semi(2), Semi(2)],
            Rango.Sette => [Semi(2), Semi(3), Semi(2)],
            Rango.Otto => [Semi(3), Semi(2), Semi(3)],
            Rango.Nove => [Semi(3), Semi(3), Semi(3)],
            Rango.Dieci => [Semi(3), Semi(4), Semi(3)],
            Rango.Fante => ["   ,-~   ", "  (o_o)  ", "  / # \\  "],
            Rango.Donna => ["  .ooo.  ", " {(^.^)} ", " /) # (\\ "],
            Rango.Re => ["  \\WWW/  ", "  [o_o]  ", " /{ # }\\ "],
            _ => throw new ArgumentOutOfRangeException(nameof(carta), carta.Rango, "Rango non riconosciuto.")
        };

        string simbolo = carta.Seme?.Simbolo() ?? string.Empty;
        return modello.Select(riga => riga.Replace("#", simbolo, StringComparison.Ordinal)).ToArray();
    }

    private static string Semi(int quantita) => quantita switch
    {
        0 => "         ",
        1 => "    #    ",
        2 => "  #   #  ",
        3 => "  # # #  ",
        4 => " # # # # ",
        _ => throw new ArgumentOutOfRangeException(nameof(quantita))
    };
}
