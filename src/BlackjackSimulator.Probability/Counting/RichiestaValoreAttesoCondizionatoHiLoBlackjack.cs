using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Decisione del giocatore valutata con la sola informazione conservata da un contatore:
/// carte correnti note esattamente, running count e profondita del sabot.
/// </summary>
public sealed class RichiestaValoreAttesoCondizionatoHiLoBlackjack
{
    public RichiestaValoreAttesoCondizionatoHiLoBlackjack(
        RichiestaPosterioriRangoHiLoBlackjack posteriori,
        ManoProbabilitaBlackjack manoGiocatore,
        CategoriaCartaBlackjack cartaScopertaBanco,
        RegoleBancoBlackjack regoleBanco,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno,
        decimal moltiplicatoreVincitaBlackjack = RegoleRoundBlackjack.MoltiplicatoreBlackjackStandard,
        bool raddoppioConsentito = true,
        bool resaTardivaConsentita = false,
        bool splitConsentito = false,
        bool doubleAfterSplitConsentito = true,
        int massimoManiSplit = 4,
        bool resplitAssiConsentito = false,
        bool unaCartaDopoSplitAssi = true)
    {
        ArgumentNullException.ThrowIfNull(posteriori);
        ArgumentNullException.ThrowIfNull(manoGiocatore);
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (!Enum.IsDefined(cartaScopertaBanco))
        {
            throw new ArgumentOutOfRangeException(nameof(cartaScopertaBanco));
        }

        if (!Enum.IsDefined(condizionamentoPeek))
        {
            throw new ArgumentOutOfRangeException(nameof(condizionamentoPeek));
        }

        if (moltiplicatoreVincitaBlackjack <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(moltiplicatoreVincitaBlackjack));
        }

        if (massimoManiSplit is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoManiSplit));
        }

        bool richiedePeek = cartaScopertaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci;
        if (richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.BlackjackEscluso)
        {
            throw new ArgumentException(
                "Contro Asso o carta da dieci la decisione avviene dopo un peek negativo.",
                nameof(condizionamentoPeek));
        }

        if (!richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.Nessuno)
        {
            throw new ArgumentException(
                "Il condizionamento del peek e applicabile soltanto contro Asso o carta da dieci.",
                nameof(condizionamentoPeek));
        }

        int[] richiesteVisibili = new int[10];
        foreach (CategoriaCartaBlackjack carta in manoGiocatore.Carte)
        {
            richiesteVisibili[carta.Indice()]++;
        }

        richiesteVisibili[cartaScopertaBanco.Indice()]++;
        foreach (CategoriaCartaBlackjack categoria in Enum.GetValues<CategoriaCartaBlackjack>())
        {
            if (posteriori.CarteVisibiliConosciute[categoria] < richiesteVisibili[categoria.Indice()])
            {
                throw new ArgumentException(
                    "Le carte visibili note devono includere l'intera mano del giocatore e la carta scoperta del banco.",
                    nameof(posteriori));
            }
        }

        bool coppia = manoGiocatore.NumeroCarte == 2 &&
            manoGiocatore.Carte[0] == manoGiocatore.Carte[1];
        if (splitConsentito && !coppia)
        {
            throw new ArgumentException(
                "Lo Split count-conditioned richiede una coppia iniziale della stessa categoria.",
                nameof(splitConsentito));
        }

        if (splitConsentito &&
            manoGiocatore.Carte[0] == CategoriaCartaBlackjack.Dieci &&
            massimoManiSplit > 2)
        {
            throw new ArgumentException(
                "Il resplit delle carte di valore dieci non e modellabile per rango: 10, Fante, Donna e Re sono aggregati.",
                nameof(massimoManiSplit));
        }

        Posteriori = posteriori;
        ManoGiocatore = manoGiocatore;
        CartaScopertaBanco = cartaScopertaBanco;
        RegoleBanco = regoleBanco;
        CondizionamentoPeek = condizionamentoPeek;
        MoltiplicatoreVincitaBlackjack = moltiplicatoreVincitaBlackjack;
        RaddoppioConsentito = raddoppioConsentito;
        ResaTardivaConsentita = resaTardivaConsentita;
        SplitConsentito = splitConsentito;
        DoubleAfterSplitConsentito = doubleAfterSplitConsentito;
        MassimoManiSplit = massimoManiSplit;
        ResplitAssiConsentito = resplitAssiConsentito;
        UnaCartaDopoSplitAssi = unaCartaDopoSplitAssi;
    }

    public RichiestaPosterioriRangoHiLoBlackjack Posteriori { get; }

    public ManoProbabilitaBlackjack ManoGiocatore { get; }

    public CategoriaCartaBlackjack CartaScopertaBanco { get; }

    public RegoleBancoBlackjack RegoleBanco { get; }

    public CondizionamentoPeekBancoBlackjack CondizionamentoPeek { get; }

    public decimal MoltiplicatoreVincitaBlackjack { get; }

    public bool RaddoppioConsentito { get; }

    public bool ResaTardivaConsentita { get; }

    public bool SplitConsentito { get; }

    public bool DoubleAfterSplitConsentito { get; }

    public int MassimoManiSplit { get; }

    public bool ResplitAssiConsentito { get; }

    public bool UnaCartaDopoSplitAssi { get; }
}
