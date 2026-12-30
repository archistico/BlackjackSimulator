namespace BlackjackSimulator.Core.Simulation;

public sealed record RisultatoSessioneBlackjack
{
    internal RisultatoSessioneBlackjack(
        string nomeStrategiaGioco,
        string nomeStrategiaPuntata,
        int seed,
        int numeroMazzi,
        int roundGiocati,
        int maniGiocate,
        int vittorie,
        int perdite,
        int push,
        int blackjack,
        int doubleDown,
        int split,
        int surrender,
        int numeroMescolamenti,
        decimal totalePuntato,
        decimal restituzioneTotale,
        double mediaProfittoPerRound,
        double varianzaProfittoPerRound,
        double deviazioneStandardProfittoPerRound,
        double erroreStandardProfittoPerRound,
        IntervalloConfidenza intervalloConfidenzaMedia,
        double trueCountMedioAllaPuntata,
        int trueCountMinimoAllaPuntata,
        int trueCountMassimoAllaPuntata,
        int roundConTrueCountPositivo,
        double? penetrazioneEffettivaMedia,
        int mescolamentiAnticipati,
        int rimescolamentiScarti,
        decimal totalePuntateIniziali)
    {
        NomeStrategiaGioco = nomeStrategiaGioco;
        NomeStrategiaPuntata = nomeStrategiaPuntata;
        Seed = seed;
        NumeroMazzi = numeroMazzi;
        RoundGiocati = roundGiocati;
        ManiGiocate = maniGiocate;
        Vittorie = vittorie;
        Perdite = perdite;
        Push = push;
        Blackjack = blackjack;
        DoubleDown = doubleDown;
        Split = split;
        Surrender = surrender;
        NumeroMescolamenti = numeroMescolamenti;
        TotalePuntato = totalePuntato;
        RestituzioneTotale = restituzioneTotale;
        MediaProfittoPerRound = mediaProfittoPerRound;
        VarianzaProfittoPerRound = varianzaProfittoPerRound;
        DeviazioneStandardProfittoPerRound = deviazioneStandardProfittoPerRound;
        ErroreStandardProfittoPerRound = erroreStandardProfittoPerRound;
        IntervalloConfidenzaMedia = intervalloConfidenzaMedia;
        TrueCountMedioAllaPuntata = trueCountMedioAllaPuntata;
        TrueCountMinimoAllaPuntata = trueCountMinimoAllaPuntata;
        TrueCountMassimoAllaPuntata = trueCountMassimoAllaPuntata;
        RoundConTrueCountPositivo = roundConTrueCountPositivo;
        PenetrazioneEffettivaMedia = penetrazioneEffettivaMedia;
        MescolamentiAnticipati = mescolamentiAnticipati;
        RimescolamentiScarti = rimescolamentiScarti;
        TotalePuntateIniziali = totalePuntateIniziali;
    }

    public string NomeStrategiaGioco { get; }

    public string NomeStrategiaPuntata { get; }

    public int Seed { get; }

    public int NumeroMazzi { get; }

    public int RoundGiocati { get; }

    public int ManiGiocate { get; }

    public int Vittorie { get; }

    public int Perdite { get; }

    public int Push { get; }

    public int Blackjack { get; }

    public int DoubleDown { get; }

    public int Split { get; }

    public int Surrender { get; }

    /// <summary>Include il mescolamento iniziale.</summary>
    public int NumeroMescolamenti { get; }

    public int NumeroRimescolamenti => Math.Max(0, NumeroMescolamenti - 1);

    /// <summary>
    /// Quota media di sabot distribuita al momento dei rimescolamenti; <c>null</c> se non ce ne sono stati.
    /// Puo essere inferiore alla penetrazione configurata se mancano le carte per iniziare un round.
    /// </summary>
    public double? PenetrazioneEffettivaMedia { get; }

    /// <summary>Rimescolamenti imposti dalla mancanza di carte per un nuovo round, prima di raggiungere la carta di taglio.</summary>
    public int MescolamentiAnticipati { get; }

    /// <summary>Volte in cui il sabot e finito a meta round e si sono rimescolati gli scarti.</summary>
    public int RimescolamentiScarti { get; }

    /// <summary>Somma delle sole puntate di apertura dei round, senza split e raddoppi.</summary>
    public decimal TotalePuntateIniziali { get; }

    /// <summary>Tutte le somme impegnate, compresi split e raddoppi.</summary>
    public decimal TotalePuntato { get; }

    public decimal RestituzioneTotale { get; }

    public decimal PuntataMedia => RoundGiocati == 0
        ? 0m
        : TotalePuntato / RoundGiocati;

    public decimal ProfittoGiocatore => RestituzioneTotale - TotalePuntato;

    public decimal ProfittoBanco => -ProfittoGiocatore;

    public double Rtp => TotalePuntato == 0m
        ? 0d
        : (double)(RestituzioneTotale / TotalePuntato);

    /// <summary>
    /// Margine del banco sulle puntate iniziali: e la definizione usata di solito
    /// quando si pubblica il margine di un tavolo.
    /// </summary>
    public double MargineBancoPerPuntataIniziale => TotalePuntateIniziali == 0m
        ? 0d
        : (double)(ProfittoBanco / TotalePuntateIniziali);

    /// <summary>Margine del banco sul totale puntato, compresi split e raddoppi.</summary>
    public double MargineBancoOsservato => TotalePuntato == 0m
        ? 0d
        : (double)(ProfittoBanco / TotalePuntato);

    public double ValoreAttesoPerUnitaPuntata => TotalePuntato == 0m
        ? 0d
        : (double)(ProfittoGiocatore / TotalePuntato);

    public double MediaProfittoPerRound { get; }

    /// <summary>Varianza campionaria del profitto netto per round.</summary>
    public double VarianzaProfittoPerRound { get; }

    public double DeviazioneStandardProfittoPerRound { get; }

    public double ErroreStandardProfittoPerRound { get; }

    public IntervalloConfidenza IntervalloConfidenzaMedia { get; }

    public double TrueCountMedioAllaPuntata { get; }

    public int TrueCountMinimoAllaPuntata { get; }

    public int TrueCountMassimoAllaPuntata { get; }

    public int RoundConTrueCountPositivo { get; }

    public double PercentualeRoundConTrueCountPositivo => RoundGiocati == 0
        ? 0d
        : RoundConTrueCountPositivo / (double)RoundGiocati;
}
