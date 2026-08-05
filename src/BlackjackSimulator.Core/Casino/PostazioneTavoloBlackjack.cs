using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Casino;

public sealed class PostazioneTavoloBlackjack
{
    private readonly List<ManoGiocatoreBlackjack> _mani = [];
    private readonly IReadOnlyList<ManoGiocatoreBlackjack> _maniSolaLettura;
    private readonly List<DecisioneGiocatoreBlackjack> _decisioni = [];
    private readonly IReadOnlyList<DecisioneGiocatoreBlackjack> _decisioniSolaLettura;
    private readonly List<RisultatoPuntataCasinoBlackjack> _risultatiAggiuntivi = [];
    private readonly IReadOnlyList<RisultatoPuntataCasinoBlackjack> _risultatiAggiuntiviSolaLettura;

    internal PostazioneTavoloBlackjack(PartecipanteTavoloBlackjack partecipante)
    {
        Partecipante = partecipante;
        _maniSolaLettura = _mani.AsReadOnly();
        _decisioniSolaLettura = _decisioni.AsReadOnly();
        _risultatiAggiuntiviSolaLettura = _risultatiAggiuntivi.AsReadOnly();
    }

    public PartecipanteTavoloBlackjack Partecipante { get; }

    public string Nome => Partecipante.Nome;

    public IReadOnlyList<ManoGiocatoreBlackjack> Mani => _maniSolaLettura;

    public IReadOnlyList<DecisioneGiocatoreBlackjack> Decisioni => _decisioniSolaLettura;

    public decimal PuntataAssicurazione { get; internal set; }

    public decimal PuntataPrincipaleTotale => _mani.Sum(mano => mano.Puntata);

    public IReadOnlyList<RisultatoPuntataCasinoBlackjack> RisultatiPuntateAggiuntive =>
        _risultatiAggiuntiviSolaLettura;

    public RisultatoPostazioneTavoloBlackjack? Risultato { get; internal set; }

    internal List<ManoGiocatoreBlackjack> ManiModificabili => _mani;

    internal void AggiungiDecisione(int indiceMano, AzioneGiocatoreBlackjack azione) =>
        _decisioni.Add(new DecisioneGiocatoreBlackjack(indiceMano, azione));

    internal void AggiungiRisultatoAggiuntivo(RisultatoPuntataCasinoBlackjack risultato)
    {
        ArgumentNullException.ThrowIfNull(risultato);
        _risultatiAggiuntivi.Add(risultato);
    }

    internal void InizializzaMano(Carta prima, Carta seconda)
    {
        var mano = new ManoGiocatoreBlackjack(
            Partecipante.PuntataPrincipale,
            idoneaAlBlackjackNaturale: true,
            derivataDaSplit: false,
            StatoManoGiocatoreBlackjack.InAttesaTurno);
        mano.Aggiungi(prima);
        mano.Aggiungi(seconda);
        _mani.Add(mano);
    }
}
