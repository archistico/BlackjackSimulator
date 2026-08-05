using BlackjackSimulator.Play;

namespace BlackjackSimulator.ConsoleApp;

internal sealed class StatoTavoloTuiBlackjack
{
    public InformazioniInizioSessioneBlackjack? InformazioniSessione { get; private set; }

    public ContestoPuntataInterattivaBlackjack? UltimaPuntata { get; private set; }

    public ContestoAssicurazioneInterattivaBlackjack? UltimaAssicurazione { get; private set; }

    public ContestoTurnoInterattivoBlackjack? UltimoTurno { get; private set; }

    public SuggerimentoDecisioneBlackjack? UltimoSuggerimentoDecisione { get; private set; }

    public SuggerimentoAssicurazioneBlackjack? UltimoSuggerimentoAssicurazione { get; private set; }

    public int NumeroMescolamento { get; private set; }

    public int CarteTotaliUltimoMescolamento { get; private set; }

    public void Inizia(InformazioniInizioSessioneBlackjack informazioni) =>
        InformazioniSessione = informazioni ?? throw new ArgumentNullException(nameof(informazioni));

    public void RegistraMescolamento(int numeroMescolamento, int carteTotali)
    {
        if (numeroMescolamento <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroMescolamento));
        }

        if (carteTotali <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteTotali));
        }

        NumeroMescolamento = numeroMescolamento;
        CarteTotaliUltimoMescolamento = carteTotali;
    }

    public void RegistraPuntata(ContestoPuntataInterattivaBlackjack contesto) =>
        UltimaPuntata = contesto ?? throw new ArgumentNullException(nameof(contesto));

    public void RegistraAssicurazione(
        ContestoAssicurazioneInterattivaBlackjack contesto,
        SuggerimentoAssicurazioneBlackjack? suggerimento)
    {
        UltimaAssicurazione = contesto ?? throw new ArgumentNullException(nameof(contesto));
        UltimoSuggerimentoAssicurazione = suggerimento;
    }

    public void RegistraTurno(
        ContestoTurnoInterattivoBlackjack contesto,
        SuggerimentoDecisioneBlackjack? suggerimento)
    {
        UltimoTurno = contesto ?? throw new ArgumentNullException(nameof(contesto));
        UltimoSuggerimentoDecisione = suggerimento;
    }
}
