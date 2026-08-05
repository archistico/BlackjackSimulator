using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class RoundBlackjackTests
{
    [Fact]
    public void Costruttore_DipendenzeNull_GeneranoErrore()
    {
        var sorgente = new SorgenteCarteFinta();
        var conto = new ContoGiocatoreBlackjack(100m);
        RegoleRoundBlackjack regole = RegoleRoundBlackjack.StandardS17();

        Assert.Throws<ArgumentNullException>(() => new RoundBlackjack(null!, conto, regole));
        Assert.Throws<ArgumentNullException>(() => new RoundBlackjack(sorgente, null!, regole));
        Assert.Throws<ArgumentNullException>(() => new RoundBlackjack(sorgente, conto, null!));
    }

    [Fact]
    public void Avvia_DistribuisceLeCarteNellOrdineCorrettoEImpegnaLaPuntata()
    {
        Carta primaGiocatore = CreaCarta(Rango.Otto, Seme.Cuori);
        Carta scopertaBanco = CreaCarta(Rango.Sei, Seme.Picche);
        Carta secondaGiocatore = CreaCarta(Rango.Nove, Seme.Quadri);
        Carta copertaBanco = CreaCarta(Rango.Dieci, Seme.Fiori);
        var sorgente = new SorgenteCarteFinta(
            primaGiocatore,
            scopertaBanco,
            secondaGiocatore,
            copertaBanco);
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(sorgente, conto);

        round.Avvia(10m);

        Assert.Equal(StatoRoundBlackjack.TurnoGiocatore, round.Stato);
        Assert.Equal(new[] { primaGiocatore, secondaGiocatore }, round.CarteGiocatore);
        Assert.Equal(new[] { scopertaBanco, copertaBanco }, round.CarteBanco);
        Assert.Same(scopertaBanco, Assert.Single(round.CarteBancoVisibili));
        Assert.Equal(90m, conto.Saldo);
        Assert.Equal(10m, conto.TotalePuntato);
        Assert.Equal(0, conto.RoundRegolati);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-10")]
    public void Avvia_PuntataNonPositiva_GeneraErroreSenzaModificareIlConto(string valore)
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(CreaSorgenteRoundBase(), conto);
        decimal puntata = decimal.Parse(valore, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<ArgumentOutOfRangeException>(() => round.Avvia(puntata));
        Assert.Equal(100m, conto.Saldo);
        Assert.Equal(StatoRoundBlackjack.NonAvviato, round.Stato);
    }

    [Fact]
    public void Avvia_PuntataSuperioreAlSaldo_GeneraErroreSenzaConsumareCarte()
    {
        var sorgente = CreaSorgenteRoundBase();
        var conto = new ContoGiocatoreBlackjack(5m);
        RoundBlackjack round = CreaRound(sorgente, conto);

        Assert.Throws<InvalidOperationException>(() => round.Avvia(10m));
        Assert.Equal(4, sorgente.CarteRimanenti);
        Assert.Equal(5m, conto.Saldo);
        Assert.Equal(StatoRoundBlackjack.NonAvviato, round.Stato);
    }

    [Fact]
    public void Avvia_MenoDiQuattroCarte_GeneraErroreSenzaAddebitareLaPuntata()
    {
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Sette));
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(sorgente, conto);

        Assert.Throws<InvalidOperationException>(() => round.Avvia(10m));
        Assert.Equal(100m, conto.Saldo);
        Assert.Equal(3, sorgente.CarteRimanenti);
    }


    [Fact]
    public void Avvia_RegolazioneEconomicaPotenzialmenteFuoriScala_GeneraErrorePrimaDiConsumareCarte()
    {
        var sorgente = CreaSorgenteRoundBase();
        var conto = new ContoGiocatoreBlackjack(decimal.MaxValue);
        RoundBlackjack round = CreaRound(sorgente, conto);

        Assert.Throws<OverflowException>(() => round.Avvia(1m));
        Assert.Equal(decimal.MaxValue, conto.Saldo);
        Assert.Equal(4, sorgente.CarteRimanenti);
        Assert.Equal(StatoRoundBlackjack.NonAvviato, round.Stato);
    }

    [Fact]
    public void Avvia_DueVolte_GeneraErrore()
    {
        RoundBlackjack round = CreaRound(CreaSorgenteRoundBase());
        round.Avvia(10m);

        Assert.Throws<InvalidOperationException>(() => round.Avvia(10m));
    }

    [Fact]
    public void Avvia_BlackjackGiocatore_TerminaSubitoConPagamentoTreADue()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Re),
                CreaCarta(Rango.Sette)),
            conto);

        round.Avvia(10m);

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.True(round.GiocatoreHaBlackjack);
        Assert.Equal(EsitoRoundBlackjack.VittoriaGiocatore, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.BlackjackGiocatore, risultato.Causa);
        Assert.Equal(25m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(15m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(-15m, risultato.VariazioneNettaBanco);
        Assert.Equal(115m, conto.Saldo);
    }

    [Fact]
    public void Avvia_BlackjackGiocatoreConPagamentoSeiACinque_UsaMoltiplicatoreConfigurato()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            moltiplicatoreVincitaBlackjack: 1.2m);
        var round = new RoundBlackjack(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Donna),
                CreaCarta(Rango.Sette)),
            conto,
            regole);

        round.Avvia(10m);

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(22m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(12m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(112m, conto.Saldo);
    }

    [Fact]
    public void Avvia_EntrambiBlackjack_ProducePush()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Re),
                CreaCarta(Rango.Donna)),
            conto);

        round.Avvia(10m);

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(EsitoRoundBlackjack.Push, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.EntrambiBlackjack, risultato.Causa);
        Assert.Equal(10m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(0m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(100m, conto.Saldo);
    }

    [Fact]
    public void Avvia_BlackjackBanco_ProducePerditaImmediata()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Sette),
                CreaCarta(Rango.Re)),
            conto);

        round.Avvia(10m);

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(EsitoRoundBlackjack.VittoriaBanco, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.BlackjackBanco, risultato.Causa);
        Assert.Equal(-10m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(10m, risultato.VariazioneNettaBanco);
        Assert.Equal(90m, conto.Saldo);
    }

    [Fact]
    public void Hit_AggiungeCartaERegistraAzione()
    {
        Carta cartaHit = CreaCarta(Rango.Tre);
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Cinque),
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Sette),
            cartaHit);
        RoundBlackjack round = CreaRound(sorgente);
        round.Avvia(10m);

        Carta pescata = round.Hit();

        Assert.Same(cartaHit, pescata);
        Assert.Equal(14, round.TotaleGiocatore);
        Assert.Equal(StatoRoundBlackjack.TurnoGiocatore, round.Stato);
        Assert.Equal(new[] { AzioneGiocatoreBlackjack.Hit }, round.AzioniGiocatore);
    }

    [Fact]
    public void Hit_GiocatoreSballa_TerminaSenzaFarGiocareIlBanco()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Cinque),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Re),
            CreaCarta(Rango.Asso));
        RoundBlackjack round = CreaRound(sorgente, conto);
        round.Avvia(10m);

        round.Hit();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.True(round.GiocatoreSballato);
        Assert.Equal(CausaEsitoRoundBlackjack.GiocatoreSballato, risultato.Causa);
        Assert.Equal(2, round.CarteBanco.Count);
        Assert.Equal(1, sorgente.CarteRimanenti);
        Assert.Equal(90m, conto.Saldo);
    }

    [Fact]
    public void Hit_ConVentuno_GeneraErroreSenzaConsumareCarte()
    {
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Due));
        RoundBlackjack round = CreaRound(sorgente);
        round.Avvia(10m);
        round.Hit();
        Assert.Equal(21, round.TotaleGiocatore);
        int rimanenti = sorgente.CarteRimanenti;

        Assert.Throws<InvalidOperationException>(() => round.Hit());
        Assert.Equal(rimanenti, sorgente.CarteRimanenti);
    }

    [Fact]
    public void Stand_PunteggioGiocatoreSuperiore_ProduceVittoriaOrdinaria()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Otto)),
            conto);
        round.Avvia(10m);

        round.Stand();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(EsitoRoundBlackjack.VittoriaGiocatore, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.PunteggioGiocatoreSuperiore, risultato.Causa);
        Assert.Equal(20m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(10m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(110m, conto.Saldo);
    }

    [Fact]
    public void Stand_BancoSballa_ProduceVittoriaGiocatore()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Sette),
                CreaCarta(Rango.Sei),
                CreaCarta(Rango.Re)),
            conto);
        round.Avvia(10m);

        round.Stand();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.True(round.BancoSballato);
        Assert.Equal(CausaEsitoRoundBlackjack.BancoSballato, risultato.Causa);
        Assert.Equal(110m, conto.Saldo);
    }

    [Fact]
    public void Stand_PunteggioBancoSuperiore_ProducePerdita()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Sette),
                CreaCarta(Rango.Nove)),
            conto);
        round.Avvia(10m);

        round.Stand();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(EsitoRoundBlackjack.VittoriaBanco, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.PunteggioBancoSuperiore, risultato.Causa);
        Assert.Equal(90m, conto.Saldo);
    }

    [Fact]
    public void Stand_PunteggioPari_RestituisceLaPuntata()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Sette),
                CreaCarta(Rango.Otto)),
            conto);
        round.Avvia(10m);

        round.Stand();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.Equal(EsitoRoundBlackjack.Push, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.PunteggioPari, risultato.Causa);
        Assert.Equal(100m, conto.Saldo);
    }

    [Fact]
    public void Stand_ConRegolaH17_FaPescareIlBancoSulSoft17()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Asso),
            CreaCarta(Rango.Otto),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Due));
        var round = new RoundBlackjack(sorgente, conto, RegoleRoundBlackjack.StandardH17());
        round.Avvia(10m);

        round.Stand();

        Assert.Equal(19, round.TotaleBanco);
        Assert.Equal(3, round.CarteBanco.Count);
        Assert.Equal(EsitoRoundBlackjack.VittoriaBanco, round.Risultato!.Esito);
    }

    [Fact]
    public void VentunoConTreCarte_RicevePagamentoOrdinarioENonBlackjack()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var sorgente = new SorgenteCarteFinta(
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Dieci),
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Sette),
            CreaCarta(Rango.Sette));
        RoundBlackjack round = CreaRound(sorgente, conto);
        round.Avvia(10m);
        round.Hit();

        round.Stand();

        RisultatoRoundBlackjack risultato = VerificaTerminato(round);
        Assert.False(round.GiocatoreHaBlackjack);
        Assert.Equal(21, round.TotaleGiocatore);
        Assert.Equal(10m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(110m, conto.Saldo);
    }

    [Fact]
    public void AzioniFuoriDalTurnoGiocatore_GeneranoErrore()
    {
        RoundBlackjack nonAvviato = CreaRound(CreaSorgenteRoundBase());
        Assert.Throws<InvalidOperationException>(() => nonAvviato.Hit());
        Assert.Throws<InvalidOperationException>(() => nonAvviato.Stand());

        RoundBlackjack terminato = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Asso),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Re),
                CreaCarta(Rango.Sette)));
        terminato.Avvia(10m);

        Assert.Throws<InvalidOperationException>(() => terminato.Hit());
        Assert.Throws<InvalidOperationException>(() => terminato.Stand());
    }

    [Fact]
    public void AzioniGiocatore_EUnaVistaSolaLettura()
    {
        RoundBlackjack round = CreaRound(CreaSorgenteRoundBase());
        round.Avvia(10m);
        var azioni = Assert.IsAssignableFrom<ICollection<AzioneGiocatoreBlackjack>>(round.AzioniGiocatore);

        Assert.True(azioni.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => azioni.Add(AzioneGiocatoreBlackjack.Hit));
    }

    [Fact]
    public void DueRoundSulloStessoConto_AccumulaPuntateERisultati()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack vittoria = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Nove),
                CreaCarta(Rango.Otto)),
            conto);
        vittoria.Avvia(10m);
        vittoria.Stand();

        RoundBlackjack perdita = CreaRound(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Sette),
                CreaCarta(Rango.Nove)),
            conto);
        perdita.Avvia(10m);
        perdita.Stand();

        Assert.Equal(100m, conto.Saldo);
        Assert.Equal(20m, conto.TotalePuntato);
        Assert.Equal(2, conto.RoundRegolati);
        Assert.Equal(0m, conto.VariazioneNetta);
    }

    [Fact]
    public void Avvia_JollyNelleCarteIniziali_GeneraErrorePrimaDiAddebitareLaPuntata()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var round = new RoundBlackjack(
            new SorgenteCarteFinta(
                CreaCarta(Rango.Dieci),
                CreaCarta(Rango.Sei),
                Carta.CreaJolly(),
                CreaCarta(Rango.Sette)),
            conto,
            RegoleRoundBlackjack.StandardS17());

        Assert.Throws<InvalidOperationException>(() => round.Avvia(10m));
        Assert.Equal(100m, conto.Saldo);
        Assert.Equal(StatoRoundBlackjack.NonAvviato, round.Stato);
    }

    private static RoundBlackjack CreaRound(
        SorgenteCarteFinta sorgente,
        ContoGiocatoreBlackjack? conto = null) =>
        new(
            sorgente,
            conto ?? new ContoGiocatoreBlackjack(100m),
            RegoleRoundBlackjack.StandardS17());

    private static SorgenteCarteFinta CreaSorgenteRoundBase() =>
        new(
            CreaCarta(Rango.Otto),
            CreaCarta(Rango.Sei),
            CreaCarta(Rango.Nove),
            CreaCarta(Rango.Dieci));

    private static RisultatoRoundBlackjack VerificaTerminato(RoundBlackjack round)
    {
        Assert.Equal(StatoRoundBlackjack.Terminato, round.Stato);
        Assert.True(round.CartaCopertaBancoRivelata);
        return Assert.IsType<RisultatoRoundBlackjack>(round.Risultato);
    }

    private static Carta CreaCarta(Rango rango, Seme seme = Seme.Cuori) => new(rango, seme);

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;

        public SorgenteCarteFinta(params Carta[] carte)
        {
            _carte = new Queue<Carta>(carte);
        }

        public int CarteRimanenti => _carte.Count;

        public Carta Pesca()
        {
            if (_carte.Count == 0)
            {
                throw new InvalidOperationException("La sorgente di test non contiene altre carte.");
            }

            return _carte.Dequeue();
        }
    }
}
