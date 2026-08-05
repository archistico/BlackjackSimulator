using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Casino;

public static class ValutatorePuntateAggiuntiveBlackjack
{
    public static EsitoPerfectPairsBlackjack ValutaPerfectPairs(Carta prima, Carta seconda)
    {
        VerificaCarta(prima, nameof(prima));
        VerificaCarta(seconda, nameof(seconda));

        if (prima.Rango != seconda.Rango)
        {
            return EsitoPerfectPairsBlackjack.NessunaCoppia;
        }

        if (prima.Seme == seconda.Seme)
        {
            return EsitoPerfectPairsBlackjack.CoppiaPerfetta;
        }

        return Colore(prima.Seme!.Value) == Colore(seconda.Seme!.Value)
            ? EsitoPerfectPairsBlackjack.CoppiaColorata
            : EsitoPerfectPairsBlackjack.CoppiaMista;
    }

    public static EsitoVentunoPiuTreBlackjack ValutaVentunoPiuTre(
        Carta primaGiocatore,
        Carta secondaGiocatore,
        Carta cartaScopertaBanco)
    {
        VerificaCarta(primaGiocatore, nameof(primaGiocatore));
        VerificaCarta(secondaGiocatore, nameof(secondaGiocatore));
        VerificaCarta(cartaScopertaBanco, nameof(cartaScopertaBanco));

        Carta[] carte = [primaGiocatore, secondaGiocatore, cartaScopertaBanco];
        bool stessoRango = carte.Select(carta => carta.Rango).Distinct().Count() == 1;
        bool stessoSeme = carte.Select(carta => carta.Seme).Distinct().Count() == 1;
        bool scala = IsScala(carte);

        if (stessoRango && stessoSeme)
        {
            return EsitoVentunoPiuTreBlackjack.TrisDelloStessoSeme;
        }

        if (stessoRango)
        {
            return EsitoVentunoPiuTreBlackjack.Tris;
        }

        if (scala && stessoSeme)
        {
            return EsitoVentunoPiuTreBlackjack.ScalaColore;
        }

        if (scala)
        {
            return EsitoVentunoPiuTreBlackjack.Scala;
        }

        return stessoSeme
            ? EsitoVentunoPiuTreBlackjack.Colore
            : EsitoVentunoPiuTreBlackjack.NessunaCombinazione;
    }

    private static bool IsScala(IEnumerable<Carta> carte)
    {
        int[] valori = carte
            .Select(carta => carta.Rango == Rango.Asso ? 14 : (int)carta.Rango)
            .Distinct()
            .Order()
            .ToArray();

        if (valori.Length != 3)
        {
            return false;
        }

        bool consecutiva = valori[2] - valori[0] == 2 &&
                           valori[1] - valori[0] == 1;
        bool assoBasso = valori.SequenceEqual([2, 3, 14]);
        return consecutiva || assoBasso;
    }

    private static int Colore(Seme seme) => seme is Seme.Cuori or Seme.Quadri ? 1 : 0;

    private static void VerificaCarta(Carta carta, string nomeParametro)
    {
        ArgumentNullException.ThrowIfNull(carta, nomeParametro);
        if (carta.IsJolly)
        {
            throw new ArgumentException("Le side bet Blackjack non ammettono jolly.", nomeParametro);
        }
    }
}
