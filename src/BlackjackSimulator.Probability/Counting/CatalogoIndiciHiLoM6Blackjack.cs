using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;

namespace BlackjackSimulator.Probability.Counting;

/// <summary>
/// Indici didattici codificati nella strategia M6. Sono riferimenti di confronto,
/// non golden values universali: regole, profondita e conversione del true count contano.
/// </summary>
public static class CatalogoIndiciHiLoM6Blackjack
{
    private static readonly IReadOnlyList<RiferimentoIndiceHiLoM6Blackjack> ElementiInterni =
        new ReadOnlyCollection<RiferimentoIndiceHiLoM6Blackjack>(
        new List<RiferimentoIndiceHiLoM6Blackjack>
        {
            Crea("hard-16-vs-10", 16, CategoriaCartaBlackjack.Dieci, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 0),
            Crea("hard-15-vs-10", 15, CategoriaCartaBlackjack.Dieci, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 4),
            Crea("hard-16-vs-9", 16, CategoriaCartaBlackjack.Nove, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 5),
            Crea("hard-12-vs-3", 12, CategoriaCartaBlackjack.Tre, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 2),
            Crea("hard-12-vs-2", 12, CategoriaCartaBlackjack.Due, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 3),
            Crea("hard-13-vs-2", 13, CategoriaCartaBlackjack.Due, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu, -1),
            Crea("hard-13-vs-3", 13, CategoriaCartaBlackjack.Tre, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu, -2),
            Crea("hard-12-vs-4", 12, CategoriaCartaBlackjack.Quattro, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu, 0,
                "Indice didattico M6 sul true count reale: la strategia pesca solo sotto zero, senza troncamento."),
            Crea("hard-12-vs-5", 12, CategoriaCartaBlackjack.Cinque, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu, -2),
            Crea("hard-12-vs-6", 12, CategoriaCartaBlackjack.Sei, AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInGiu, -1),
            Crea("hard-11-vs-a", 11, CategoriaCartaBlackjack.Asso, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.DoubleDown, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 1),
            Crea("hard-10-vs-10", 10, CategoriaCartaBlackjack.Dieci, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.DoubleDown, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 4),
            Crea("hard-10-vs-a", 10, CategoriaCartaBlackjack.Asso, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.DoubleDown, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 4),
            Crea("hard-9-vs-2", 9, CategoriaCartaBlackjack.Due, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.DoubleDown, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 1),
            Crea("hard-9-vs-7", 9, CategoriaCartaBlackjack.Sette, AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.DoubleDown, DirezioneIndiceHiLoBlackjack.DeviazioneDaIndiceInSu, 3)
        });

    public const string VersioneSchema = "blackjack-hilo-m6-index-reference-v1";

    public static IReadOnlyList<RiferimentoIndiceHiLoM6Blackjack> Elementi => ElementiInterni;

    public static RiferimentoIndiceHiLoM6Blackjack Trova(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("L'identificatore e obbligatorio.", nameof(id));
        }

        return ElementiInterni.Single(elemento => string.Equals(elemento.Id, id, StringComparison.Ordinal));
    }

    private static RiferimentoIndiceHiLoM6Blackjack Crea(
        string id,
        int totale,
        CategoriaCartaBlackjack banco,
        AzioneGiocatoreBlackjack azioneBase,
        AzioneGiocatoreBlackjack deviazione,
        DirezioneIndiceHiLoBlackjack direzione,
        int indice,
        string nota = "Indice didattico M6 con true count troncato verso zero.") => new(
            id,
            totale,
            banco,
            azioneBase,
            deviazione,
            direzione,
            indice,
            nota);
}
