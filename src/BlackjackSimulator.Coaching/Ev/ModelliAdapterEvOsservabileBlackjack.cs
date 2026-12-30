using System.Collections.ObjectModel;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;
using BlackjackSimulator.Play;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Coaching.Ev;

public enum OrigineConsiglioEvBlackjack
{
    MotoreEsattoM12,
    StrategiaM10Fallback,

    /// <summary>EV esatti per tutte le azioni tranne lo Split, che e approssimato.</summary>
    MotoreConSplitApprossimato
}

public enum MotivoFallbackEvBlackjack
{
    Nessuno,
    ComposizioneOsservabileIncoerente,
    PeekNegativoNonConfermato,
    SplitNonSupportatoNelContesto,
    AzioneLegaleNonCalcolata,
    BudgetSuperato,
    CalcoloAnnullato,
    CalcoloEsattoNonDisponibile
}

public sealed record ConfigurazioneAdapterEvOsservabileBlackjack
{
    /// <summary>
    /// Copre ogni mano iniziale fino a 8 mazzi, Split approssimato compreso: il caso piu costoso
    /// misurato e Due-Due contro 2, con circa 11 milioni di stati.
    /// </summary>
    public const int BudgetStatiPredefinito = 15_000_000;

    /// <summary>Limite ulteriore per lo Split esatto, i cui stati occupano molta piu memoria.</summary>
    public const int BudgetMassimoStatiSplit = 1_000_000;

    public ConfigurazioneAdapterEvOsservabileBlackjack(
        int massimoStatiMemorizzati = BudgetStatiPredefinito,
        CancellationToken cancellationToken = default)
    {
        if (massimoStatiMemorizzati <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(massimoStatiMemorizzati));
        }

        MassimoStatiMemorizzati = massimoStatiMemorizzati;
        CancellationToken = cancellationToken;
    }

    public int MassimoStatiMemorizzati { get; }

    public CancellationToken CancellationToken { get; }

    internal VincoliCalcoloProbabilitaBlackjack CreaVincoli(int? massimoStatiOverride = null) =>
        new(massimoStatiOverride ?? MassimoStatiMemorizzati, CancellationToken);
}

public sealed record RichiestaConsiglioEvOsservabileBlackjack
{
    public RichiestaConsiglioEvOsservabileBlackjack(
        int numeroMazzi,
        IEnumerable<Carta> carteVisibiliDalMescolamento,
        int carteRimanentiNelSabot,
        ContestoTurnoInterattivoBlackjack contestoTurno,
        RegoleRoundBlackjack regole,
        ProfiloAssistenteBlackjack profiloFallback,
        StatoConteggioHiLo statoConteggio,
        bool peekNegativoConfermato)
    {
        if (numeroMazzi is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroMazzi));
        }

        ArgumentNullException.ThrowIfNull(carteVisibiliDalMescolamento);
        ArgumentNullException.ThrowIfNull(contestoTurno);
        ArgumentNullException.ThrowIfNull(regole);
        ArgumentNullException.ThrowIfNull(statoConteggio);

        Carta[] carteVisibili = carteVisibiliDalMescolamento.ToArray();
        if (carteVisibili.Any(carta => carta is null || carta.IsJolly))
        {
            throw new ArgumentException("Le carte visibili devono essere carte Blackjack ordinarie.", nameof(carteVisibiliDalMescolamento));
        }

        int totaleCarte = checked(numeroMazzi * 52);
        if (carteRimanentiNelSabot is < 0 || carteRimanentiNelSabot > totaleCarte)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanentiNelSabot));
        }

        if (!Enum.IsDefined(profiloFallback))
        {
            throw new ArgumentOutOfRangeException(nameof(profiloFallback));
        }

        if (contestoTurno.BancoPescaSuSoft17 != regole.RegoleBanco.PescaSuSoft17)
        {
            throw new ArgumentException("Il contesto del turno e le regole del banco non coincidono.", nameof(regole));
        }

        if (contestoTurno.AzioniConsentite.Count == 0)
        {
            throw new ArgumentException("Il turno deve esporre almeno un'azione consentita.", nameof(contestoTurno));
        }

        if (contestoTurno.Mani.Count(mano => mano.Attiva) != 1)
        {
            throw new ArgumentException("Il turno deve contenere esattamente una mano attiva.", nameof(contestoTurno));
        }

        NumeroMazzi = numeroMazzi;
        CarteVisibiliDalMescolamento = Array.AsReadOnly(carteVisibili);
        CarteRimanentiNelSabot = carteRimanentiNelSabot;
        ContestoTurno = contestoTurno;
        Regole = regole;
        ProfiloFallback = profiloFallback;
        StatoConteggio = statoConteggio;
        PeekNegativoConfermato = peekNegativoConfermato;
    }

    public int NumeroMazzi { get; }
    public IReadOnlyList<Carta> CarteVisibiliDalMescolamento { get; }
    public int CarteRimanentiNelSabot { get; }
    public ContestoTurnoInterattivoBlackjack ContestoTurno { get; }
    public RegoleRoundBlackjack Regole { get; }
    public ProfiloAssistenteBlackjack ProfiloFallback { get; }
    public StatoConteggioHiLo StatoConteggio { get; }
    public bool PeekNegativoConfermato { get; }
}

