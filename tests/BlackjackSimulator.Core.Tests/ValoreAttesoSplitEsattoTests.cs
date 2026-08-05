namespace BlackjackSimulator.Core.Tests;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

public sealed class ValoreAttesoSplitEsattoTests
{
    private static readonly RegoleBancoBlackjack S17 = RegoleBancoBlackjack.StaSuSoft17();
    private static readonly RegoleBancoBlackjack H17 = RegoleBancoBlackjack.PescaSuSoft17Attivo();

    [Fact]
    public void Richiesta_RifiutaMenoDiTreCarteResidue()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 0, 0, 2);
        Assert.Throws<ArgumentException>(() => CreaRichiesta(composizione));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(9)]
    public void Richiesta_RifiutaLimiteManiFuoriContratto(int massimoMani)
    {
        ComposizioneSabotBlackjack composizione = ComposizioneSabotBlackjack.CreaStandard(1);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CreaRichiesta(composizione, massimoMani: massimoMani));
    }

    [Fact]
    public void Richiesta_ControAssoRichiedePeekNegativo()
    {
        ComposizioneSabotBlackjack composizione = ComposizioneSabotBlackjack.CreaStandard(1);
        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoSplitBlackjack(
            composizione,
            CategoriaCartaBlackjack.Otto,
            CategoriaCartaBlackjack.Asso,
            S17));
    }

    [Fact]
    public void Calcolo_E_RiproducibileENonModificaLaComposizione()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 1, 1, 1, 1, 1, 1, 1, 1, 4);
        var richiesta = CreaRichiesta(composizione);
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();

        double primo = calcolatore.Calcola(richiesta).ValoreAttesoSplit;
        double secondo = calcolatore.Calcola(richiesta).ValoreAttesoSplit;

        Assert.Equal(primo, secondo, 12);
        Assert.Equal(13, composizione.TotaleCarte);
        Assert.Equal(4, composizione.CarteValoreDieci);
    }

    [Fact]
    public void Risultato_E_Finito_E_UsaPiuDiUnaUnitaDiEsposizione()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 1, 1, 1, 1, 1, 1, 1, 1, 4);
        RisultatoCalcoloValoreAttesoSplitBlackjack risultato =
            new CalcolatoreValoreAttesoSplitBlackjack().Calcola(CreaRichiesta(composizione));

        Assert.True(double.IsFinite(risultato.ValoreAttesoSplit));
        Assert.InRange(risultato.ValoreAttesoSplit, -8.0, 8.0);
        Assert.True(risultato.StatiMemorizzati > 0);
        Assert.True(risultato.DistribuzioniBancoCalcolate > 0);
    }

    [Fact]
    public void Das_NonPuoPeggiorareLoSplit_PercheRestaFacoltativo()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 2, 2, 2, 2, 2, 2, 2, 2, 6);
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        double senza = calcolatore.Calcola(CreaRichiesta(
            composizione, doubleAfterSplit: false, massimoMani: 2)).ValoreAttesoSplit;
        double con = calcolatore.Calcola(CreaRichiesta(
            composizione, doubleAfterSplit: true, massimoMani: 2)).ValoreAttesoSplit;

        Assert.True(con + CalcolatoreValoreAttesoSplitBlackjack.Tolleranza >= senza);
    }

    [Fact]
    public void ResplitFacoltativo_NonPuoPeggiorareIlValore()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 2, 0, 4, 0, 8);
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        double dueMani = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Otto,
            massimoMani: 2)).ValoreAttesoSplit;
        double quattroMani = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Otto,
            massimoMani: 4)).ValoreAttesoSplit;

        Assert.True(quattroMani + CalcolatoreValoreAttesoSplitBlackjack.Tolleranza >= dueMani);
    }

    [Fact]
    public void ResplitAssi_DisabilitatoIgnoraIlLimiteSuperioreDiMani()
    {
        var composizione = new ComposizioneSabotBlackjack(4, 1, 1, 1, 1, 1, 1, 1, 1, 5);
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        double due = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Asso,
            massimoMani: 2,
            resplitAssi: false)).ValoreAttesoSplit;
        double quattro = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Asso,
            massimoMani: 4,
            resplitAssi: false)).ValoreAttesoSplit;

        Assert.Equal(due, quattro, 12);
    }

    [Fact]
    public void ResplitAssiFacoltativo_NonPuoPeggiorareIlValore()
    {
        var composizione = new ComposizioneSabotBlackjack(4, 1, 1, 1, 1, 1, 1, 1, 1, 5);
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        double senza = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Asso,
            massimoMani: 4,
            resplitAssi: false)).ValoreAttesoSplit;
        double con = calcolatore.Calcola(CreaRichiesta(
            composizione,
            categoria: CategoriaCartaBlackjack.Asso,
            massimoMani: 4,
            resplitAssi: true)).ValoreAttesoSplit;

        Assert.True(con + CalcolatoreValoreAttesoSplitBlackjack.Tolleranza >= senza);
    }

    [Fact]
    public void PeekNegativo_ProduceUnRisultatoNormalizzatoEFinitio()
    {
        var composizione = new ComposizioneSabotBlackjack(2, 1, 1, 1, 1, 1, 1, 2, 1, 6);
        var richiesta = new RichiestaValoreAttesoSplitBlackjack(
            composizione,
            CategoriaCartaBlackjack.Otto,
            CategoriaCartaBlackjack.Asso,
            S17,
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso,
            massimoMani: 2);

        RisultatoCalcoloValoreAttesoSplitBlackjack risultato =
            new CalcolatoreValoreAttesoSplitBlackjack().Calcola(richiesta);

        Assert.True(double.IsFinite(risultato.ValoreAttesoSplit));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SupportaS17EH17(bool pescaSoft17)
    {
        var composizione = new ComposizioneSabotBlackjack(2, 1, 1, 1, 1, 1, 1, 2, 1, 6);
        RegoleBancoBlackjack regole = pescaSoft17 ? H17 : S17;
        var richiesta = CreaRichiesta(composizione, regoleBanco: regole, massimoMani: 2);

        double valore = new CalcolatoreValoreAttesoSplitBlackjack()
            .Calcola(richiesta).ValoreAttesoSplit;

        Assert.True(double.IsFinite(valore));
    }

    [Theory]
    [InlineData(CategoriaCartaBlackjack.Asso)]
    [InlineData(CategoriaCartaBlackjack.Due)]
    [InlineData(CategoriaCartaBlackjack.Quattro)]
    [InlineData(CategoriaCartaBlackjack.Otto)]
    [InlineData(CategoriaCartaBlackjack.Dieci)]
    public void SupportaCategorieDiCoppiaDiverse(CategoriaCartaBlackjack categoria)
    {
        var composizione = new ComposizioneSabotBlackjack(2, 2, 2, 2, 2, 2, 2, 2, 2, 8);
        var richiesta = CreaRichiesta(composizione, categoria: categoria, massimoMani: 2);

        double valore = new CalcolatoreValoreAttesoSplitBlackjack()
            .Calcola(richiesta).ValoreAttesoSplit;

        Assert.True(double.IsFinite(valore));
    }

    [Fact]
    public void IlVentunoDopoSplitNonRicevePagamentoBlackjack()
    {
        // La coppia di Assi riceve una carta da dieci per ciascuna mano: entrambe valgono 21,
        // ma il payoff resta ordinario perché la mano deriva da Split.
        var composizione = new ComposizioneSabotBlackjack(
            assi: 0, due: 0, tre: 0, quattro: 0, cinque: 0,
            sei: 3, sette: 0, otto: 0, nove: 0, carteValoreDieci: 2);
        var richiesta = new RichiestaValoreAttesoSplitBlackjack(
            composizione,
            CategoriaCartaBlackjack.Asso,
            CategoriaCartaBlackjack.Sei,
            S17,
            massimoMani: 2,
            unaCartaDopoSplitAssi: true);

        double valore = new CalcolatoreValoreAttesoSplitBlackjack()
            .Calcola(richiesta).ValoreAttesoSplit;

        Assert.InRange(valore, -2.0, 2.0);
    }

    private static RichiestaValoreAttesoSplitBlackjack CreaRichiesta(
        ComposizioneSabotBlackjack composizione,
        CategoriaCartaBlackjack categoria = CategoriaCartaBlackjack.Otto,
        RegoleBancoBlackjack? regoleBanco = null,
        bool doubleAfterSplit = true,
        int massimoMani = 4,
        bool resplitAssi = false) => new(
            composizione,
            categoria,
            CategoriaCartaBlackjack.Sei,
            regoleBanco ?? S17,
            doubleAfterSplitConsentito: doubleAfterSplit,
            massimoMani: massimoMani,
            resplitAssiConsentito: resplitAssi,
            unaCartaDopoSplitAssi: true);
}
