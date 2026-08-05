using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

public enum GruppoConteggioHiLoBlackjack
{
    Basse = 0,
    Neutre = 1,
    Alte = 2
}

public static class GruppoConteggioHiLoBlackjackExtensions
{
    public static GruppoConteggioHiLoBlackjack GruppoHiLo(
        this CategoriaCartaBlackjack categoria) => categoria switch
    {
        CategoriaCartaBlackjack.Due or
        CategoriaCartaBlackjack.Tre or
        CategoriaCartaBlackjack.Quattro or
        CategoriaCartaBlackjack.Cinque or
        CategoriaCartaBlackjack.Sei => GruppoConteggioHiLoBlackjack.Basse,

        CategoriaCartaBlackjack.Sette or
        CategoriaCartaBlackjack.Otto or
        CategoriaCartaBlackjack.Nove => GruppoConteggioHiLoBlackjack.Neutre,

        CategoriaCartaBlackjack.Asso or
        CategoriaCartaBlackjack.Dieci => GruppoConteggioHiLoBlackjack.Alte,

        _ => throw new ArgumentOutOfRangeException(nameof(categoria))
    };

    public static int ValoreHiLo(this GruppoConteggioHiLoBlackjack gruppo) => gruppo switch
    {
        GruppoConteggioHiLoBlackjack.Basse => 1,
        GruppoConteggioHiLoBlackjack.Neutre => 0,
        GruppoConteggioHiLoBlackjack.Alte => -1,
        _ => throw new ArgumentOutOfRangeException(nameof(gruppo))
    };
}
