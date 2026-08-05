using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Core.Counting;

namespace BlackjackSimulator.Core.Tests;

public sealed class RoundTavoloBlackjackTests
{
    [Fact]
    public void Avvia_DistribuisceDueGiocatoriControUnSoloBanco()
    {
        var sorgente = new SorgenteCarteFinta(
            C(Rango.Dieci, Seme.Cuori),
            C(Rango.Otto, Seme.Picche),
            C(Rango.Sei, Seme.Fiori),
            C(Rango.Sette, Seme.Quadri),
            C(Rango.Nove, Seme.Cuori),
            C(Rango.Dieci, Seme.Picche),
            C(Rango.Cinque, Seme.Quadri));
        RoundTavoloBlackjack tavolo = CreaTavolo(sorgente, dueGiocatori: true);

        tavolo.Avvia();

        Assert.Equal(StatoTavoloBlackjack.TurniGiocatori, tavolo.Stato);
        Assert.Equal(2, tavolo.Postazioni.Count);
        Assert.Equal(17, tavolo.Postazioni[0].Mani[0].TotaleMigliore);
        Assert.Equal(17, tavolo.Postazioni[1].Mani[0].TotaleMigliore);
        Assert.Equal(2, tavolo.CarteBanco.Count);
        Assert.Equal(Rango.Sei, tavolo.CartaScopertaBanco!.Rango);

        tavolo.Stand();
        tavolo.Stand();

        Assert.Equal(StatoTavoloBlackjack.Terminato, tavolo.Stato);
        Assert.Equal(21, tavolo.TotaleBanco);
        Assert.All(
            tavolo.Risultato!.RisultatiPostazioni,
            risultato => Assert.Equal(-10m, risultato.VariazioneNettaGiocatore));
    }

    [Fact]
    public void Conteggio_IncludeTutteLeCarteVisibiliMaNonLaCoperta()
    {
        var contatore = new ContatoreHiLo();
        var sorgente = new SorgenteCarteFinta(
            C(Rango.Due),
            C(Rango.Tre),
            C(Rango.Sei),
            C(Rango.Quattro),
            C(Rango.Cinque),
            C(Rango.Re),
            C(Rango.Dieci));
        RoundTavoloBlackjack tavolo = CreaTavolo(sorgente, dueGiocatori: true, osservatore: contatore);

        tavolo.Avvia();

        Assert.Equal(5, contatore.CarteVisibiliConteggiate);
        Assert.Equal(5, contatore.RunningCount);

        tavolo.Stand();
        tavolo.Stand();

        Assert.Equal(7, contatore.CarteVisibiliConteggiate);
        Assert.Equal(3, contatore.RunningCount);
    }

