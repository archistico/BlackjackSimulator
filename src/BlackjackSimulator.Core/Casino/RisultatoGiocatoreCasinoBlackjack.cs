namespace BlackjackSimulator.Core.Casino;

public sealed record RisultatoGiocatoreCasinoBlackjack
{
    internal RisultatoGiocatoreCasinoBlackjack(
        string nome,
        string strategiaGioco,
        string strategiaPuntata,
        string strategiaAssicurazione,
        int roundGiocati,
        int maniGiocate,
        int vittorie,
        int perdite,
        int push,
        int blackjack,
        int assicurazioniGiocate,
        int assicurazioniVinte,
        int perfectPairsVinte,
        int ventunoPiuTreVinte,
        decimal puntatoPrincipale,
        decimal restituitoPrincipale,
        decimal puntatoAssicurazione,
        decimal restituitoAssicurazione,
        decimal puntatoPerfectPairs,
        decimal restituitoPerfectPairs,
        decimal puntatoVentunoPiuTre,
        decimal restituitoVentunoPiuTre)
    {
        Nome = nome;
        StrategiaGioco = strategiaGioco;
        StrategiaPuntata = strategiaPuntata;
        StrategiaAssicurazione = strategiaAssicurazione;
        RoundGiocati = roundGiocati;
        ManiGiocate = maniGiocate;
        Vittorie = vittorie;
        Perdite = perdite;
        Push = push;
        Blackjack = blackjack;
        AssicurazioniGiocate = assicurazioniGiocate;
        AssicurazioniVinte = assicurazioniVinte;
        PerfectPairsVinte = perfectPairsVinte;
        VentunoPiuTreVinte = ventunoPiuTreVinte;
        PuntatoPrincipale = puntatoPrincipale;
        RestituitoPrincipale = restituitoPrincipale;
        PuntatoAssicurazione = puntatoAssicurazione;
        RestituitoAssicurazione = restituitoAssicurazione;
        PuntatoPerfectPairs = puntatoPerfectPairs;
        RestituitoPerfectPairs = restituitoPerfectPairs;
        PuntatoVentunoPiuTre = puntatoVentunoPiuTre;
        RestituitoVentunoPiuTre = restituitoVentunoPiuTre;
    }

    public string Nome { get; }
    public string StrategiaGioco { get; }
    public string StrategiaPuntata { get; }
    public string StrategiaAssicurazione { get; }
    public int RoundGiocati { get; }
    public int ManiGiocate { get; }
    public int Vittorie { get; }
    public int Perdite { get; }
    public int Push { get; }
    public int Blackjack { get; }
    public int AssicurazioniGiocate { get; }
    public int AssicurazioniVinte { get; }
    public int PerfectPairsVinte { get; }
    public int VentunoPiuTreVinte { get; }
    public decimal PuntatoPrincipale { get; }
    public decimal RestituitoPrincipale { get; }
    public decimal PuntatoAssicurazione { get; }
    public decimal RestituitoAssicurazione { get; }
    public decimal PuntatoPerfectPairs { get; }
    public decimal RestituitoPerfectPairs { get; }
    public decimal PuntatoVentunoPiuTre { get; }
    public decimal RestituitoVentunoPiuTre { get; }

    public decimal TotalePuntato => checked(
        PuntatoPrincipale + PuntatoAssicurazione + PuntatoPerfectPairs + PuntatoVentunoPiuTre);

    public decimal RestituzioneTotale => checked(
        RestituitoPrincipale + RestituitoAssicurazione + RestituitoPerfectPairs + RestituitoVentunoPiuTre);

    public decimal ProfittoGiocatore => RestituzioneTotale - TotalePuntato;

    public decimal ProfittoCasino => -ProfittoGiocatore;

    public double Rtp => TotalePuntato == 0m ? 0d : (double)(RestituzioneTotale / TotalePuntato);
}
