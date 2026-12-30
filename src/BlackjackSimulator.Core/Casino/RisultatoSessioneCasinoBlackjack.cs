using BlackjackSimulator.Core.Simulation;

namespace BlackjackSimulator.Core.Casino;

public sealed record RisultatoSessioneCasinoBlackjack
{
    internal RisultatoSessioneCasinoBlackjack(
        int seed,
        int numeroMazzi,
        int roundGiocati,
        int numeroMescolamenti,
        IEnumerable<RisultatoGiocatoreCasinoBlackjack> giocatori,
        double mediaProfittoCasinoPerRound,
        double varianzaProfittoCasinoPerRound,
        double deviazioneStandardProfittoCasinoPerRound,
        double erroreStandardProfittoCasinoPerRound,
        IntervalloConfidenza intervalloConfidenzaMedia,
        double trueCountMedioAllaPuntata,
        double? penetrazioneEffettivaMedia,
        int mescolamentiAnticipati,
        int rimescolamentiScarti,
        decimal totalePuntateIniziali)
    {
        RisultatoGiocatoreCasinoBlackjack[] elenco = giocatori.ToArray();
        if (elenco.Length == 0)
        {
            throw new ArgumentException("La sessione deve contenere almeno un giocatore.", nameof(giocatori));
        }

        Seed = seed;
        NumeroMazzi = numeroMazzi;
        RoundGiocati = roundGiocati;
        NumeroMescolamenti = numeroMescolamenti;
        Giocatori = Array.AsReadOnly(elenco);
        MediaProfittoCasinoPerRound = mediaProfittoCasinoPerRound;
        VarianzaProfittoCasinoPerRound = varianzaProfittoCasinoPerRound;
        DeviazioneStandardProfittoCasinoPerRound = deviazioneStandardProfittoCasinoPerRound;
        ErroreStandardProfittoCasinoPerRound = erroreStandardProfittoCasinoPerRound;
        IntervalloConfidenzaMedia = intervalloConfidenzaMedia;
        TrueCountMedioAllaPuntata = trueCountMedioAllaPuntata;
        PenetrazioneEffettivaMedia = penetrazioneEffettivaMedia;
        MescolamentiAnticipati = mescolamentiAnticipati;
        RimescolamentiScarti = rimescolamentiScarti;
        TotalePuntateIniziali = totalePuntateIniziali;
    }

    public int Seed { get; }
    public int NumeroMazzi { get; }
    public int RoundGiocati { get; }
    public int NumeroMescolamenti { get; }
    public int NumeroRimescolamenti => Math.Max(0, NumeroMescolamenti - 1);
    public IReadOnlyList<RisultatoGiocatoreCasinoBlackjack> Giocatori { get; }
    public double MediaProfittoCasinoPerRound { get; }
    public double VarianzaProfittoCasinoPerRound { get; }
    public double DeviazioneStandardProfittoCasinoPerRound { get; }
    public double ErroreStandardProfittoCasinoPerRound { get; }
    public IntervalloConfidenza IntervalloConfidenzaMedia { get; }
    public double TrueCountMedioAllaPuntata { get; }

    /// <summary>
    /// Quota media di sabot distribuita al momento dei rimescolamenti; <c>null</c> se non ce ne sono stati.
    /// Puo essere inferiore alla penetrazione configurata se mancano le carte per iniziare un round.
    /// </summary>
    public double? PenetrazioneEffettivaMedia { get; }

    /// <summary>Rimescolamenti imposti dalla mancanza di carte per un nuovo round, prima di raggiungere la carta di taglio.</summary>
    public int MescolamentiAnticipati { get; }

    /// <summary>Volte in cui il sabot e finito a meta round e si sono rimescolati gli scarti.</summary>
    public int RimescolamentiScarti { get; }

    /// <summary>Somma delle puntate principali di apertura, senza split, raddoppi e puntate aggiuntive.</summary>
    public decimal TotalePuntateIniziali { get; }

    /// <summary>Margine del solo gioco principale riferito alle puntate iniziali.</summary>
    public double MarginePrincipalePerPuntataIniziale => TotalePuntateIniziali == 0m
        ? 0d
        : (double)((PuntatoPrincipale - RestituitoPrincipale) / TotalePuntateIniziali);

    public decimal PuntatoPrincipale => Giocatori.Sum(giocatore => giocatore.PuntatoPrincipale);
    public decimal RestituitoPrincipale => Giocatori.Sum(giocatore => giocatore.RestituitoPrincipale);
    public decimal PuntatoAssicurazione => Giocatori.Sum(giocatore => giocatore.PuntatoAssicurazione);
    public decimal RestituitoAssicurazione => Giocatori.Sum(giocatore => giocatore.RestituitoAssicurazione);
    public decimal PuntatoPerfectPairs => Giocatori.Sum(giocatore => giocatore.PuntatoPerfectPairs);
    public decimal RestituitoPerfectPairs => Giocatori.Sum(giocatore => giocatore.RestituitoPerfectPairs);
    public decimal PuntatoVentunoPiuTre => Giocatori.Sum(giocatore => giocatore.PuntatoVentunoPiuTre);
    public decimal RestituitoVentunoPiuTre => Giocatori.Sum(giocatore => giocatore.RestituitoVentunoPiuTre);
    public decimal TotalePuntato => Giocatori.Sum(giocatore => giocatore.TotalePuntato);
    public decimal RestituzioneTotale => Giocatori.Sum(giocatore => giocatore.RestituzioneTotale);
    public decimal ProfittoCasino => TotalePuntato - RestituzioneTotale;
    public decimal ProfittoGiocatori => -ProfittoCasino;
    public double RtpComplessivo => TotalePuntato == 0m ? 0d : (double)(RestituzioneTotale / TotalePuntato);
    public double MargineCasinoComplessivo => TotalePuntato == 0m ? 0d : (double)(ProfittoCasino / TotalePuntato);

    public double Margine(CategoriaPuntataCasinoBlackjack categoria)
    {
        decimal puntato = categoria switch
        {
            CategoriaPuntataCasinoBlackjack.Principale => PuntatoPrincipale,
            CategoriaPuntataCasinoBlackjack.Assicurazione => PuntatoAssicurazione,
            CategoriaPuntataCasinoBlackjack.PerfectPairs => PuntatoPerfectPairs,
            CategoriaPuntataCasinoBlackjack.VentunoPiuTre => PuntatoVentunoPiuTre,
            _ => throw new ArgumentOutOfRangeException(nameof(categoria), categoria, "Categoria non riconosciuta.")
        };
        decimal restituito = categoria switch
        {
            CategoriaPuntataCasinoBlackjack.Principale => RestituitoPrincipale,
            CategoriaPuntataCasinoBlackjack.Assicurazione => RestituitoAssicurazione,
            CategoriaPuntataCasinoBlackjack.PerfectPairs => RestituitoPerfectPairs,
            CategoriaPuntataCasinoBlackjack.VentunoPiuTre => RestituitoVentunoPiuTre,
            _ => throw new ArgumentOutOfRangeException(nameof(categoria), categoria, "Categoria non riconosciuta.")
        };
        return puntato == 0m ? 0d : (double)((puntato - restituito) / puntato);
    }
}