public sealed record RichiestaAssicurazioneEvOsservabileBlackjack
{
    public RichiestaAssicurazioneEvOsservabileBlackjack(
        int numeroMazzi,
        IEnumerable<Carta> carteVisibiliDalMescolamento,
        int carteRimanentiNelSabot,
        ContestoAssicurazioneInterattivaBlackjack contestoAssicurazione,
        ProfiloAssistenteBlackjack profiloFallback,
        StatoConteggioHiLo statoConteggio)
    {
        if (numeroMazzi is < 1 or > 8)
        {
            throw new ArgumentOutOfRangeException(nameof(numeroMazzi));
        }

        ArgumentNullException.ThrowIfNull(carteVisibiliDalMescolamento);
        ArgumentNullException.ThrowIfNull(contestoAssicurazione);
        ArgumentNullException.ThrowIfNull(statoConteggio);

        Carta[] carteVisibili = carteVisibiliDalMescolamento.ToArray();
        if (carteVisibili.Any(carta => carta is null || carta.IsJolly))
        {
            throw new ArgumentException("Le carte visibili devono essere carte Blackjack ordinarie.", nameof(carteVisibiliDalMescolamento));
        }

        int totaleCarte = checked(numeroMazzi * 52);
        if (carteRimanentiNelSabot is < 0 || carteRimanentiNelSabot > totaleCarte)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanentiNelSabot));
        }

        if (!Enum.IsDefined(profiloFallback))
        {
            throw new ArgumentOutOfRangeException(nameof(profiloFallback));
        }

        if (contestoAssicurazione.CartaScopertaBanco.Rango != Rango.Asso)
        {
            throw new ArgumentException("L'assicurazione e disponibile soltanto contro un Asso scoperto.", nameof(contestoAssicurazione));
        }

        NumeroMazzi = numeroMazzi;
        CarteVisibiliDalMescolamento = Array.AsReadOnly(carteVisibili);
        CarteRimanentiNelSabot = carteRimanentiNelSabot;
        ContestoAssicurazione = contestoAssicurazione;
        ProfiloFallback = profiloFallback;
        StatoConteggio = statoConteggio;
    }

    public int NumeroMazzi { get; }
    public IReadOnlyList<Carta> CarteVisibiliDalMescolamento { get; }
    public int CarteRimanentiNelSabot { get; }
    public ContestoAssicurazioneInterattivaBlackjack ContestoAssicurazione { get; }
    public ProfiloAssistenteBlackjack ProfiloFallback { get; }
    public StatoConteggioHiLo StatoConteggio { get; }
}

