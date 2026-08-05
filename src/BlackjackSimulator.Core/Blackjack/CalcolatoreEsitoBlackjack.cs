namespace BlackjackSimulator.Core.Blackjack;

internal static class CalcolatoreEsitoBlackjack
{
    public static RisultatoManoBlackjack Calcola(
        ManoGiocatoreBlackjack manoGiocatore,
        BancoBlackjack banco,
        RegoleRoundBlackjack regole)
    {
        ArgumentNullException.ThrowIfNull(manoGiocatore);
        ArgumentNullException.ThrowIfNull(banco);
        ArgumentNullException.ThrowIfNull(regole);

        decimal puntata = manoGiocatore.Puntata;

        if (manoGiocatore.Resa)
        {
            return RisultatoManoBlackjack.ResaTardiva(puntata);
        }

        if (manoGiocatore.IsBlackjackNaturale && banco.IsBlackjackNaturale)
        {
            return RisultatoManoBlackjack.Push(
                CausaEsitoRoundBlackjack.EntrambiBlackjack,
                puntata);
        }

        if (manoGiocatore.IsBlackjackNaturale)
        {
            return RisultatoManoBlackjack.VittoriaBlackjack(
                puntata,
                regole.MoltiplicatoreVincitaBlackjack);
        }

        if (banco.IsBlackjackNaturale)
        {
            return RisultatoManoBlackjack.VittoriaDelBanco(
                CausaEsitoRoundBlackjack.BlackjackBanco,
                puntata);
        }

        if (manoGiocatore.IsSballata)
        {
            return RisultatoManoBlackjack.VittoriaDelBanco(
                CausaEsitoRoundBlackjack.GiocatoreSballato,
                puntata);
        }

        if (banco.IsSballato)
        {
            return RisultatoManoBlackjack.VittoriaOrdinaria(
                CausaEsitoRoundBlackjack.BancoSballato,
                puntata);
        }

        if (manoGiocatore.TotaleMigliore > banco.TotaleMigliore)
        {
            return RisultatoManoBlackjack.VittoriaOrdinaria(
                CausaEsitoRoundBlackjack.PunteggioGiocatoreSuperiore,
                puntata);
        }

        if (manoGiocatore.TotaleMigliore < banco.TotaleMigliore)
        {
            return RisultatoManoBlackjack.VittoriaDelBanco(
                CausaEsitoRoundBlackjack.PunteggioBancoSuperiore,
                puntata);
        }

        return RisultatoManoBlackjack.Push(
            CausaEsitoRoundBlackjack.PunteggioPari,
            puntata);
    }
}
