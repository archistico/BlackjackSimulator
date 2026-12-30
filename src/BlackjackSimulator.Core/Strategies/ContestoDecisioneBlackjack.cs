using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Strategies;

public sealed class ContestoDecisioneBlackjack
{
    public ContestoDecisioneBlackjack(
        IEnumerable<Carta> carteGiocatore,
        Carta cartaScopertaBanco,
        IEnumerable<AzioneGiocatoreBlackjack> azioniConsentite,
        bool derivataDaSplit = false,
        decimal puntata = 1m,
        int indiceMano = 0,
        int numeroMani = 1,
        StatoConteggioHiLo? conteggioHiLo = null,
        bool bancoPescaSuSoft17 = false,
        bool raddoppioDopoSplitConsentito = true)
    {
        ArgumentNullException.ThrowIfNull(carteGiocatore);
        ArgumentNullException.ThrowIfNull(cartaScopertaBanco);
        ArgumentNullException.ThrowIfNull(azioniConsentite);

        Carta[] carte = carteGiocatore.ToArray();
        if (carte.Length == 0)
        {
            throw new ArgumentException("Il contesto deve contenere almeno una carta del giocatore.", nameof(carteGiocatore));
        }

        if (carte.Any(carta => carta.IsJolly) || cartaScopertaBanco.IsJolly)
        {
            throw new ArgumentException("Il contesto Blackjack non puo contenere jolly.");
        }

        AzioneGiocatoreBlackjack[] azioni = azioniConsentite.Distinct().ToArray();
        if (azioni.Length == 0)
        {
            throw new ArgumentException("Il contesto deve contenere almeno un'azione consentita.", nameof(azioniConsentite));
        }

        if (puntata <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(puntata));
        }

        if (indiceMano < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(indiceMano));
        }

        if (numeroMani <= 0 || indiceMano >= numeroMani)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroMani));
        }

        CarteGiocatore = Array.AsReadOnly(carte);
        CartaScopertaBanco = cartaScopertaBanco;
        AzioniConsentite = Array.AsReadOnly(azioni);
        DerivataDaSplit = derivataDaSplit;
        Puntata = puntata;
        IndiceMano = indiceMano;
        NumeroMani = numeroMani;
        ConteggioHiLo = conteggioHiLo;
        BancoPescaSuSoft17 = bancoPescaSuSoft17;
        RaddoppioDopoSplitConsentito = raddoppioDopoSplitConsentito;

        var mano = new ManoBlackjack(idoneaAlBlackjackNaturale: !derivataDaSplit);
        foreach (Carta carta in carte)
        {
            mano.Aggiungi(carta);
        }

        Totale = mano.TotaleMigliore;
        IsSoft = mano.IsSoft;
    }

    public IReadOnlyList<Carta> CarteGiocatore { get; }

    public Carta CartaScopertaBanco { get; }

    public IReadOnlyCollection<AzioneGiocatoreBlackjack> AzioniConsentite { get; }

    public int Totale { get; }

    public bool IsSoft { get; }

    public bool DerivataDaSplit { get; }

    public decimal Puntata { get; }

    public int IndiceMano { get; }

    public int NumeroMani { get; }

    public StatoConteggioHiLo? ConteggioHiLo { get; }

    /// <summary>Vero quando il tavolo usa H17: la strategia base cambia alcune decisioni.</summary>
    public bool BancoPescaSuSoft17 { get; }

    /// <summary>Regola DAS del tavolo: senza DAS alcune coppie non conviene dividerle.</summary>
    public bool RaddoppioDopoSplitConsentito { get; }

    public bool IsCoppia =>
        CarteGiocatore.Count == 2 &&
        CarteGiocatore[0].Rango == CarteGiocatore[1].Rango;

    public static ContestoDecisioneBlackjack DaRound(
        RoundBlackjack round,
        StatoConteggioHiLo? conteggioHiLo = null)
    {
        ArgumentNullException.ThrowIfNull(round);

        ManoGiocatoreBlackjack mano = round.ManoAttiva
            ?? throw new InvalidOperationException("Il round non ha una mano attiva.");
        Carta cartaScopertaBanco = round.CartaScopertaBanco
            ?? throw new InvalidOperationException("Il banco non ha ancora una carta scoperta.");
        int indice = round.IndiceManoAttiva
            ?? throw new InvalidOperationException("Il round non ha un indice di mano attiva.");

        return new ContestoDecisioneBlackjack(
            mano.Carte,
            cartaScopertaBanco,
            round.AzioniConsentite,
            mano.DerivataDaSplit,
            mano.Puntata,
            indice,
            round.ManiGiocatore.Count,
            conteggioHiLo,
            round.BancoPescaSuSoft17,
            round.RaddoppioDopoSplitConsentito);
    }
}