public sealed record ImprontaInputEvOsservabileBlackjack(
    int NumeroMazzi,
    int CarteVisibili,
    int CarteRimanentiNelSabot,
    int CarteIgnoteInclusaHoleCard,
    ComposizioneSabotBlackjack ComposizioneResidua,
    IReadOnlyList<CategoriaCartaBlackjack> ManoGiocatore,
    CategoriaCartaBlackjack CartaScopertaBanco,
    IReadOnlyList<AzioneGiocatoreBlackjack> AzioniConsentite,
    bool BancoPescaSuSoft17,
    bool PeekNegativoConfermato);

public sealed record RisultatoConsiglioEvOsservabileBlackjack
{
    public const string VersioneContrattoCorrente = "blackjack-observable-ev-adapter-v1";

    internal RisultatoConsiglioEvOsservabileBlackjack(
        OrigineConsiglioEvBlackjack origine,
        AzioneGiocatoreBlackjack azioneConsigliata,
        AzioneGiocatoreBlackjack azioneStrategiaM10,
        IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valoriAttesi,
        IReadOnlyList<AzioneGiocatoreBlackjack> azioniOttimali,
        MotivoFallbackEvBlackjack motivoFallback,
        string dettaglio,
        ImprontaInputEvOsservabileBlackjack? input,
        long statiMemorizzati)
    {
        Origine = origine;
        AzioneConsigliata = azioneConsigliata;
        AzioneStrategiaM10 = azioneStrategiaM10;
        ValoriAttesi = new ReadOnlyDictionary<AzioneGiocatoreBlackjack, double>(
            new Dictionary<AzioneGiocatoreBlackjack, double>(valoriAttesi));
        AzioniOttimali = Array.AsReadOnly(azioniOttimali.ToArray());
        MotivoFallback = motivoFallback;
        Dettaglio = dettaglio;
        Input = input;
        StatiMemorizzati = statiMemorizzati;
    }

    public string VersioneContratto => VersioneContrattoCorrente;
    public OrigineConsiglioEvBlackjack Origine { get; }
    public bool EvDisponibile => Origine != OrigineConsiglioEvBlackjack.StrategiaM10Fallback;
    public AzioneGiocatoreBlackjack AzioneConsigliata { get; }
    public AzioneGiocatoreBlackjack AzioneStrategiaM10 { get; }
    public IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> ValoriAttesi { get; }
    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniOttimali { get; }
    public MotivoFallbackEvBlackjack MotivoFallback { get; }
    public string Dettaglio { get; }
    public ImprontaInputEvOsservabileBlackjack? Input { get; }
    public long StatiMemorizzati { get; }
}

public sealed record RisultatoAssicurazioneEvOsservabileBlackjack
{
    internal RisultatoAssicurazioneEvOsservabileBlackjack(
        OrigineConsiglioEvBlackjack origine,
        bool assicurazioneConsigliata,
        bool assicurazioneConsigliataM10,
        RisultatoValoreAttesoAssicurazioneBlackjack? risultatoEsatto,
        MotivoFallbackEvBlackjack motivoFallback,
        string dettaglio,
        ComposizioneSabotBlackjack? composizioneResidua)
    {
        Origine = origine;
        AssicurazioneConsigliata = assicurazioneConsigliata;
        AssicurazioneConsigliataM10 = assicurazioneConsigliataM10;
        RisultatoEsatto = risultatoEsatto;
        MotivoFallback = motivoFallback;
        Dettaglio = dettaglio;
        ComposizioneResidua = composizioneResidua;
    }

    public string VersioneContratto => RisultatoConsiglioEvOsservabileBlackjack.VersioneContrattoCorrente;
    public OrigineConsiglioEvBlackjack Origine { get; }
    public bool EvDisponibile => RisultatoEsatto is not null;
    public bool AssicurazioneConsigliata { get; }
    public bool AssicurazioneConsigliataM10 { get; }
    public RisultatoValoreAttesoAssicurazioneBlackjack? RisultatoEsatto { get; }
    public MotivoFallbackEvBlackjack MotivoFallback { get; }
    public string Dettaglio { get; }
    public ComposizioneSabotBlackjack? ComposizioneResidua { get; }
}
