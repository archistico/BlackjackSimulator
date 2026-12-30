using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Play;

public sealed record InformazioniInizioSessioneBlackjack(
    string NomeGiocatore,
    int Seed,
    int NumeroMazzi,
    double Penetrazione,
    decimal SaldoIniziale,
    decimal PuntataPredefinita,
    string RegolaSoft17,
    decimal MoltiplicatoreBlackjack,
    bool RaddoppioConsentito,
    bool SplitConsentito,
    bool ResaConsentita,
    int NumeroMassimoMani,
    ModalitaAssistenteBlackjack ModalitaAssistente,
    ProfiloAssistenteBlackjack ProfiloAssistente);

public sealed record ContestoPuntataInterattivaBlackjack(
    int NumeroRound,
    decimal Saldo,
    decimal PuntataPredefinita,
    int CarteRimanenti,
    bool MescolatoPrimaDelRound);

public readonly record struct SceltaPuntataInterattivaBlackjack(bool UscitaRichiesta, decimal Puntata)
{
    public static SceltaPuntataInterattivaBlackjack Esci() => new(true, 0m);

    public static SceltaPuntataInterattivaBlackjack Conferma(decimal puntata) => new(false, puntata);
}

public sealed record ContestoAssicurazioneInterattivaBlackjack(
    int NumeroRound,
    IReadOnlyList<Carta> CarteGiocatore,
    Carta CartaScopertaBanco,
    decimal PuntataPrincipale,
    decimal PuntataMassima,
    decimal SaldoDisponibile);

public sealed record RiepilogoManoInCorsoBlackjack(
    int IndiceMano,
    IReadOnlyList<Carta> Carte,
    int Totale,
    bool IsSoft,
    decimal Puntata,
    bool Attiva,
    bool DerivataDaSplit);

public sealed record ContestoTurnoInterattivoBlackjack(
    int NumeroRound,
    int IndiceMano,
    int NumeroMani,
    IReadOnlyList<Carta> CarteGiocatore,
    int TotaleGiocatore,
    bool ManoSoft,
    Carta CartaScopertaBanco,
    IReadOnlyList<AzioneGiocatoreBlackjack> AzioniConsentite,
    decimal PuntataMano,
    decimal SaldoDisponibile,
    IReadOnlyList<RiepilogoManoInCorsoBlackjack> Mani,
    bool BancoPescaSuSoft17 = false,
    bool RaddoppioDopoSplitConsentito = true);

public sealed record RiepilogoManoTerminataBlackjack(
    int IndiceMano,
    IReadOnlyList<Carta> Carte,
    int Totale,
    bool IsSoft,
    decimal Puntata,
    EsitoRoundBlackjack Esito,
    CausaEsitoRoundBlackjack Causa,
    decimal Restituzione,
    decimal VariazioneNetta);

public sealed record RiepilogoRoundInterattivoBlackjack(
    int NumeroRound,
    IReadOnlyList<Carta> CarteBanco,
    int TotaleBanco,
    bool BancoSoft,
    bool BancoBlackjack,
    bool BancoSballato,
    IReadOnlyList<RiepilogoManoTerminataBlackjack> Mani,
    decimal PuntataAssicurazione,
    decimal VariazioneAssicurazione,
    decimal TotalePuntato,
    decimal RestituzioneTotale,
    decimal VariazioneNetta,
    decimal SaldoFinale);

public sealed record RiepilogoFineSessioneBlackjack(
    int RoundGiocati,
    int Mescolamenti,
    decimal SaldoIniziale,
    decimal SaldoFinale,
    decimal VariazioneNetta,
    bool UscitaRichiesta,
    bool SaldoEsaurito,
    bool LimiteRoundRaggiunto);
