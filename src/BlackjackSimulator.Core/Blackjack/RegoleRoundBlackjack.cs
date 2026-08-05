namespace BlackjackSimulator.Core.Blackjack;

public sealed record RegoleRoundBlackjack
{
    public const decimal MoltiplicatoreBlackjackStandard = 1.5m;
    public const int NumeroMassimoManiStandard = 4;

    public RegoleRoundBlackjack(
        RegoleBancoBlackjack regoleBanco,
        decimal moltiplicatoreVincitaBlackjack = MoltiplicatoreBlackjackStandard,
        bool raddoppioConsentito = true,
        bool raddoppioDopoSplitConsentito = true,
        bool splitConsentito = true,
        int numeroMassimoManiDopoSplit = NumeroMassimoManiStandard,
        bool unaCartaSuAssiDivisi = true,
        bool resaTardivaConsentita = false)
    {
        ArgumentNullException.ThrowIfNull(regoleBanco);

        if (moltiplicatoreVincitaBlackjack <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(moltiplicatoreVincitaBlackjack),
                moltiplicatoreVincitaBlackjack,
                "Il moltiplicatore della vincita Blackjack deve essere positivo.");
        }

        if (numeroMassimoManiDopoSplit is < 2 or > 8)
        {
            throw new ArgumentOutOfRangeException(
                nameof(numeroMassimoManiDopoSplit),
                numeroMassimoManiDopoSplit,
                "Il numero massimo di mani dopo gli split deve essere compreso tra 2 e 8.");
        }

        RegoleBanco = regoleBanco;
        MoltiplicatoreVincitaBlackjack = moltiplicatoreVincitaBlackjack;
        RaddoppioConsentito = raddoppioConsentito;
        RaddoppioDopoSplitConsentito = raddoppioDopoSplitConsentito;
        SplitConsentito = splitConsentito;
        NumeroMassimoManiDopoSplit = numeroMassimoManiDopoSplit;
        UnaCartaSuAssiDivisi = unaCartaSuAssiDivisi;
        ResaTardivaConsentita = resaTardivaConsentita;
    }

    public RegoleBancoBlackjack RegoleBanco { get; }

    /// <summary>
    /// Profitto riconosciuto per ogni unita puntata. Il valore 1,5 rappresenta il pagamento 3:2.
    /// La restituzione complessiva comprende anche la puntata originaria.
    /// </summary>
    public decimal MoltiplicatoreVincitaBlackjack { get; }

    public bool RaddoppioConsentito { get; }

    public bool RaddoppioDopoSplitConsentito { get; }

    public bool SplitConsentito { get; }

    public int NumeroMassimoManiDopoSplit { get; }

    public bool UnaCartaSuAssiDivisi { get; }

    /// <summary>
    /// Resa tardiva: viene proposta solo dopo avere escluso il Blackjack naturale del banco.
    /// </summary>
    public bool ResaTardivaConsentita { get; }

    public static RegoleRoundBlackjack StandardS17() =>
        new(RegoleBancoBlackjack.StaSuSoft17());

    public static RegoleRoundBlackjack StandardH17() =>
        new(RegoleBancoBlackjack.PescaSuSoft17Attivo());

    public static RegoleRoundBlackjack DidatticheS17ConResa() =>
        new(
            RegoleBancoBlackjack.StaSuSoft17(),
            resaTardivaConsentita: true);
}