    [Fact]
    public void AssicurazioneConBlackjackBanco_CompensaLaPerditaPrincipale()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Dieci),
                C(Rango.Asso),
                C(Rango.Nove),
                C(Rango.Re)),
            [new PartecipanteTavoloBlackjack("A", conto, 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        Assert.True(tavolo.AssicurazioneDisponibile);
        tavolo.PuntaAssicurazione(0, 5m);
        tavolo.ChiudiOffertaAssicurazione();

        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato!.RisultatiPostazioni[0];
        Assert.Equal(15m, risultato.TotalePuntato);
        Assert.Equal(15m, risultato.RestituzioneTotale);
        Assert.Equal(0m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(100m, conto.Saldo);
    }

    [Fact]
    public void AssicurazionePersa_PushPrincipaleLasciaPerditaCinque()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Dieci),
                C(Rango.Asso),
                C(Rango.Sette),
                C(Rango.Sei)),
            [new PartecipanteTavoloBlackjack("A", new ContoGiocatoreBlackjack(100m), 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        tavolo.PuntaAssicurazione(0, 5m);
        tavolo.ChiudiOffertaAssicurazione();
        tavolo.Stand();

        Assert.Equal(-5m, tavolo.Risultato!.RisultatiPostazioni[0].VariazioneNettaGiocatore);
    }

    [Fact]
    public void PerfectPairsPerfetta_VieneRegolataSeparatamente()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Otto, Seme.Cuori),
                C(Rango.Sei, Seme.Picche),
                C(Rango.Otto, Seme.Cuori),
                C(Rango.Dieci, Seme.Quadri),
                C(Rango.Cinque, Seme.Fiori)),
            [new PartecipanteTavoloBlackjack(
                "A",
                new ContoGiocatoreBlackjack(100m),
                10m,
                new PuntateAggiuntiveBlackjack(perfectPairs: 2m))],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        tavolo.Stand();

        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato!.RisultatiPostazioni[0];
        Assert.Equal(2m, risultato.Puntato(CategoriaPuntataCasinoBlackjack.PerfectPairs));
        Assert.Equal(52m, risultato.Restituito(CategoriaPuntataCasinoBlackjack.PerfectPairs));
    }

    [Fact]
    public void VentunoPiuTreScalaColore_VienePagataQuarantaAUno()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Cinque, Seme.Cuori),
                C(Rango.Sette, Seme.Cuori),
                C(Rango.Sei, Seme.Cuori),
                C(Rango.Dieci, Seme.Picche),
                C(Rango.Cinque, Seme.Quadri)),
            [new PartecipanteTavoloBlackjack(
                "A",
                new ContoGiocatoreBlackjack(100m),
                10m,
                new PuntateAggiuntiveBlackjack(ventunoPiuTre: 1m))],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        tavolo.Hit();
        tavolo.Stand();

        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato!.RisultatiPostazioni[0];
        Assert.Equal(41m, risultato.Restituito(CategoriaPuntataCasinoBlackjack.VentunoPiuTre));
    }

    [Fact]
    public void Turni_ProcedonoPerPostazione()
    {
        RoundTavoloBlackjack tavolo = CreaTavolo(
            new SorgenteCarteFinta(
                C(Rango.Dieci), C(Rango.Nove), C(Rango.Sei),
                C(Rango.Sette), C(Rango.Otto), C(Rango.Dieci), C(Rango.Cinque)),
            dueGiocatori: true);

        tavolo.Avvia();
        Assert.Equal(0, tavolo.IndicePostazioneAttiva);
        tavolo.Stand();
        Assert.Equal(1, tavolo.IndicePostazioneAttiva);
        tavolo.Stand();
        Assert.Equal(StatoTavoloBlackjack.Terminato, tavolo.Stato);
    }

    [Fact]
    public void Assicurazione_NonPuoSuperareMetaPuntata()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(C(Rango.Dieci), C(Rango.Asso), C(Rango.Sette), C(Rango.Sei)),
            [new PartecipanteTavoloBlackjack("A", new ContoGiocatoreBlackjack(100m), 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());
        tavolo.Avvia();

        Assert.Equal(5m, tavolo.PuntataMassimaAssicurazione(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => tavolo.PuntaAssicurazione(0, 6m));
    }


    [Fact]
    public void DoubleDown_RaddoppiaLaPuntataERegolaLaMano()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Cinque),
                C(Rango.Sei),
                C(Rango.Sei),
                C(Rango.Dieci),
                C(Rango.Dieci),
                C(Rango.Quattro)),
            [new PartecipanteTavoloBlackjack("A", conto, 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        Carta ricevuta = tavolo.DoubleDown();

        Assert.Equal(Rango.Dieci, ricevuta.Rango);
        Assert.Equal(StatoTavoloBlackjack.Terminato, tavolo.Stato);
        Assert.True(tavolo.Postazioni[0].Mani[0].Raddoppiata);
        Assert.Equal(20m, tavolo.Risultato!.RisultatiPostazioni[0].RisultatoPrincipale.Puntata);
        Assert.Equal(20m, tavolo.Risultato.RisultatiPostazioni[0].VariazioneNettaGiocatore);
        Assert.Equal(120m, conto.Saldo);
    }

    [Fact]
    public void Split_CreaDueManiConPuntateSeparate()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Otto),
                C(Rango.Sei),
                C(Rango.Otto),
                C(Rango.Dieci),
                C(Rango.Dieci),
                C(Rango.Nove),
                C(Rango.Cinque)),
            [new PartecipanteTavoloBlackjack("A", new ContoGiocatoreBlackjack(100m), 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        tavolo.Split();
        tavolo.Stand();
        tavolo.Stand();

        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato!.RisultatiPostazioni[0];
        Assert.Equal(2, tavolo.Postazioni[0].Mani.Count);
        Assert.Equal(2, risultato.RisultatoPrincipale.RisultatiMani.Count);
        Assert.Equal(20m, risultato.RisultatoPrincipale.Puntata);
        Assert.Equal(-20m, risultato.VariazioneNettaGiocatore);
    }

    [Fact]
    public void Surrender_RestituisceMetaPuntataSenzaFarGiocareIlBanco()
    {
        var tavolo = new RoundTavoloBlackjack(
            new SorgenteCarteFinta(
                C(Rango.Dieci),
                C(Rango.Dieci),
                C(Rango.Sei),
                C(Rango.Sette)),
            [new PartecipanteTavoloBlackjack("A", new ContoGiocatoreBlackjack(100m), 10m)],
            RegoleCasinoBlackjack.DidatticheStandard());

        tavolo.Avvia();
        tavolo.Surrender();

        RisultatoPostazioneTavoloBlackjack risultato = tavolo.Risultato!.RisultatiPostazioni[0];
        Assert.Equal(5m, risultato.RestituzioneTotale);
        Assert.Equal(-5m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(17, tavolo.TotaleBanco);
    }

    [Fact]
    public void Costruttore_RifiutaNomiDuplicati()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        Assert.Throws<ArgumentException>(() => new RoundTavoloBlackjack(
            new SorgenteCarteFinta(),
            [
                new PartecipanteTavoloBlackjack("A", conto, 10m),
                new PartecipanteTavoloBlackjack("a", new ContoGiocatoreBlackjack(100m), 10m)
            ],
            RegoleCasinoBlackjack.DidatticheStandard()));
    }

    private static RoundTavoloBlackjack CreaTavolo(
        ISorgenteCarte sorgente,
        bool dueGiocatori = false,
        IOsservatoreCarteBlackjack? osservatore = null)
    {
        var partecipanti = new List<PartecipanteTavoloBlackjack>
        {
            new("A", new ContoGiocatoreBlackjack(200m), 10m)
        };
        if (dueGiocatori)
        {
            partecipanti.Add(new PartecipanteTavoloBlackjack("B", new ContoGiocatoreBlackjack(200m), 10m));
        }

        return new RoundTavoloBlackjack(
            sorgente,
            partecipanti,
            RegoleCasinoBlackjack.DidatticheStandard(),
            osservatore);
    }

    private static Carta C(Rango rango, Seme seme = Seme.Cuori) => new(rango, seme);

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;
        public SorgenteCarteFinta(params Carta[] carte) => _carte = new Queue<Carta>(carte);
        public int CarteRimanenti => _carte.Count;
        public Carta Pesca() => _carte.Dequeue();
    }
}
