using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Reporting;

public sealed record DatasetReportDidattico
{
    public DatasetReportDidattico(
        RisultatoSessioneBlackjack sessionePrincipale,
        IEnumerable<CampioneRoundBlackjack> andamento,
        IEnumerable<RisultatoDistribuzioneSessione> distribuzioneSessioni,
        IEnumerable<IntervalloIstogramma> istogrammaSessioni,
        IEnumerable<RisultatoSessioneBlackjack> confrontoStrategie,
        IEnumerable<RisultatoSessioneBlackjack> confrontoConteggio,
        IEnumerable<RisultatoSessioneBlackjack> confrontoNumeroMazzi,
        IEnumerable<RisultatoConfrontoPenetrazione> confrontoPenetrazione,
        RisultatoSessioneCasinoBlackjack analisiCasino,
        IEnumerable<CampioneRoundCasinoBlackjack> andamentoCasino)
    {
        ArgumentNullException.ThrowIfNull(sessionePrincipale);
        ArgumentNullException.ThrowIfNull(andamento);
        ArgumentNullException.ThrowIfNull(distribuzioneSessioni);
        ArgumentNullException.ThrowIfNull(istogrammaSessioni);
        ArgumentNullException.ThrowIfNull(confrontoStrategie);
        ArgumentNullException.ThrowIfNull(confrontoConteggio);
        ArgumentNullException.ThrowIfNull(confrontoNumeroMazzi);
        ArgumentNullException.ThrowIfNull(confrontoPenetrazione);
        ArgumentNullException.ThrowIfNull(analisiCasino);
        ArgumentNullException.ThrowIfNull(andamentoCasino);

        SessionePrincipale = sessionePrincipale;
        Andamento = Array.AsReadOnly(andamento.ToArray());
        DistribuzioneSessioni = Array.AsReadOnly(distribuzioneSessioni.ToArray());
        IstogrammaSessioni = Array.AsReadOnly(istogrammaSessioni.ToArray());
        ConfrontoStrategie = Array.AsReadOnly(confrontoStrategie.ToArray());
        ConfrontoConteggio = Array.AsReadOnly(confrontoConteggio.ToArray());
        ConfrontoNumeroMazzi = Array.AsReadOnly(confrontoNumeroMazzi.ToArray());
        ConfrontoPenetrazione = Array.AsReadOnly(confrontoPenetrazione.ToArray());
        AnalisiCasino = analisiCasino;
        AndamentoCasino = Array.AsReadOnly(andamentoCasino.ToArray());

        if (Andamento.Count == 0 || DistribuzioneSessioni.Count == 0 ||
            IstogrammaSessioni.Count == 0 || ConfrontoStrategie.Count == 0 ||
            ConfrontoConteggio.Count == 0 ||
            ConfrontoNumeroMazzi.Count == 0 || ConfrontoPenetrazione.Count == 0 ||
            AndamentoCasino.Count == 0)
        {
            throw new ArgumentException("Il dataset didattico non puo contenere sezioni vuote.");
        }
    }

    public RisultatoSessioneBlackjack SessionePrincipale { get; }
    public IReadOnlyList<CampioneRoundBlackjack> Andamento { get; }
    public IReadOnlyList<RisultatoDistribuzioneSessione> DistribuzioneSessioni { get; }
    public IReadOnlyList<IntervalloIstogramma> IstogrammaSessioni { get; }
    public IReadOnlyList<RisultatoSessioneBlackjack> ConfrontoStrategie { get; }
    public IReadOnlyList<RisultatoSessioneBlackjack> ConfrontoConteggio { get; }
    public IReadOnlyList<RisultatoSessioneBlackjack> ConfrontoNumeroMazzi { get; }
    public IReadOnlyList<RisultatoConfrontoPenetrazione> ConfrontoPenetrazione { get; }
    public RisultatoSessioneCasinoBlackjack AnalisiCasino { get; }
    public IReadOnlyList<CampioneRoundCasinoBlackjack> AndamentoCasino { get; }
}
