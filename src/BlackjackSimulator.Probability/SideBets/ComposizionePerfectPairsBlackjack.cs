using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Probability.SideBets;

public sealed record ConteggioCartaPerfectPairsBlackjack
{
    public ConteggioCartaPerfectPairsBlackjack(Rango rango, Seme seme, int quantita)
    {
        if (!Enum.IsDefined(rango) || rango == Rango.Jolly)
        {
            throw new ArgumentOutOfRangeException(nameof(rango), rango, "Perfect Pairs ammette soltanto ranghi ordinari.");
        }

        if (!Enum.IsDefined(seme))
        {
            throw new ArgumentOutOfRangeException(nameof(seme), seme, "Seme non riconosciuto.");
        }

        if (quantita < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantita), quantita, "La quantita non puo essere negativa.");
        }

        Rango = rango;
        Seme = seme;
        Quantita = quantita;
    }

    public Rango Rango { get; }

    public Seme Seme { get; }

    public int Quantita { get; }
}

public sealed class ComposizionePerfectPairsBlackjack
{
    private static readonly Rango[] RanghiOrdinari =
    [
        Rango.Asso,
        Rango.Due,
        Rango.Tre,
        Rango.Quattro,
        Rango.Cinque,
        Rango.Sei,
        Rango.Sette,
        Rango.Otto,
        Rango.Nove,
        Rango.Dieci,
        Rango.Fante,
        Rango.Donna,
        Rango.Re
    ];

    private static readonly Seme[] Semi = Enum.GetValues<Seme>();
    private readonly int[,] _conteggi;

    private ComposizionePerfectPairsBlackjack(int[,] conteggi, int carteTotali)
    {
        _conteggi = conteggi;
        CarteTotali = carteTotali;

        ConteggioCartaPerfectPairsBlackjack[] voci = (
            from rango in RanghiOrdinari
            from seme in Semi
            let quantita = conteggi[IndiceRango(rango), (int)seme]
            where quantita > 0
            select new ConteggioCartaPerfectPairsBlackjack(rango, seme, quantita)).ToArray();
        Voci = new ReadOnlyCollection<ConteggioCartaPerfectPairsBlackjack>(voci);
    }

    public int CarteTotali { get; }

    public IReadOnlyList<ConteggioCartaPerfectPairsBlackjack> Voci { get; }

    public static ComposizionePerfectPairsBlackjack DaNumeroMazzi(int numeroMazzi)
    {
        if (numeroMazzi is < ConfigurazioneSabot.MinimoMazzi or > ConfigurazioneSabot.MassimoMazzi)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numeroMazzi),
                numeroMazzi,
                $"Il numero di mazzi deve essere compreso tra {ConfigurazioneSabot.MinimoMazzi} e {ConfigurazioneSabot.MassimoMazzi}.");
        }

        IEnumerable<ConteggioCartaPerfectPairsBlackjack> voci =
            from rango in RanghiOrdinari
            from seme in Semi
            select new ConteggioCartaPerfectPairsBlackjack(rango, seme, numeroMazzi);
        return DaConteggi(voci);
    }

    public static ComposizionePerfectPairsBlackjack DaCarte(IEnumerable<Carta> carte)
    {
        ArgumentNullException.ThrowIfNull(carte);
        var conteggi = new Dictionary<(Rango Rango, Seme Seme), int>();

        foreach (Carta? carta in carte)
        {
            if (carta is null)
            {
                throw new ArgumentException("La collezione non puo contenere carte nulle.", nameof(carte));
            }

            if (carta.IsJolly)
            {
                throw new ArgumentException("Perfect Pairs non ammette jolly.", nameof(carte));
            }

            var chiave = (carta.Rango, carta.Seme!.Value);
            conteggi.TryGetValue(chiave, out int quantita);
            conteggi[chiave] = checked(quantita + 1);
        }

        return DaConteggi(conteggi.Select(voce =>
            new ConteggioCartaPerfectPairsBlackjack(voce.Key.Rango, voce.Key.Seme, voce.Value)));
    }

    public static ComposizionePerfectPairsBlackjack DaConteggi(
        IEnumerable<ConteggioCartaPerfectPairsBlackjack> conteggi)
    {
        ArgumentNullException.ThrowIfNull(conteggi);
        var matrice = new int[RanghiOrdinari.Length, Semi.Length];
        var identitaViste = new HashSet<(Rango Rango, Seme Seme)>();
        int totale = 0;

        foreach (ConteggioCartaPerfectPairsBlackjack? voce in conteggi)
        {
            if (voce is null)
            {
                throw new ArgumentException("La collezione non puo contenere conteggi nulli.", nameof(conteggi));
            }

            if (!identitaViste.Add((voce.Rango, voce.Seme)))
            {
                throw new ArgumentException(
                    $"La carta {voce.Rango} di {voce.Seme} e dichiarata piu volte.",
                    nameof(conteggi));
            }

            matrice[IndiceRango(voce.Rango), (int)voce.Seme] = voce.Quantita;
            totale = checked(totale + voce.Quantita);
        }

        return new ComposizionePerfectPairsBlackjack(matrice, totale);
    }

    public int Conteggio(Rango rango, Seme seme)
    {
        if (!Enum.IsDefined(rango) || rango == Rango.Jolly)
        {
            throw new ArgumentOutOfRangeException(nameof(rango), rango, "Perfect Pairs ammette soltanto ranghi ordinari.");
        }

        if (!Enum.IsDefined(seme))
        {
            throw new ArgumentOutOfRangeException(nameof(seme), seme, "Seme non riconosciuto.");
        }

        return _conteggi[IndiceRango(rango), (int)seme];
    }

    internal int[] CreaVettoreConteggi()
    {
        var risultato = new int[RanghiOrdinari.Length * Semi.Length];
        int indice = 0;
        foreach (Rango rango in RanghiOrdinari)
        {
            foreach (Seme seme in Semi)
            {
                risultato[indice++] = Conteggio(rango, seme);
            }
        }

        return risultato;
    }

    internal static Carta CartaDaIndice(int indice)
    {
        if (indice < 0 || indice >= RanghiOrdinari.Length * Semi.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(indice));
        }

        Rango rango = RanghiOrdinari[indice / Semi.Length];
        Seme seme = Semi[indice % Semi.Length];
        return new Carta(rango, seme);
    }

    private static int IndiceRango(Rango rango) => (int)rango - 1;
}
