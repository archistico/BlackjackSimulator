using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Probability.Dealer;

public sealed class ComposizioneSabotBlackjack
{
    private readonly int[] _conteggi;
    private readonly int _totaleCarte;

    public ComposizioneSabotBlackjack(
        int assi,
        int due,
        int tre,
        int quattro,
        int cinque,
        int sei,
        int sette,
        int otto,
        int nove,
        int carteValoreDieci)
        : this([assi, due, tre, quattro, cinque, sei, sette, otto, nove, carteValoreDieci])
    {
    }

    private ComposizioneSabotBlackjack(int[] conteggi)
    {
        ArgumentNullException.ThrowIfNull(conteggi);

        if (conteggi.Length != 10)
        {
            throw new ArgumentException("Sono richiesti esattamente dieci conteggi di categoria.", nameof(conteggi));
        }

        int totaleCarte = 0;
        for (int indice = 0; indice < conteggi.Length; indice++)
        {
            if (conteggi[indice] < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(conteggi),
                    conteggi[indice],
                    "I conteggi delle carte non possono essere negativi.");
            }

            totaleCarte = checked(totaleCarte + conteggi[indice]);
        }

        _conteggi = (int[])conteggi.Clone();
        _totaleCarte = totaleCarte;
    }

    public int Assi => _conteggi[0];

    public int Due => _conteggi[1];

    public int Tre => _conteggi[2];

    public int Quattro => _conteggi[3];

    public int Cinque => _conteggi[4];

    public int Sei => _conteggi[5];

    public int Sette => _conteggi[6];

    public int Otto => _conteggi[7];

    public int Nove => _conteggi[8];

    public int CarteValoreDieci => _conteggi[9];

    public int TotaleCarte => _totaleCarte;

    public int this[CategoriaCartaBlackjack categoria] => _conteggi[categoria.Indice()];

    public static ComposizioneSabotBlackjack CreaStandard(int numeroMazzi)
    {
        if (numeroMazzi is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numeroMazzi),
                numeroMazzi,
                "Il numero di mazzi deve essere compreso tra 1 e 8.");
        }

        int cartePerRango = checked(numeroMazzi * 4);
        int carteValoreDieci = checked(numeroMazzi * 16);

        return new ComposizioneSabotBlackjack(
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            cartePerRango,
            carteValoreDieci);
    }

    public static ComposizioneSabotBlackjack DaCarte(IEnumerable<Carta> carte)
    {
        ArgumentNullException.ThrowIfNull(carte);

        int[] conteggi = new int[10];

        foreach (Carta carta in carte)
        {
            ArgumentNullException.ThrowIfNull(carta);

            if (carta.IsJolly)
            {
                throw new ArgumentException(
                    "La composizione Blackjack non puo contenere jolly.",
                    nameof(carte));
            }

            CategoriaCartaBlackjack categoria = CategoriaCartaBlackjackExtensions.DaRango(carta.Rango);
            conteggi[categoria.Indice()] = checked(conteggi[categoria.Indice()] + 1);
        }

        return new ComposizioneSabotBlackjack(conteggi);
    }

    public ComposizioneSabotBlackjack Rimuovi(
        CategoriaCartaBlackjack categoria,
        int quantita = 1)
    {
        if (quantita <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(quantita),
                quantita,
                "La quantita da rimuovere deve essere positiva.");
        }

        int indice = categoria.Indice();
        if (_conteggi[indice] < quantita)
        {
            throw new InvalidOperationException(
                $"Non sono disponibili {quantita} carte della categoria {categoria}.");
        }

        int[] copia = (int[])_conteggi.Clone();
        copia[indice] -= quantita;
        return new ComposizioneSabotBlackjack(copia);
    }

    internal ConteggiCategorieBlackjack CreaConteggiInterni() => new(
        Assi,
        Due,
        Tre,
        Quattro,
        Cinque,
        Sei,
        Sette,
        Otto,
        Nove,
        CarteValoreDieci);
}
