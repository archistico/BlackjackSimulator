using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Play;

public sealed record TrascrizioneRegoleBlackjack(
    bool BancoPescaSuSoft17,
    decimal MoltiplicatoreVincitaBlackjack,
    bool RaddoppioConsentito,
    bool RaddoppioDopoSplitConsentito,
    bool SplitConsentito,
    int NumeroMassimoManiDopoSplit,
    bool UnaCartaSuAssiDivisi,
    bool ResaTardivaConsentita,
    bool AssicurazioneConsentita,
    decimal FrazioneMassimaAssicurazione,
    decimal MoltiplicatoreProfittoAssicurazione);

public sealed record TrascrizioneManoVisibileBlackjack(
    int IndiceMano,
    IReadOnlyList<Carta> Carte,
    int Totale,
    bool ManoSoft,
    decimal Puntata,
    bool Attiva,
    bool DerivataDaSplit);

public sealed record TrascrizioneDecisioneAssicurazioneBlackjack(
    decimal PuntataMassima,
    decimal ImportoScelto,
    bool SuggerimentoRichiesto,
    bool SuggerimentoMostratoPrimaDellaScelta,
    bool AssicurazioneConsigliata,
    decimal ImportoConsigliato,
    string Motivazione,
    int? RunningCount,
    double? TrueCount,
    int? TrueCountIntero,
    bool SceltaConformeAlConsiglio,
    SupportoEvAssicurazioneBlackjack? SupportoEv = null);

public sealed record TrascrizioneDecisioneBlackjack
{
    public TrascrizioneDecisioneBlackjack(
        int numeroDecisione,
        int indiceMano,
        IEnumerable<Carta> carteGiocatore,
        int totaleGiocatore,
        bool manoSoft,
        Carta cartaScopertaBanco,
        IEnumerable<AzioneGiocatoreBlackjack> azioniConsentite,
        AzioneGiocatoreBlackjack azioneScelta,
        decimal puntataMano,
        decimal saldoDisponibile,
        int carteRimanenti,
        IEnumerable<TrascrizioneManoVisibileBlackjack> maniVisibili,
        ModalitaAssistenteBlackjack modalitaAssistente,
        ProfiloAssistenteBlackjack profiloAssistente,
        bool suggerimentoRichiesto,
        bool suggerimentoMostratoPrimaDellaScelta,
        SuggerimentoDecisioneBlackjack suggerimento)
    {
        ArgumentNullException.ThrowIfNull(carteGiocatore);
        ArgumentNullException.ThrowIfNull(cartaScopertaBanco);
        ArgumentNullException.ThrowIfNull(azioniConsentite);
        ArgumentNullException.ThrowIfNull(maniVisibili);
        ArgumentNullException.ThrowIfNull(suggerimento);
        if (carteRimanenti < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanenti));
        }

        NumeroDecisione = numeroDecisione;
        IndiceMano = indiceMano;
        CarteGiocatore = Array.AsReadOnly(carteGiocatore.ToArray());
        TotaleGiocatore = totaleGiocatore;
        ManoSoft = manoSoft;
        CartaScopertaBanco = cartaScopertaBanco;
        AzioniConsentite = Array.AsReadOnly(azioniConsentite.ToArray());
        AzioneScelta = azioneScelta;
        PuntataMano = puntataMano;
        SaldoDisponibile = saldoDisponibile;
        CarteRimanenti = carteRimanenti;
        ManiVisibili = Array.AsReadOnly(maniVisibili.ToArray());
        ModalitaAssistente = modalitaAssistente;
        ProfiloAssistente = profiloAssistente;
        SuggerimentoRichiesto = suggerimentoRichiesto;
        SuggerimentoMostratoPrimaDellaScelta = suggerimentoMostratoPrimaDellaScelta;
        AzioneStrategiaBase = suggerimento.AzioneStrategiaBase;
        AzioneConsigliata = suggerimento.AzioneConsigliata;
        DeviazioneHiLoApplicata = suggerimento.DeviazioneHiLoApplicata;
        Motivazione = suggerimento.Motivazione;
        RunningCount = suggerimento.RunningCount;
        TrueCount = suggerimento.TrueCount;
        TrueCountIntero = suggerimento.TrueCountIntero;
        SupportoEv = suggerimento.SupportoEv;
        PerditaEvScelta = suggerimento.SupportoEv?.PerditaEv(azioneScelta);
        SceltaConformeAlConsiglio = azioneScelta == suggerimento.AzioneConsigliata;
    }

    public int NumeroDecisione { get; }
    public int IndiceMano { get; }
    public IReadOnlyList<Carta> CarteGiocatore { get; }
    public int TotaleGiocatore { get; }
    public bool ManoSoft { get; }
    public Carta CartaScopertaBanco { get; }
    public IReadOnlyList<AzioneGiocatoreBlackjack> AzioniConsentite { get; }
    public AzioneGiocatoreBlackjack AzioneScelta { get; }
    public decimal PuntataMano { get; }
    public decimal SaldoDisponibile { get; }
    public int CarteRimanenti { get; }
    public IReadOnlyList<TrascrizioneManoVisibileBlackjack> ManiVisibili { get; }
    public ModalitaAssistenteBlackjack ModalitaAssistente { get; }
    public ProfiloAssistenteBlackjack ProfiloAssistente { get; }
    public bool SuggerimentoRichiesto { get; }
    public bool SuggerimentoMostratoPrimaDellaScelta { get; }
    public AzioneGiocatoreBlackjack AzioneStrategiaBase { get; }
    public AzioneGiocatoreBlackjack AzioneConsigliata { get; }
    public bool DeviazioneHiLoApplicata { get; }
    public string Motivazione { get; }
    public int? RunningCount { get; }
    public double? TrueCount { get; }
    public int? TrueCountIntero { get; }
    public SupportoEvDecisioneBlackjack? SupportoEv { get; }
    public double? PerditaEvScelta { get; }
    public bool SceltaConformeAlConsiglio { get; }
}

