using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Core.Casino;

public sealed record RisultatoPostazioneTavoloBlackjack
{
    internal RisultatoPostazioneTavoloBlackjack(
        string nome,
        RisultatoRoundBlackjack risultatoPrincipale,
        IEnumerable<RisultatoPuntataCasinoBlackjack> risultatiAggiuntivi)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nome);
        ArgumentNullException.ThrowIfNull(risultatoPrincipale);
        ArgumentNullException.ThrowIfNull(risultatiAggiuntivi);

        RisultatoPuntataCasinoBlackjack[] aggiuntivi = risultatiAggiuntivi.ToArray();
        Nome = nome;
        RisultatoPrincipale = risultatoPrincipale;
        RisultatiAggiuntivi = Array.AsReadOnly(aggiuntivi);
        TotalePuntato = aggiuntivi.Aggregate(
            risultatoPrincipale.Puntata,
            (totale, risultato) => checked(totale + risultato.Puntata));
        RestituzioneTotale = aggiuntivi.Aggregate(
            risultatoPrincipale.RestituzioneAlGiocatore,
            (totale, risultato) => checked(totale + risultato.RestituzioneAlGiocatore));
    }

    public string Nome { get; }

    public RisultatoRoundBlackjack RisultatoPrincipale { get; }

    public IReadOnlyList<RisultatoPuntataCasinoBlackjack> RisultatiAggiuntivi { get; }

    public decimal TotalePuntato { get; }

    public decimal RestituzioneTotale { get; }

    public decimal VariazioneNettaGiocatore => RestituzioneTotale - TotalePuntato;

    public decimal VariazioneNettaCasino => -VariazioneNettaGiocatore;

    public decimal Puntato(CategoriaPuntataCasinoBlackjack categoria) => categoria switch
    {
        CategoriaPuntataCasinoBlackjack.Principale => RisultatoPrincipale.Puntata,
        _ => RisultatiAggiuntivi
            .Where(risultato => risultato.Categoria == categoria)
            .Sum(risultato => risultato.Puntata)
    };

    public decimal Restituito(CategoriaPuntataCasinoBlackjack categoria) => categoria switch
    {
        CategoriaPuntataCasinoBlackjack.Principale => RisultatoPrincipale.RestituzioneAlGiocatore,
        _ => RisultatiAggiuntivi
            .Where(risultato => risultato.Categoria == categoria)
            .Sum(risultato => risultato.RestituzioneAlGiocatore)
    };
}
