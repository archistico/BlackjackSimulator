using System.Collections.ObjectModel;
using System.Text.Json.Serialization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Play;

public enum OrigineSupportoEvBlackjack
{
    MotoreEsattoM12,
    StrategiaM10Fallback,

    /// <summary>EV esatti per tutte le azioni tranne lo Split, che e approssimato.</summary>
    MotoreConSplitApprossimato
}

public enum MotivoFallbackSupportoEvBlackjack
{
    Nessuno,
    ProviderNonDisponibile,
    ComposizioneOsservabileIncoerente,
    PeekNegativoNonConfermato,
    SplitNonSupportatoNelContesto,
    AzioneLegaleNonCalcolata,
    BudgetSuperato,
    CalcoloAnnullato,
    CalcoloEsattoNonDisponibile
}

public sealed record RichiestaSupportoEvDecisioneBlackjack(
    int NumeroMazzi,
    IReadOnlyList<Carta> CarteVisibiliDalMescolamento,
    int CarteRimanentiNelSabot,
    ContestoTurnoInterattivoBlackjack ContestoTurno,
    RegoleRoundBlackjack Regole,
    ProfiloAssistenteBlackjack ProfiloFallback,
    StatoConteggioHiLo StatoConteggio,
    bool PeekNegativoConfermato);

public sealed record RichiestaSupportoEvAssicurazioneBlackjack(
    int NumeroMazzi,
    IReadOnlyList<Carta> CarteVisibiliDalMescolamento,
    int CarteRimanentiNelSabot,
    ContestoAssicurazioneInterattivaBlackjack ContestoAssicurazione,
    ProfiloAssistenteBlackjack ProfiloFallback,
    StatoConteggioHiLo StatoConteggio);

public sealed record SupportoEvDecisioneBlackjack
{
    public SupportoEvDecisioneBlackjack(
        OrigineSupportoEvBlackjack origine,
        AzioneGiocatoreBlackjack azioneConsigliata,
        AzioneGiocatoreBlackjack azioneStrategiaM10,
        IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> valoriAttesi,
        IReadOnlyList<AzioneGiocatoreBlackjack> azioniOttimali,
        MotivoFallbackSupportoEvBlackjack motivoFallback,
        string dettaglio,
        long statiMemorizzati)
    {
        ArgumentNullException.ThrowIfNull(valoriAttesi);
        ArgumentNullException.ThrowIfNull(azioniOttimali);
        ArgumentException.ThrowIfNullOrWhiteSpace(dettaglio);
        Origine = origine;
        AzioneConsigliata = azioneConsigliata;
        AzioneStrategiaM10 = azioneStrategiaM10;
        ValoriAttesi = new ReadOnlyDictionary<AzioneGiocatoreBlackjack, double>(
            new Dictionary<AzioneGiocatoreBlackjack, double>(valoriAttesi));
        AzioniOttimali = Array.AsReadOnly(azioniOttimali.ToArray());
        MotivoFallback = motivoFallback;
        Dettaglio = dettaglio;
        StatiMemorizzati = statiMemorizzati;
    }

    public OrigineSupportoEvBlackjack Origine { get; }
    public bool EvDisponibile => Origine != OrigineSupportoEvBlackjack.StrategiaM10Fallback;
    public AzioneGiocatoreBlackjack AzioneConsigliata { get; }
    public AzioneGiocatoreBlackjack AzioneStrategiaM10 { get; }
    /// <summary>
    /// EV esatti per azione. In fallback puo contenere solo una parte delle azioni legali:
    /// quei valori sono informativi e non determinano il consiglio ne la perdita EV.
    /// </summary>
    public IReadOnlyDictionary<AzioneGiocatoreBlackjack, double> ValoriAttesi { get; }

    /// <summary>Vero se il valore di questa azione e una stima e non un calcolo esatto.</summary>
    public bool EvApprossimato(AzioneGiocatoreBlackjack azione) =>
        azione == AzioneGiocatoreBlackjack.Split &&
        Origine == OrigineSupportoEvBlackjack.MotoreConSplitApprossimato;

    [JsonIgnore]
    public bool HaEvParziali => !EvDisponibile && ValoriAttesi.Count > 0;

    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniOttimali { get; }
    public MotivoFallbackSupportoEvBlackjack MotivoFallback { get; }
    public string Dettaglio { get; }
    public long StatiMemorizzati { get; }
    public double? ValoreAttesoMigliore => EvDisponibile && ValoriAttesi.Count > 0 ? ValoriAttesi.Values.Max() : null;

    public double? PerditaEv(AzioneGiocatoreBlackjack azione)
    {
        double? valoreMigliore = ValoreAttesoMigliore;
        if (!valoreMigliore.HasValue || !ValoriAttesi.TryGetValue(azione, out double valore))
        {
            return null;
        }

        return Math.Max(0d, valoreMigliore.Value - valore);
    }

    public static SupportoEvDecisioneBlackjack ProviderAssente(AzioneGiocatoreBlackjack azioneM10) =>
        new(
            OrigineSupportoEvBlackjack.StrategiaM10Fallback,
            azioneM10,
            azioneM10,
            new Dictionary<AzioneGiocatoreBlackjack, double>(),
            Array.Empty<AzioneGiocatoreBlackjack>(),
            MotivoFallbackSupportoEvBlackjack.ProviderNonDisponibile,
            "Il provider EV non e disponibile: viene usato il riferimento M10.",
            0);
}

public sealed record SupportoEvAssicurazioneBlackjack(
    OrigineSupportoEvBlackjack Origine,
    bool AssicurazioneConsigliata,
    bool AssicurazioneConsigliataM10,
    double? ProbabilitaBlackjackBanco,
    double? EvPerUnitaAssicurata,
    double? EvRispettoPuntataPrincipale,
    MotivoFallbackSupportoEvBlackjack MotivoFallback,
    string Dettaglio)
{
    public bool EvDisponibile => Origine == OrigineSupportoEvBlackjack.MotoreEsattoM12;

    public static SupportoEvAssicurazioneBlackjack ProviderAssente(bool consiglioM10) =>
        new(
            OrigineSupportoEvBlackjack.StrategiaM10Fallback,
            consiglioM10,
            consiglioM10,
            null,
            null,
            null,
            MotivoFallbackSupportoEvBlackjack.ProviderNonDisponibile,
            "Il provider EV non e disponibile: viene usato il riferimento M10.");
}

public interface IProviderSupportoEvBlackjack
{
    SupportoEvDecisioneBlackjack ValutaDecisione(RichiestaSupportoEvDecisioneBlackjack richiesta);

    SupportoEvAssicurazioneBlackjack ValutaAssicurazione(RichiestaSupportoEvAssicurazioneBlackjack richiesta);
}
