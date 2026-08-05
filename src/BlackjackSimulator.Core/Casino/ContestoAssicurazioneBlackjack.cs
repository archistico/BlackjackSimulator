using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Casino;

public sealed record ContestoAssicurazioneBlackjack
{
    public ContestoAssicurazioneBlackjack(
        decimal puntataPrincipale,
        decimal puntataMassima,
        Carta cartaScopertaBanco,
        StatoConteggioHiLo? conteggioHiLo = null)
    {
        if (puntataPrincipale <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataPrincipale));
        }

        if (puntataMassima <= 0m || puntataMassima > puntataPrincipale)
        {
            throw new ArgumentOutOfRangeException(nameof(puntataMassima));
        }

        ArgumentNullException.ThrowIfNull(cartaScopertaBanco);
        if (cartaScopertaBanco.Rango != Rango.Asso)
        {
            throw new ArgumentException("L'assicurazione e disponibile soltanto contro un Asso scoperto.", nameof(cartaScopertaBanco));
        }

        PuntataPrincipale = puntataPrincipale;
        PuntataMassima = puntataMassima;
        CartaScopertaBanco = cartaScopertaBanco;
        ConteggioHiLo = conteggioHiLo;
    }

    public decimal PuntataPrincipale { get; }

    public decimal PuntataMassima { get; }

    public Carta CartaScopertaBanco { get; }

    public StatoConteggioHiLo? ConteggioHiLo { get; }
}