public sealed record TrascrizioneManoFinaleBlackjack(
    int IndiceMano,
    IReadOnlyList<Carta> Carte,
    int Totale,
    bool ManoSoft,
    decimal Puntata,
    EsitoRoundBlackjack Esito,
    CausaEsitoRoundBlackjack Causa,
    decimal Restituzione,
    decimal VariazioneNetta);

public sealed record TrascrizioneRoundBlackjack
{
    public TrascrizioneRoundBlackjack(
        int numeroRound,
        bool mescolatoPrimaDelRound,
        int carteRimanentiPrimaDelRound,
        int carteRimanentiDopoIlRound,
        decimal saldoPrimaDelRound,
        decimal puntataIniziale,
        decimal puntataAssicurazione,
        TrascrizioneDecisioneAssicurazioneBlackjack? decisioneAssicurazione,
        IEnumerable<TrascrizioneDecisioneBlackjack> decisioni,
        IEnumerable<TrascrizioneManoFinaleBlackjack> maniFinali,
        IEnumerable<Carta> carteBancoFinali,
        int totaleBanco,
        bool bancoSoft,
        bool bancoBlackjack,
        bool bancoSballato,
        EsitoRoundBlackjack esitoPrincipale,
        CausaEsitoRoundBlackjack causaPrincipale,
        decimal totalePuntato,
        decimal restituzioneTotale,
        decimal variazioneNetta,
        decimal saldoDopoIlRound,
        bool scartiRimescolati = false)
    {
        ArgumentNullException.ThrowIfNull(decisioni);
        ArgumentNullException.ThrowIfNull(maniFinali);
        ArgumentNullException.ThrowIfNull(carteBancoFinali);
        if (carteRimanentiPrimaDelRound < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanentiPrimaDelRound));
        }

        // Se gli scarti sono tornati in gioco, a fine round possono restare piu carte che all'inizio.
        if (carteRimanentiDopoIlRound < 0 ||
            (!scartiRimescolati && carteRimanentiDopoIlRound > carteRimanentiPrimaDelRound))
        {
            throw new ArgumentOutOfRangeException(nameof(carteRimanentiDopoIlRound));
        }

        Decisioni = Array.AsReadOnly(decisioni.ToArray());
        ManiFinali = Array.AsReadOnly(maniFinali.ToArray());
        CarteBancoFinali = Array.AsReadOnly(carteBancoFinali.ToArray());
        NumeroRound = numeroRound;
        MescolatoPrimaDelRound = mescolatoPrimaDelRound;
        CarteRimanentiPrimaDelRound = carteRimanentiPrimaDelRound;
        CarteRimanentiDopoIlRound = carteRimanentiDopoIlRound;
        SaldoPrimaDelRound = saldoPrimaDelRound;
        PuntataIniziale = puntataIniziale;
        PuntataAssicurazione = puntataAssicurazione;
        DecisioneAssicurazione = decisioneAssicurazione;
        TotaleBanco = totaleBanco;
        BancoSoft = bancoSoft;
        BancoBlackjack = bancoBlackjack;
        BancoSballato = bancoSballato;
        EsitoPrincipale = esitoPrincipale;
        CausaPrincipale = causaPrincipale;
        TotalePuntato = totalePuntato;
        RestituzioneTotale = restituzioneTotale;
        VariazioneNetta = variazioneNetta;
        SaldoDopoIlRound = saldoDopoIlRound;
        ScartiRimescolati = scartiRimescolati;
    }

    public int NumeroRound { get; }
    public bool MescolatoPrimaDelRound { get; }
    public int CarteRimanentiPrimaDelRound { get; }
    public int CarteRimanentiDopoIlRound { get; }

    /// <summary>Vero se il sabot e finito durante il round e gli scarti sono stati rimescolati.</summary>
    public bool ScartiRimescolati { get; }
    public decimal SaldoPrimaDelRound { get; }
    public decimal PuntataIniziale { get; }
    public decimal PuntataAssicurazione { get; }
    public TrascrizioneDecisioneAssicurazioneBlackjack? DecisioneAssicurazione { get; }
    public IReadOnlyList<TrascrizioneDecisioneBlackjack> Decisioni { get; }
    public IReadOnlyList<TrascrizioneManoFinaleBlackjack> ManiFinali { get; }
    public IReadOnlyList<Carta> CarteBancoFinali { get; }
    public int TotaleBanco { get; }
    public bool BancoSoft { get; }
    public bool BancoBlackjack { get; }
    public bool BancoSballato { get; }
    public EsitoRoundBlackjack EsitoPrincipale { get; }
    public CausaEsitoRoundBlackjack CausaPrincipale { get; }
    public decimal TotalePuntato { get; }
    public decimal RestituzioneTotale { get; }
    public decimal VariazioneNetta { get; }
    public decimal SaldoDopoIlRound { get; }
}

