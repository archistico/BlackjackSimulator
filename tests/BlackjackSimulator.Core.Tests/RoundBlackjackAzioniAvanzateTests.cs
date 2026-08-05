using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;

namespace BlackjackSimulator.Core.Tests;

public sealed class RoundBlackjackAzioniAvanzateTests
{
    [Fact]
    public void AzioniConsentite_ManoInizialeNonCoppia_IncludeHitStandDoubleEResa()
    {
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                C(Rango.Cinque), C(Rango.Dieci), C(Rango.Sei), C(Rango.Sette), C(Rango.Due)),
            regole: RegoleRoundBlackjack.DidatticheS17ConResa());

        round.Avvia(10m);

        Assert.Contains(AzioneGiocatoreBlackjack.Hit, round.AzioniConsentite);
        Assert.Contains(AzioneGiocatoreBlackjack.Stand, round.AzioniConsentite);
        Assert.Contains(AzioneGiocatoreBlackjack.DoubleDown, round.AzioniConsentite);
        Assert.Contains(AzioneGiocatoreBlackjack.Surrender, round.AzioniConsentite);
        Assert.DoesNotContain(AzioneGiocatoreBlackjack.Split, round.AzioniConsentite);
    }

    [Fact]
    public void AzioniConsentite_Coppia_IncludeSplit()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Otto), C(Rango.Sei), C(Rango.Otto), C(Rango.Dieci), C(Rango.Due), C(Rango.Tre)));
        round.Avvia(10m);

        Assert.Contains(AzioneGiocatoreBlackjack.Split, round.AzioniConsentite);
    }

    [Fact]
    public void DoubleDown_RaddoppiaPuntataPescaUnaCartaETerminaLaMano()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                C(Rango.Cinque),
                C(Rango.Sei),
                C(Rango.Sei),
                C(Rango.Dieci),
                C(Rango.Dieci),
                C(Rango.Dieci)),
            conto);
        round.Avvia(10m);

        Carta carta = round.DoubleDown();

        Assert.Equal(Rango.Dieci, carta.Rango);
        Assert.Equal(StatoRoundBlackjack.Terminato, round.Stato);
        ManoGiocatoreBlackjack mano = Assert.Single(round.ManiGiocatore);
        Assert.True(mano.Raddoppiata);
        Assert.Equal(20m, mano.Puntata);
        Assert.Equal(21, mano.TotaleMigliore);
        Assert.Equal(20m, round.Risultato!.VariazioneNettaGiocatore);
        Assert.Equal(120m, conto.Saldo);
        Assert.Equal(20m, conto.TotalePuntato);
    }

    [Fact]
    public void DoubleDown_SaldoInsufficiente_NonEOfferto()
    {
        var conto = new ContoGiocatoreBlackjack(10m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(C(Rango.Cinque), C(Rango.Sei), C(Rango.Sei), C(Rango.Dieci), C(Rango.Dieci)),
            conto);
        round.Avvia(10m);

        Assert.DoesNotContain(AzioneGiocatoreBlackjack.DoubleDown, round.AzioniConsentite);
        Assert.Throws<InvalidOperationException>(() => round.DoubleDown());
    }

    [Fact]
    public void DoubleDown_DopoHit_NonEConsentito()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Due), C(Rango.Sei), C(Rango.Tre), C(Rango.Dieci), C(Rango.Due), C(Rango.Dieci)));
        round.Avvia(10m);
        round.Hit();

        Assert.DoesNotContain(AzioneGiocatoreBlackjack.DoubleDown, round.AzioniConsentite);
        Assert.Throws<InvalidOperationException>(() => round.DoubleDown());
    }

    [Fact]
    public void Split_CreaDueManiERegolaUnRisultatoMisto()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                C(Rango.Otto),
                C(Rango.Dieci),
                C(Rango.Otto),
                C(Rango.Sette),
                C(Rango.Dieci),
                C(Rango.Nove)),
            conto);
        round.Avvia(10m);

        round.Split();
        Assert.Equal(2, round.ManiGiocatore.Count);
        Assert.Equal(20m, conto.TotalePuntato);
        Assert.Equal(0, round.IndiceManoAttiva);
        round.Stand();
        Assert.Equal(1, round.IndiceManoAttiva);
        round.Stand();

        RisultatoRoundBlackjack risultato = Assert.IsType<RisultatoRoundBlackjack>(round.Risultato);
        Assert.Equal(EsitoRoundBlackjack.Misto, risultato.Esito);
        Assert.Equal(CausaEsitoRoundBlackjack.RisultatiMultipli, risultato.Causa);
        Assert.Equal(20m, risultato.Puntata);
        Assert.Equal(30m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(10m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(110m, conto.Saldo);
    }

    [Fact]
    public void Split_VentunoConDueCarte_NonEBlackjackNaturale()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Re),
            C(Rango.Nove),
            C(Rango.Re),
            C(Rango.Sette),
            C(Rango.Asso),
            C(Rango.Due),
            C(Rango.Cinque)));
        round.Avvia(10m);
        round.Split();

        Assert.Equal(21, round.ManiGiocatore[0].TotaleMigliore);
        Assert.False(round.ManiGiocatore[0].IsBlackjackNaturale);
        round.Stand();
        round.Stand();

        Assert.NotEqual(
            CausaEsitoRoundBlackjack.BlackjackGiocatore,
            round.Risultato!.RisultatiMani[0].Causa);
    }

    [Fact]
    public void SplitAssi_UnaCartaPerMano_ProsegueAutomaticamenteConIlBanco()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Asso),
            C(Rango.Sei),
            C(Rango.Asso),
            C(Rango.Dieci),
            C(Rango.Re),
            C(Rango.Nove),
            C(Rango.Cinque)));
        round.Avvia(10m);

        round.Split();

        Assert.Equal(StatoRoundBlackjack.Terminato, round.Stato);
        Assert.Equal(2, round.ManiGiocatore.Count);
        Assert.All(round.ManiGiocatore, mano => Assert.Equal(2, mano.NumeroCarte));
        Assert.All(round.ManiGiocatore, mano => Assert.False(mano.IsBlackjackNaturale));
        Assert.Equal(new[] { AzioneGiocatoreBlackjack.Split }, round.AzioniGiocatore);
    }

    [Fact]
    public void Split_ConSaldoInsufficiente_NonEOfferto()
    {
        var conto = new ContoGiocatoreBlackjack(10m);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(C(Rango.Otto), C(Rango.Sei), C(Rango.Otto), C(Rango.Dieci), C(Rango.Due), C(Rango.Tre)),
            conto);
        round.Avvia(10m);

        Assert.DoesNotContain(AzioneGiocatoreBlackjack.Split, round.AzioniConsentite);
    }

    [Fact]
    public void Split_RaggiuntoNumeroMassimoMani_NonPermetteNuovoSplit()
    {
        var regole = new RegoleRoundBlackjack(
            RegoleBancoBlackjack.StaSuSoft17(),
            numeroMassimoManiDopoSplit: 2);
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                C(Rango.Otto), C(Rango.Sei), C(Rango.Otto), C(Rango.Dieci),
                C(Rango.Otto), C(Rango.Nove), C(Rango.Due), C(Rango.Tre)),
            regole: regole);
        round.Avvia(10m);
        round.Split();

        Assert.Equal(2, round.ManiGiocatore.Count);
        Assert.DoesNotContain(AzioneGiocatoreBlackjack.Split, round.AzioniConsentite);
    }

    [Fact]
    public void Surrender_RestituisceMetaPuntataESenzaGiocareIlBanco()
    {
        var conto = new ContoGiocatoreBlackjack(100m);
        var sorgente = new SorgenteCarteFinta(
            C(Rango.Dieci), C(Rango.Dieci), C(Rango.Sei), C(Rango.Sette), C(Rango.Asso));
        RoundBlackjack round = CreaRound(
            sorgente,
            conto,
            RegoleRoundBlackjack.DidatticheS17ConResa());
        round.Avvia(10m);

        round.Surrender();

        RisultatoRoundBlackjack risultato = Assert.IsType<RisultatoRoundBlackjack>(round.Risultato);
        Assert.Equal(CausaEsitoRoundBlackjack.ResaGiocatore, risultato.Causa);
        Assert.Equal(5m, risultato.RestituzioneAlGiocatore);
        Assert.Equal(-5m, risultato.VariazioneNettaGiocatore);
        Assert.Equal(95m, conto.Saldo);
        Assert.Equal(1, sorgente.CarteRimanenti);
    }

    [Fact]
    public void Surrender_DopoHit_NonEConsentito()
    {
        RoundBlackjack round = CreaRound(
            new SorgenteCarteFinta(
                C(Rango.Due), C(Rango.Dieci), C(Rango.Tre), C(Rango.Sette), C(Rango.Due)),
            regole: RegoleRoundBlackjack.DidatticheS17ConResa());
        round.Avvia(10m);
        round.Hit();

        Assert.DoesNotContain(AzioneGiocatoreBlackjack.Surrender, round.AzioniConsentite);
    }

    [Fact]
    public void Esegui_AzioneNonDefinita_GeneraErrore()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Cinque), C(Rango.Sei), C(Rango.Sei), C(Rango.Dieci), C(Rango.Due)));
        round.Avvia(10m);

        Assert.Throws<ArgumentOutOfRangeException>(() => round.Esegui((AzioneGiocatoreBlackjack)999));
    }

    [Fact]
    public void DecisioniGiocatore_RegistranoIndiceManoEAzione()
    {
        RoundBlackjack round = CreaRound(new SorgenteCarteFinta(
            C(Rango.Otto), C(Rango.Dieci), C(Rango.Otto), C(Rango.Sette), C(Rango.Dieci), C(Rango.Nove)));
        round.Avvia(10m);
        round.Split();
        round.Stand();
        round.Stand();

        Assert.Equal(
            new[]
            {
                new DecisioneGiocatoreBlackjack(0, AzioneGiocatoreBlackjack.Split),
                new DecisioneGiocatoreBlackjack(0, AzioneGiocatoreBlackjack.Stand),
                new DecisioneGiocatoreBlackjack(1, AzioneGiocatoreBlackjack.Stand)
            },
            round.DecisioniGiocatore);
    }

    private static RoundBlackjack CreaRound(
        SorgenteCarteFinta sorgente,
        ContoGiocatoreBlackjack? conto = null,
        RegoleRoundBlackjack? regole = null) =>
        new(
            sorgente,
            conto ?? new ContoGiocatoreBlackjack(100m),
            regole ?? RegoleRoundBlackjack.StandardS17());

    private static Carta C(Rango rango) => new(rango, Seme.Cuori);

    private sealed class SorgenteCarteFinta : ISorgenteCarte
    {
        private readonly Queue<Carta> _carte;

        public SorgenteCarteFinta(params Carta[] carte) => _carte = new Queue<Carta>(carte);

        public int CarteRimanenti => _carte.Count;

        public Carta Pesca() => _carte.Count > 0
            ? _carte.Dequeue()
            : throw new InvalidOperationException("Nessuna carta disponibile nella sorgente di test.");
    }
}
