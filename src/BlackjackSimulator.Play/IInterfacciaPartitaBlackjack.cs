using BlackjackSimulator.Core.Blackjack;

namespace BlackjackSimulator.Play;

public interface IInterfacciaPartitaBlackjack
{
    void MostraInizioSessione(InformazioniInizioSessioneBlackjack informazioni);

    void MostraMescolamento(int numeroMescolamento, int carteTotali);

    /// <summary>Il sabot e finito a meta round: gli scarti tornano in gioco e il conteggio riparte dalle carte sul tavolo.</summary>
    void MostraRimescolamentoScarti(int carteRimanenti)
    {
    }

    SceltaPuntataInterattivaBlackjack RichiediPuntata(ContestoPuntataInterattivaBlackjack contesto);

    SceltaAssicurazioneInterattivaBlackjack RichiediAssicurazione(
        ContestoAssicurazioneInterattivaBlackjack contesto,
        ContestoAssistenteAssicurazioneBlackjack assistente);

    SceltaAzioneInterattivaBlackjack RichiediAzione(
        ContestoTurnoInterattivoBlackjack contesto,
        ContestoAssistenteDecisioneBlackjack assistente);

    void MostraFeedbackDecisione(FeedbackDecisioneBlackjack feedback);

    void MostraEsitoRound(RiepilogoRoundInterattivoBlackjack riepilogo);

    void MostraRevisioneRound(RiepilogoCoachingRoundBlackjack riepilogo);

    bool RichiediNuovoRound(int prossimoRound, decimal saldo);

    void MostraFineSessione(RiepilogoFineSessioneBlackjack riepilogo);
}
