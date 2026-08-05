using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Probability.Dealer;

public sealed record RichiestaDistribuzioneBancoBlackjack
{
    public RichiestaDistribuzioneBancoBlackjack(
        ComposizioneSabotBlackjack composizioneResidua,
        CategoriaCartaBlackjack cartaScopertaBanco,
        RegoleBancoBlackjack regoleBanco,
        CondizionamentoPeekBancoBlackjack condizionamentoPeek = CondizionamentoPeekBancoBlackjack.Nessuno)
    {
        ArgumentNullException.ThrowIfNull(composizioneResidua);
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (!Enum.IsDefined(cartaScopertaBanco))
        {
            throw new ArgumentOutOfRangeException(
                nameof(cartaScopertaBanco),
                cartaScopertaBanco,
                "Carta scoperta non riconosciuta.");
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
                "La composizione residua deve contenere almeno la possibile carta coperta.",
                nameof(composizioneResidua));
        }

        if (condizionamentoPeek == CondizionamentoPeekBancoBlackjack.BlackjackEscluso &&
            cartaScopertaBanco is not CategoriaCartaBlackjack.Asso and not CategoriaCartaBlackjack.Dieci)
        {
            throw new ArgumentException(
                "Il condizionamento del peek e applicabile soltanto con Asso o carta da dieci scoperta.",
                nameof(condizionamentoPeek));
        }

        ComposizioneResidua = composizioneResidua;
        CartaScopertaBanco = cartaScopertaBanco;
        RegoleBanco = regoleBanco;
        CondizionamentoPeek = condizionamentoPeek;
    }

    public ComposizioneSabotBlackjack ComposizioneResidua { get; }

    public CategoriaCartaBlackjack CartaScopertaBanco { get; }

    public RegoleBancoBlackjack RegoleBanco { get; }

    public CondizionamentoPeekBancoBlackjack CondizionamentoPeek { get; }
}
