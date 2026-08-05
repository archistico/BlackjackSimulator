namespace BlackjackSimulator.Probability.Player;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;

/// <summary>
/// Richiesta per il valore atteso esatto di una divisione iniziale nella variante americana.
/// La composizione residua esclude le due carte della coppia e la carta scoperta del banco,
/// ma include la carta coperta ignota e tutte le future carte visibili.
/// </summary>
public sealed record RichiestaValoreAttesoSplitBlackjack
{
    public RichiestaValoreAttesoSplitBlackjack(
        ComposizioneSabotBlackjack composizioneResidua,
        CategoriaCartaBlackjack categoriaCoppia,
        CategoriaCartaBlackjack cartaScopertaBanco,
        RegoleBancoBlackjack regoleBanco,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno,
        bool doubleAfterSplitConsentito = true,
        int massimoMani = 4,
        bool resplitAssiConsentito = false,
        bool unaCartaDopoSplitAssi = true)
    {
        ArgumentNullException.ThrowIfNull(composizioneResidua);
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (!Enum.IsDefined(categoriaCoppia))
        {
            throw new ArgumentOutOfRangeException(nameof(categoriaCoppia));
        }

        if (!Enum.IsDefined(cartaScopertaBanco))
        {
            throw new ArgumentOutOfRangeException(nameof(cartaScopertaBanco));
        }

        if (!Enum.IsDefined(condizionamentoPeek))
        {
            throw new ArgumentOutOfRangeException(nameof(condizionamentoPeek));
        }

        if (composizioneResidua.TotaleCarte < 3)
        {
            throw new ArgumentException(
                "La composizione deve contenere la carta coperta e almeno due carte per le mani divise.",
                nameof(composizioneResidua));
        }

        if (massimoMani is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoMani), massimoMani,
                "Il numero massimo di mani deve essere compreso tra 2 e 8.");
        }

        bool richiedePeek = cartaScopertaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci;
        if (richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.BlackjackEscluso)
        {
            throw new ArgumentException(
                "Contro Asso o carta da dieci lo Split avviene dopo un peek negativo.",
                nameof(condizionamentoPeek));
        }

        if (!richiedePeek && condizionamentoPeek != CondizionamentoPeekBancoBlackjack.Nessuno)
        {
            throw new ArgumentException(
                "Il condizionamento del peek e applicabile soltanto contro Asso o carta da dieci.",
                nameof(condizionamentoPeek));
        }

        ComposizioneResidua = composizioneResidua;
        CategoriaCoppia = categoriaCoppia;
        CartaScopertaBanco = cartaScopertaBanco;
        RegoleBanco = regoleBanco;
        CondizionamentoPeek = condizionamentoPeek;
        DoubleAfterSplitConsentito = doubleAfterSplitConsentito;
        MassimoMani = massimoMani;
        ResplitAssiConsentito = resplitAssiConsentito;
        UnaCartaDopoSplitAssi = unaCartaDopoSplitAssi;
    }

    public ComposizioneSabotBlackjack ComposizioneResidua { get; }
    public CategoriaCartaBlackjack CategoriaCoppia { get; }
    public CategoriaCartaBlackjack CartaScopertaBanco { get; }
    public RegoleBancoBlackjack RegoleBanco { get; }
    public CondizionamentoPeekBancoBlackjack CondizionamentoPeek { get; }
    public bool DoubleAfterSplitConsentito { get; }
    public int MassimoMani { get; }
    public bool ResplitAssiConsentito { get; }
    public bool UnaCartaDopoSplitAssi { get; }
}
