namespace BlackjackSimulator.Core.Blackjack;

public sealed record RisultatoRoundBlackjack
{
    private readonly IReadOnlyList<RisultatoManoBlackjack> _risultatiMani;

    private RisultatoRoundBlackjack(IReadOnlyList<RisultatoManoBlackjack> risultatiMani)
    {
        if (risultatiMani.Count == 0)
        {
            throw new ArgumentException("Il risultato del round deve contenere almeno una mano.", nameof(risultatiMani));
        }

        _risultatiMani = risultatiMani;
        Puntata = risultatiMani.Aggregate(0m, (totale, risultato) => checked(totale + risultato.Puntata));
        RestituzioneAlGiocatore = risultatiMani.Aggregate(
            0m,
            (totale, risultato) => checked(totale + risultato.RestituzioneAlGiocatore));

        if (risultatiMani.Count == 1)
        {
            Esito = risultatiMani[0].Esito;
            Causa = risultatiMani[0].Causa;
            return;
        }

        Esito = DeterminaEsitoAggregato(risultatiMani);
        Causa = CausaEsitoRoundBlackjack.RisultatiMultipli;
    }

    public EsitoRoundBlackjack Esito { get; }

    public CausaEsitoRoundBlackjack Causa { get; }

    /// <summary>
    /// Totale delle puntate impegnate da tutte le mani, inclusi split e raddoppi.
    /// </summary>
    public decimal Puntata { get; }

    public decimal RestituzioneAlGiocatore { get; }

    public decimal VariazioneNettaGiocatore => RestituzioneAlGiocatore - Puntata;

    public decimal VariazioneNettaBanco => -VariazioneNettaGiocatore;

    public IReadOnlyList<RisultatoManoBlackjack> RisultatiMani => _risultatiMani;

    internal static RisultatoRoundBlackjack Crea(IEnumerable<RisultatoManoBlackjack> risultatiMani)
    {
        ArgumentNullException.ThrowIfNull(risultatiMani);
        RisultatoManoBlackjack[] copia = risultatiMani.ToArray();
        return new RisultatoRoundBlackjack(Array.AsReadOnly(copia));
    }

    private static EsitoRoundBlackjack DeterminaEsitoAggregato(
        IReadOnlyList<RisultatoManoBlackjack> risultatiMani)
    {
        bool tutteVinte = risultatiMani.All(risultato => risultato.VariazioneNettaGiocatore > 0m);
        if (tutteVinte)
        {
            return EsitoRoundBlackjack.VittoriaGiocatore;
        }

        bool tuttePerse = risultatiMani.All(risultato => risultato.VariazioneNettaGiocatore < 0m);
        if (tuttePerse)
        {
            return EsitoRoundBlackjack.VittoriaBanco;
        }

        bool tuttePush = risultatiMani.All(risultato => risultato.VariazioneNettaGiocatore == 0m);
        return tuttePush ? EsitoRoundBlackjack.Push : EsitoRoundBlackjack.Misto;
    }
}