public sealed record TrascrizioneSessioneBlackjack
{
    public const string VersioneSchemaCorrente = "blackjack-session-v3";

    public TrascrizioneSessioneBlackjack(
        string nomeGiocatore,
        int seed,
        int numeroMazzi,
        double penetrazione,
        TrascrizioneRegoleBlackjack regole,
        ModalitaAssistenteBlackjack modalitaAssistente,
        ProfiloAssistenteBlackjack profiloAssistente,
        decimal saldoIniziale,
        decimal saldoFinale,
        int numeroMescolamenti,
        bool uscitaRichiesta,
        IEnumerable<TrascrizioneRoundBlackjack> round)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nomeGiocatore);
        ArgumentNullException.ThrowIfNull(regole);
        ArgumentNullException.ThrowIfNull(round);
        NomeGiocatore = nomeGiocatore;
        Seed = seed;
        NumeroMazzi = numeroMazzi;
        Penetrazione = penetrazione;
        Regole = regole;
        ModalitaAssistente = modalitaAssistente;
        ProfiloAssistente = profiloAssistente;
        SaldoIniziale = saldoIniziale;
        SaldoFinale = saldoFinale;
        NumeroMescolamenti = numeroMescolamenti;
        UscitaRichiesta = uscitaRichiesta;
        Round = Array.AsReadOnly(round.ToArray());
    }

    public string VersioneSchema => VersioneSchemaCorrente;
    public string NomeGiocatore { get; }
    public int Seed { get; }
    public int NumeroMazzi { get; }
    public double Penetrazione { get; }
    public TrascrizioneRegoleBlackjack Regole { get; }
    public ModalitaAssistenteBlackjack ModalitaAssistente { get; }
    public ProfiloAssistenteBlackjack ProfiloAssistente { get; }
    public decimal SaldoIniziale { get; }
    public decimal SaldoFinale { get; }
    public decimal VariazioneNetta => SaldoFinale - SaldoIniziale;
    public int NumeroMescolamenti { get; }
    public bool UscitaRichiesta { get; }
    public IReadOnlyList<TrascrizioneRoundBlackjack> Round { get; }
}
