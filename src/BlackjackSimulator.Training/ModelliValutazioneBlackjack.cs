using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;

namespace BlackjackSimulator.Training;

public enum TipoDecisioneValutataBlackjack
{
    Azione,
    Assicurazione
}

public enum CategoriaDecisioneBlackjack
{
    ManoHard,
    ManoSoft,
    Coppia,
    Assicurazione
}

public enum LivelloValutazioneBlackjack
{
    NessunaDecisione,
    DaRivedere,
    InCrescita,
    Solida,
    Eccellente
}

public enum ClassificazioneCostoEvBlackjack
{
    NonValutabile,
    Ottimale,
    QuasiEquivalente,
    ErroreRilevante
}

public sealed record ValutazioneDecisioneBlackjack(
    int NumeroRound,
    int NumeroDecisione,
    int IndiceMano,
    TipoDecisioneValutataBlackjack Tipo,
    CategoriaDecisioneBlackjack Categoria,
    string Situazione,
    IReadOnlyList<Carta> CarteGiocatore,
    Carta? CartaScopertaBanco,
    IReadOnlyList<AzioneGiocatoreBlackjack> AzioniConsentite,
    AzioneGiocatoreBlackjack? AzioneScelta,
    AzioneGiocatoreBlackjack? AzioneStrategiaBase,
    AzioneGiocatoreBlackjack? AzioneConsigliata,
    bool? AssicurazioneScelta,
    bool? AssicurazioneConsigliata,
    bool SceltaConforme,
    bool SceltaConformeStrategiaBase,
    bool SuggerimentoMostratoPrimaDellaScelta,
    bool SuggerimentoRichiesto,
    bool DeviazioneHiLoApplicata,
    decimal PuntiAutonomia,
    string Motivazione,
    int? RunningCount,
    double? TrueCount,
    int? TrueCountIntero,
    OrigineSupportoEvBlackjack? OrigineEv = null,
    ClassificazioneCostoEvBlackjack ClassificazioneEv = ClassificazioneCostoEvBlackjack.NonValutabile,
    double? ValoreAttesoScelta = null,
    double? ValoreAttesoMigliore = null,
    double? PerditaEvPerUnitaPuntata = null,
    decimal? PerditaEvStimata = null);

public sealed record RiepilogoGruppoValutazioneBlackjack(
    string Chiave,
    int Decisioni,
    int Corrette,
    int Errori)
{
    public double AderenzaPercentuale => Decisioni == 0 ? 0d : Corrette * 100d / Decisioni;
}

public sealed record ErroreRicorrenteBlackjack(
    string Situazione,
    CategoriaDecisioneBlackjack Categoria,
    int Occorrenze,
    string SceltaEffettuata,
    string SceltaConsigliata,
    string Motivazione,
    int DecisioniEvValutate = 0,
    decimal PerditaEvCumulativa = 0m,
    decimal PerditaEvMedia = 0m);

public sealed record RiepilogoPuntateValutazioneBlackjack(
    int RoundConPuntata,
    decimal PuntataMinima,
    decimal PuntataMassima,
    decimal PuntataMedia,
    bool PuntataVariabile,
    string Nota);

public sealed record RiepilogoConteggioValutazioneBlackjack(
    int DecisioniConConteggio,
    int DeviazioniHiLoDisponibili,
    int DeviazioniHiLoSeguite,
    int DeviazioniHiLoMancate,
    double? TrueCountMedio,
    int? TrueCountMinimo,
    int? TrueCountMassimo);

public sealed record RiepilogoValoreAttesoValutazioneBlackjack(
    int DecisioniValutate,
    int DecisioniNonValutabili,
    int DecisioniOttimali,
    int DecisioniQuasiEquivalenti,
    int ErroriRilevanti,
    double CoperturaPercentuale,
    double TolleranzaQuasiEquivalentePerUnita,
    decimal PerditaEvCumulativa,
    decimal PerditaEvMediaPerDecisioneValutata,
    decimal PerditaEvMassimaSingola,
    string Nota);

public sealed record SituazioneAllenamentoBlackjack(
    string Id,
    int NumeroRoundOrigine,
    int NumeroDecisioneOrigine,
    TipoDecisioneValutataBlackjack Tipo,
    CategoriaDecisioneBlackjack Categoria,
    string Descrizione,
    IReadOnlyList<Carta> CarteGiocatore,
    Carta? CartaScopertaBanco,
    IReadOnlyList<AzioneGiocatoreBlackjack> AzioniConsentite,
    AzioneGiocatoreBlackjack? AzioneConsigliata,
    bool? AssicurazioneConsigliata,
    bool DeviazioneHiLoApplicata,
    int? RunningCount,
    double? TrueCount,
    int? TrueCountIntero,
    int Occorrenze,
    string Motivazione,
    ClassificazioneCostoEvBlackjack ClassificazioneEv = ClassificazioneCostoEvBlackjack.NonValutabile,
    double? PerditaEvPerUnitaPuntata = null,
    decimal? PerditaEvStimata = null,
    decimal PerditaEvCumulativa = 0m);

public sealed record ValutazioneSessioneBlackjack(
    string VersioneSchema,
    string NomeGiocatore,
    int Seed,
    int RoundGiocati,
    int DecisioniTotali,
    int DecisioniCorrette,
    int DecisioniErrate,
    int DecisioniAutonome,
    int DecisioniAssistite,
    int DecisioniCorretteAutonome,
    int DecisioniConformiStrategiaBase,
    double AderenzaComplessivaPercentuale,
    double AderenzaStrategiaBasePercentuale,
    double? AderenzaAutonomaPercentuale,
    double PercentualeDecisioniAssistite,
    double IndiceAutonomia,
    LivelloValutazioneBlackjack Livello,
    decimal SaldoIniziale,
    decimal SaldoFinale,
    decimal VariazioneEconomica,
    string NotaEconomica,
    string NotaValoreAtteso,
    IReadOnlyList<ValutazioneDecisioneBlackjack> Decisioni,
    IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> PerCategoria,
    IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> PerAzioneConsigliata,
    IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> PerAzioneScelta,
    IReadOnlyList<RiepilogoGruppoValutazioneBlackjack> PerCartaBanco,
    IReadOnlyList<ErroreRicorrenteBlackjack> ErroriRicorrenti,
    RiepilogoConteggioValutazioneBlackjack Conteggio,
    RiepilogoPuntateValutazioneBlackjack Puntate,
    IReadOnlyList<SituazioneAllenamentoBlackjack> SituazioniAllenamento,
    RiepilogoValoreAttesoValutazioneBlackjack? ValoreAtteso = null)
{
    public const string VersioneSchemaCorrente = "blackjack-assessment-v2";
}
