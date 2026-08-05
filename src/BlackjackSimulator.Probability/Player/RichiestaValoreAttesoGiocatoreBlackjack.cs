namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;

/// <summary>
/// Contesto osservabile di una decisione del giocatore nella variante americana con carta coperta.
/// La composizione residua deve escludere tutte le carte visibili e includere la carta coperta ignota.
/// </summary>
public sealed record RichiestaValoreAttesoGiocatoreBlackjack
{
    public RichiestaValoreAttesoGiocatoreBlackjack(
        ComposizioneSabotBlackjack composizioneResidua,
        ManoProbabilitaBlackjack manoGiocatore,
        CategoriaCartaBlackjack cartaScopertaBanco,
        RegoleBancoBlackjack regoleBanco,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno,
        decimal moltiplicatoreVincitaBlackjack = RegoleRoundBlackjack.MoltiplicatoreBlackjackStandard,
        bool raddoppioConsentito = true,
        bool resaTardivaConsentita = false)
    {
        ArgumentNullException.ThrowIfNull(composizioneResidua);
        ArgumentNullException.ThrowIfNull(manoGiocatore);
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (!Enum.IsDefined(cartaScopertaBanco))
        {
            throw new ArgumentOutOfRangeException(
                nameof(cartaScopertaBanco),
                cartaScopertaBanco,
                "Carta scoperta del banco non riconosciuta.");
        }

        if (!Enum.IsDefined(condizionamentoPeek))
        {
            throw new ArgumentOutOfRangeException(
                nameof(condizionamentoPeek),
                condizionamentoPeek,
                "Condizionamento del peek non riconosciuto.");
        }

        if (composizioneResidua.TotaleCarte == 0)
        {
            throw new ArgumentException(
                "La composizione residua deve contenere almeno la carta coperta del banco.",
                nameof(composizioneResidua));
        }

        if (manoGiocatore.IsSballata)
        {
            throw new ArgumentException(
                "Non esiste una decisione EV da calcolare per una mano gia sballata.",
                nameof(manoGiocatore));
        }

        if (moltiplicatoreVincitaBlackjack <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(moltiplicatoreVincitaBlackjack),
                moltiplicatoreVincitaBlackjack,
                "Il pagamento del Blackjack deve essere positivo.");
        }

        bool cartaRichiedePeek =
            cartaScopertaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci;

        if (cartaRichiedePeek &&
            condizionamentoPeek != CondizionamentoPeekBancoBlackjack.BlackjackEscluso)
        {
            throw new ArgumentException(
                "Nella variante americana le decisioni contro Asso o carta da dieci avvengono dopo un peek negativo.",
                nameof(condizionamentoPeek));
        }

        if (!cartaRichiedePeek &&
            condizionamentoPeek != CondizionamentoPeekBancoBlackjack.Nessuno)
        {
            throw new ArgumentException(
                "Il condizionamento del peek e applicabile soltanto contro Asso o carta da dieci.",
                nameof(condizionamentoPeek));
        }

        ComposizioneResidua = composizioneResidua;
        ManoGiocatore = manoGiocatore;
        CartaScopertaBanco = cartaScopertaBanco;
        RegoleBanco = regoleBanco;
        CondizionamentoPeek = condizionamentoPeek;
        MoltiplicatoreVincitaBlackjack = moltiplicatoreVincitaBlackjack;
        RaddoppioConsentito = raddoppioConsentito;
        ResaTardivaConsentita = resaTardivaConsentita;
    }

    public ComposizioneSabotBlackjack ComposizioneResidua { get; }

    public ManoProbabilitaBlackjack ManoGiocatore { get; }

    public CategoriaCartaBlackjack CartaScopertaBanco { get; }

    public RegoleBancoBlackjack RegoleBanco { get; }

    public CondizionamentoPeekBancoBlackjack CondizionamentoPeek { get; }

    /// <summary>Profitto per unita puntata: 1,5 rappresenta il pagamento 3:2.</summary>
    public decimal MoltiplicatoreVincitaBlackjack { get; }

    public bool RaddoppioConsentito { get; }

    public bool ResaTardivaConsentita { get; }
}
