namespace BlackjackSimulator.Core.Casino;

public sealed record RisultatoTavoloBlackjack
{
    internal RisultatoTavoloBlackjack(IEnumerable<RisultatoPostazioneTavoloBlackjack> risultati)
    {
        ArgumentNullException.ThrowIfNull(risultati);
        RisultatoPostazioneTavoloBlackjack[] copia = risultati.ToArray();
        if (copia.Length == 0)
        {
            throw new ArgumentException("Il tavolo deve contenere almeno una postazione.", nameof(risultati));
        }

        RisultatiPostazioni = Array.AsReadOnly(copia);
        TotalePuntato = copia.Sum(risultato => risultato.TotalePuntato);
        RestituzioneTotale = copia.Sum(risultato => risultato.RestituzioneTotale);
    }

    public IReadOnlyList<RisultatoPostazioneTavoloBlackjack> RisultatiPostazioni { get; }

    public decimal TotalePuntato { get; }

    public decimal RestituzioneTotale { get; }

    public decimal ProfittoCasino => TotalePuntato - RestituzioneTotale;

    public decimal Puntato(CategoriaPuntataCasinoBlackjack categoria) =>
        RisultatiPostazioni.Sum(risultato => risultato.Puntato(categoria));

    public decimal Restituito(CategoriaPuntataCasinoBlackjack categoria) =>
        RisultatiPostazioni.Sum(risultato => risultato.Restituito(categoria));

    public decimal ProfittoCasinoPerCategoria(CategoriaPuntataCasinoBlackjack categoria) =>
        Puntato(categoria) - Restituito(categoria);
}
