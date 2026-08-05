namespace BlackjackSimulator.Core.Blackjack;

public sealed record RisultatoManoBlackjack
{
    private RisultatoManoBlackjack(
        EsitoRoundBlackjack esito,
        CausaEsitoRoundBlackjack causa,
        decimal puntata,
        decimal restituzioneAlGiocatore)
    {
        Esito = esito;
        Causa = causa;
        Puntata = puntata;
        RestituzioneAlGiocatore = restituzioneAlGiocatore;
    }

    public EsitoRoundBlackjack Esito { get; }

    public CausaEsitoRoundBlackjack Causa { get; }

    public decimal Puntata { get; }

    public decimal RestituzioneAlGiocatore { get; }

    public decimal VariazioneNettaGiocatore => RestituzioneAlGiocatore - Puntata;

    public decimal VariazioneNettaBanco => -VariazioneNettaGiocatore;

    internal static RisultatoManoBlackjack VittoriaOrdinaria(
        CausaEsitoRoundBlackjack causa,
        decimal puntata) =>
        new(
            EsitoRoundBlackjack.VittoriaGiocatore,
            causa,
            puntata,
            checked(puntata * 2m));

    internal static RisultatoManoBlackjack VittoriaBlackjack(
        decimal puntata,
        decimal moltiplicatoreVincita) =>
        new(
            EsitoRoundBlackjack.VittoriaGiocatore,
            CausaEsitoRoundBlackjack.BlackjackGiocatore,
            puntata,
            checked(puntata * (1m + moltiplicatoreVincita)));

    internal static RisultatoManoBlackjack VittoriaDelBanco(
        CausaEsitoRoundBlackjack causa,
        decimal puntata) =>
        new(
            EsitoRoundBlackjack.VittoriaBanco,
            causa,
            puntata,
            restituzioneAlGiocatore: 0m);

    internal static RisultatoManoBlackjack Push(
        CausaEsitoRoundBlackjack causa,
        decimal puntata) =>
        new(
            EsitoRoundBlackjack.Push,
            causa,
            puntata,
            restituzioneAlGiocatore: puntata);

    internal static RisultatoManoBlackjack ResaTardiva(decimal puntata) =>
        new(
            EsitoRoundBlackjack.VittoriaBanco,
            CausaEsitoRoundBlackjack.ResaGiocatore,
            puntata,
            restituzioneAlGiocatore: puntata / 2m);
}
