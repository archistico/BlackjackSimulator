using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Probability.Dealer;

public enum CategoriaCartaBlackjack
{
    Asso = 1,
    Due = 2,
    Tre = 3,
    Quattro = 4,
    Cinque = 5,
    Sei = 6,
    Sette = 7,
    Otto = 8,
    Nove = 9,
    Dieci = 10
}

public static class CategoriaCartaBlackjackExtensions
{
    public static CategoriaCartaBlackjack DaRango(Rango rango)
    {
        if (!Enum.IsDefined(rango) || rango == Rango.Jolly)
        {
            throw new ArgumentOutOfRangeException(
                nameof(rango),
                rango,
                "Il rango deve rappresentare una carta ordinaria da Blackjack.");
        }

        return rango switch
        {
            Rango.Asso => CategoriaCartaBlackjack.Asso,
            Rango.Due => CategoriaCartaBlackjack.Due,
            Rango.Tre => CategoriaCartaBlackjack.Tre,
            Rango.Quattro => CategoriaCartaBlackjack.Quattro,
            Rango.Cinque => CategoriaCartaBlackjack.Cinque,
            Rango.Sei => CategoriaCartaBlackjack.Sei,
            Rango.Sette => CategoriaCartaBlackjack.Sette,
            Rango.Otto => CategoriaCartaBlackjack.Otto,
            Rango.Nove => CategoriaCartaBlackjack.Nove,
            Rango.Dieci or Rango.Fante or Rango.Donna or Rango.Re => CategoriaCartaBlackjack.Dieci,
            _ => throw new ArgumentOutOfRangeException(nameof(rango), rango, "Rango non supportato.")
        };
    }

    internal static int Indice(this CategoriaCartaBlackjack categoria)
    {
        if (!Enum.IsDefined(categoria))
        {
            throw new ArgumentOutOfRangeException(nameof(categoria), categoria, "Categoria non riconosciuta.");
        }

        return (int)categoria - 1;
    }
}
