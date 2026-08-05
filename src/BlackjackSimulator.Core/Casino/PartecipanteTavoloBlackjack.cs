using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Casino;

public sealed record PartecipanteTavoloBlackjack
{
    public PartecipanteTavoloBlackjack(
        string nome,
        ContoGiocatoreBlackjack conto,
        decimal puntataPrincipale,
        PuntateAggiuntiveBlackjack? puntateAggiuntive = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        ArgumentNullException.ThrowIfNull(conto);
        if (puntataPrincipale <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataPrincipale));
        }

        Nome = nome.Trim();
        Conto = conto;
        PuntataPrincipale = puntataPrincipale;
        PuntateAggiuntive = puntateAggiuntive ?? PuntateAggiuntiveBlackjack.Nessuna;
    }

    public string Nome { get; }

    public ContoGiocatoreBlackjack Conto { get; }

    public decimal PuntataPrincipale { get; }

    public PuntateAggiuntiveBlackjack PuntateAggiuntive { get; }
}
