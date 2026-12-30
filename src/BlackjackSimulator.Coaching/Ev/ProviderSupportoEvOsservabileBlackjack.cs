using BlackjackSimulator.Play;

namespace BlackjackSimulator.Coaching.Ev;

public sealed class ProviderSupportoEvOsservabileBlackjack : IProviderSupportoEvBlackjack
{
    private readonly AdapterValoreAttesoOsservabileBlackjack _adapter;
    private readonly ConfigurazioneAdapterEvOsservabileBlackjack _configurazione;

    public ProviderSupportoEvOsservabileBlackjack(
        AdapterValoreAttesoOsservabileBlackjack? adapter = null,
        ConfigurazioneAdapterEvOsservabileBlackjack? configurazione = null)
    {
        _adapter = adapter ?? new AdapterValoreAttesoOsservabileBlackjack();
        _configurazione = configurazione ?? new ConfigurazioneAdapterEvOsservabileBlackjack();
    }

    public SupportoEvDecisioneBlackjack ValutaDecisione(RichiestaSupportoEvDecisioneBlackjack richiesta)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        RisultatoConsiglioEvOsservabileBlackjack risultato = _adapter.ValutaDecisione(
            new RichiestaConsiglioEvOsservabileBlackjack(
                richiesta.NumeroMazzi,
                richiesta.CarteVisibiliDalMescolamento,
                richiesta.CarteRimanentiNelSabot,
                richiesta.ContestoTurno,
                richiesta.Regole,
                NormalizzaProfiloFallback(richiesta.ProfiloFallback),
                richiesta.StatoConteggio,
                richiesta.PeekNegativoConfermato),
            _configurazione);

        return new SupportoEvDecisioneBlackjack(
            MappaOrigine(risultato.Origine),
            risultato.AzioneConsigliata,
            risultato.AzioneStrategiaM10,
            risultato.ValoriAttesi,
            risultato.AzioniOttimali,
            MappaFallback(risultato.MotivoFallback),
            risultato.Dettaglio,
            risultato.StatiMemorizzati);
    }

    public SupportoEvAssicurazioneBlackjack ValutaAssicurazione(RichiestaSupportoEvAssicurazioneBlackjack richiesta)
    {
        ArgumentNullException.ThrowIfNull(richiesta);
        RisultatoAssicurazioneEvOsservabileBlackjack risultato = _adapter.ValutaAssicurazione(
            new RichiestaAssicurazioneEvOsservabileBlackjack(
                richiesta.NumeroMazzi,
                richiesta.CarteVisibiliDalMescolamento,
                richiesta.CarteRimanentiNelSabot,
                richiesta.ContestoAssicurazione,
                NormalizzaProfiloFallback(richiesta.ProfiloFallback),
                richiesta.StatoConteggio));

        return new SupportoEvAssicurazioneBlackjack(
            MappaOrigine(risultato.Origine),
            risultato.AssicurazioneConsigliata,
            risultato.AssicurazioneConsigliataM10,
            risultato.RisultatoEsatto?.ProbabilitaBlackjackBanco,
            risultato.RisultatoEsatto?.ValoreAttesoPerUnitaAssicurazione,
            risultato.RisultatoEsatto?.ValoreAttesoPerUnitaPuntataPrincipale,
            MappaFallback(risultato.MotivoFallback),
            risultato.Dettaglio);
    }

    private static ProfiloAssistenteBlackjack NormalizzaProfiloFallback(ProfiloAssistenteBlackjack profilo) =>
        profilo == ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo
            ? profilo
            : ProfiloAssistenteBlackjack.StrategiaBase;

    private static OrigineSupportoEvBlackjack MappaOrigine(OrigineConsiglioEvBlackjack origine) => origine switch
    {
        OrigineConsiglioEvBlackjack.MotoreEsattoM12 => OrigineSupportoEvBlackjack.MotoreEsattoM12,
        OrigineConsiglioEvBlackjack.MotoreConSplitApprossimato => OrigineSupportoEvBlackjack.MotoreConSplitApprossimato,
        OrigineConsiglioEvBlackjack.StrategiaM10Fallback => OrigineSupportoEvBlackjack.StrategiaM10Fallback,
        _ => throw new ArgumentOutOfRangeException(nameof(origine))
    };

    private static MotivoFallbackSupportoEvBlackjack MappaFallback(MotivoFallbackEvBlackjack motivo) => motivo switch
    {
        MotivoFallbackEvBlackjack.Nessuno => MotivoFallbackSupportoEvBlackjack.Nessuno,
        MotivoFallbackEvBlackjack.ComposizioneOsservabileIncoerente => MotivoFallbackSupportoEvBlackjack.ComposizioneOsservabileIncoerente,
        MotivoFallbackEvBlackjack.PeekNegativoNonConfermato => MotivoFallbackSupportoEvBlackjack.PeekNegativoNonConfermato,
        MotivoFallbackEvBlackjack.SplitNonSupportatoNelContesto => MotivoFallbackSupportoEvBlackjack.SplitNonSupportatoNelContesto,
        MotivoFallbackEvBlackjack.AzioneLegaleNonCalcolata => MotivoFallbackSupportoEvBlackjack.AzioneLegaleNonCalcolata,
        MotivoFallbackEvBlackjack.BudgetSuperato => MotivoFallbackSupportoEvBlackjack.BudgetSuperato,
        MotivoFallbackEvBlackjack.CalcoloAnnullato => MotivoFallbackSupportoEvBlackjack.CalcoloAnnullato,
        MotivoFallbackEvBlackjack.CalcoloEsattoNonDisponibile => MotivoFallbackSupportoEvBlackjack.CalcoloEsattoNonDisponibile,
        _ => throw new ArgumentOutOfRangeException(nameof(motivo))
    };
}
