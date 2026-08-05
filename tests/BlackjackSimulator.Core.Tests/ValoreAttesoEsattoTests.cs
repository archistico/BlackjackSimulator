using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Player;

namespace BlackjackSimulator.Core.Tests;

public sealed class ValoreAttesoEsattoTests
{
    private readonly CalcolatoreValoreAttesoGiocatoreBlackjack _calcolatore = new();

    [Fact]
    public void Mano_RichiedeAlmenoDueCarte()
    {
        Assert.Throws<ArgumentException>(() => new ManoProbabilitaBlackjack(
            [CategoriaCartaBlackjack.Dieci]));
    }

    [Fact]
    public void Mano_RifiutaCategoriaNonRiconosciuta()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ManoProbabilitaBlackjack(
            [(CategoriaCartaBlackjack)99, CategoriaCartaBlackjack.Sei]));
    }

    [Fact]
    public void Mano_CalcolaCorrettamenteHardSoftENaturale()
    {
        var hard = Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei);
        var soft = Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette);
        var naturale = Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci);

        Assert.Equal(16, hard.TotaleMigliore);
        Assert.False(hard.IsSoft);
        Assert.Equal(18, soft.TotaleMigliore);
        Assert.True(soft.IsSoft);
        Assert.True(naturale.IsBlackjackNaturale);
    }

    [Fact]
    public void Mano_PuoEscludereIlBlackjackNaturale()
    {
        var mano = new ManoProbabilitaBlackjack(
            [CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci],
            idoneaAlBlackjackNaturale: false);

        Assert.Equal(21, mano.TotaleMigliore);
        Assert.False(mano.IsBlackjackNaturale);
    }

    [Fact]
    public void Richiesta_RifiutaManoGiaSballata()
    {
        Assert.Throws<ArgumentException>(() => RichiestaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei, CategoriaCartaBlackjack.Sei)));
    }

    [Theory]
    [InlineData(CategoriaCartaBlackjack.Asso)]
    [InlineData(CategoriaCartaBlackjack.Dieci)]
    public void Richiesta_ControAssoODieciRichiedePeekNegativo(
        CategoriaCartaBlackjack cartaScoperta)
    {
        ComposizioneSabotBlackjack composizione = ComposizioneDopoCarteNote(
            1,
            cartaScoperta,
            CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Sei);

        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            cartaScoperta,
            RegoleBancoBlackjack.StaSuSoft17()));
    }

    [Fact]
    public void Richiesta_RifiutaPeekSuCartaCheNonLoRichiede()
    {
        ComposizioneSabotBlackjack composizione = ComposizioneDopoCarteNote(
            1,
            CategoriaCartaBlackjack.Sei,
            CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Sei);

        Assert.Throws<ArgumentException>(() => new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Sei,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso));
    }

    [Fact]
    public void Richiesta_RifiutaPagamentoBlackjackNonPositivo()
    {
        ComposizioneSabotBlackjack composizione = ComposizioneDopoCarteNote(
            1,
            CategoriaCartaBlackjack.Sei,
            CategoriaCartaBlackjack.Asso,
            CategoriaCartaBlackjack.Dieci);

        Assert.Throws<ArgumentOutOfRangeException>(() => new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci),
            CategoriaCartaBlackjack.Sei,
            RegoleBancoBlackjack.StaSuSoft17(),
            moltiplicatoreVincitaBlackjack: 0));
    }

    [Fact]
    public void Calcolo_RifiutaPeekConEventoImpossibile()
    {
        var composizione = new ComposizioneSabotBlackjack(2, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        var richiesta = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Dieci,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        Assert.Throws<InvalidOperationException>(() => _calcolatore.Calcola(richiesta));
    }

    [Fact]
    public void Calcolo_RifiutaSabotChePuoEsaurirsiPrimaDellesitoDelBanco()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 0);
        var richiesta = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Due),
            CategoriaCartaBlackjack.Due,
            RegoleBancoBlackjack.StaSuSoft17());

        Assert.Throws<InvalidOperationException>(() => _calcolatore.Calcola(richiesta));
    }

    [Fact]
    public void Stand_ConfrontaCorrettamenteVittoriaPareggioESconfitta()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 1, 0, 0);

        RisultatoCalcoloValoreAttesoBlackjack vittoria = _calcolatore.Calcola(RichiestaRidotta(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Nove),
            CategoriaCartaBlackjack.Dieci));
        RisultatoCalcoloValoreAttesoBlackjack pareggio = _calcolatore.Calcola(RichiestaRidotta(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Otto),
            CategoriaCartaBlackjack.Dieci));
        RisultatoCalcoloValoreAttesoBlackjack sconfitta = _calcolatore.Calcola(RichiestaRidotta(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sette),
            CategoriaCartaBlackjack.Dieci));

        Assert.Equal(1d, vittoria.EvStand, precision: 12);
        Assert.Equal(0d, pareggio.EvStand, precision: 12);
        Assert.Equal(-1d, sconfitta.EvStand, precision: 12);
    }

    [Fact]
    public void ManoConVentuno_EsponeSoltantoStand()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Sette, CategoriaCartaBlackjack.Sette, CategoriaCartaBlackjack.Sette));

        Assert.Single(risultato.ValoriAttesi);
        Assert.True(risultato.Contiene(AzioneGiocatoreBlackjack.Stand));
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, risultato.AzioneMigliore);
    }

    [Fact]
    public void BlackjackNaturale_UsaPagamentoTreADueEdEsponeSoloStand()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 1);
        var richiesta = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci),
            CategoriaCartaBlackjack.Cinque,
            RegoleBancoBlackjack.StaSuSoft17());

        RisultatoCalcoloValoreAttesoBlackjack risultato = _calcolatore.Calcola(richiesta);

        Assert.Equal(1.5d, risultato.EvStand, precision: 12);
        Assert.Single(risultato.ValoriAttesi);
    }

    [Fact]
    public void BlackjackNaturale_RispettaPagamentoSeiACinque()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 1);
        var richiesta = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Dieci),
            CategoriaCartaBlackjack.Cinque,
            RegoleBancoBlackjack.StaSuSoft17(),
            moltiplicatoreVincitaBlackjack: 1.2m);

        Assert.Equal(1.2d, _calcolatore.Calcola(richiesta).EvStand, precision: 12);
    }

    [Fact]
    public void UnaSolaCartaResidua_RendeDisponibileSoloStand()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 0, 0, 0, 0, 0, 0, 1, 0, 0);

        RisultatoCalcoloValoreAttesoBlackjack risultato = _calcolatore.Calcola(RichiestaRidotta(
            composizione,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Otto),
            CategoriaCartaBlackjack.Dieci));

        Assert.Single(risultato.ValoriAttesi);
        Assert.Null(risultato.EvHit);
        Assert.Null(risultato.EvDoubleDown);
    }

    [Fact]
    public void RaddoppioDisabilitato_NonCompareTraLeAzioni()
    {
        RichiestaValoreAttesoGiocatoreBlackjack richiesta = RichiestaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei),
            raddoppioConsentito: false);

        Assert.Null(_calcolatore.Calcola(richiesta).EvDoubleDown);
    }

    [Fact]
    public void ManoConTreCarte_NonConsenteRaddoppioOResa()
    {
        RichiestaValoreAttesoGiocatoreBlackjack richiesta = RichiestaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Due, CategoriaCartaBlackjack.Tre, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        RisultatoCalcoloValoreAttesoBlackjack risultato = _calcolatore.Calcola(richiesta);

        Assert.Null(risultato.EvDoubleDown);
        Assert.Null(risultato.EvResa);
    }

    [Fact]
    public void Coppia_NonEsponeSplitInM12Punto2()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Dieci,
            Mano(CategoriaCartaBlackjack.Otto, CategoriaCartaBlackjack.Otto),
            resaConsentita: true);

        Assert.False(risultato.Contiene(AzioneGiocatoreBlackjack.Split));
    }

    [Fact]
    public void ResaTardiva_HaEvMenoMezzo()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Dieci,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        Assert.Equal(-0.5d, risultato.EvResa!.Value, precision: 12);
    }

    [Fact]
    public void PeekNegativo_CorreggeLaDistribuzioneDellaProssimaCartaVisibile()
    {
        var composizione = new ComposizioneSabotBlackjack(1, 0, 0, 0, 0, 0, 0, 1, 0, 1);
        var richiesta = new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            Mano(CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei),
            CategoriaCartaBlackjack.Dieci,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

        RisultatoCalcoloValoreAttesoBlackjack risultato = _calcolatore.Calcola(richiesta);

        Assert.Equal(-1d, risultato.EvStand, precision: 12);
        Assert.Equal(0d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(-1d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Hit, risultato.AzioneMigliore);
    }

    [Fact]
    public void UnMazzo_HardSediciControDieci_ConResa_SceglieResa()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Dieci,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        Assert.Equal(-0.5429518538245026d, risultato.EvStand, precision: 12);
        Assert.Equal(-0.5069292425788110d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(-1.0138584851576220d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(-0.5d, risultato.EvResa!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, risultato.AzioneMigliore);
    }

    [Fact]
    public void SeiMazzi_HardSediciControDieci_ConResa_SceglieResa()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            6,
            CategoriaCartaBlackjack.Dieci,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        Assert.Equal(-0.5409544390190252d, risultato.EvStand, precision: 12);
        Assert.Equal(-0.5346755624525634d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(-1.0693511249051268d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, risultato.AzioneMigliore);
    }

    [Fact]
    public void UnMazzo_UndiciControSei_SceglieDoubleDown()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei));

        Assert.Equal(-0.13899915887008374d, risultato.EvStand, precision: 12);
        Assert.Equal(0.38069585202326617d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(0.7613917040465323d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, risultato.AzioneMigliore);
    }

    [Fact]
    public void SeiMazzi_UndiciControSei_SceglieDoubleDown()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            6,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei));

        Assert.Equal(-0.15082601322232533d, risultato.EvStand, precision: 12);
        Assert.Equal(0.34133234789564976d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(0.6826646957912995d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, risultato.AzioneMigliore);
    }

    [Fact]
    public void UnMazzo_SoftDiciottoControNove_SceglieHit()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Nove,
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette));

        Assert.Equal(-0.1788318629669231d, risultato.EvStand, precision: 12);
        Assert.Equal(-0.08695751684413064d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(-0.25449664430021307d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Hit, risultato.AzioneMigliore);
    }

    [Fact]
    public void UnMazzo_SoftDiciottoControDue_SceglieStand()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Due,
            Mano(CategoriaCartaBlackjack.Asso, CategoriaCartaBlackjack.Sette));

        Assert.Equal(0.13580236718367195d, risultato.EvStand, precision: 12);
        Assert.Equal(0.06524795448455256d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(0.12757820787346824d, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, risultato.AzioneMigliore);
    }

    [Fact]
    public void ComposizioneFinita_PuoCambiareLaSceltaTabellareDiDodiciControSei()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Due));

        Assert.Equal(-0.16037864175353106d, risultato.EvStand, precision: 12);
        Assert.Equal(-0.1594358176589340d, risultato.EvHit!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Hit, risultato.AzioneMigliore);
    }

    [Fact]
    public void H17_PuoCambiareLaSceltaTraStandEResaSuDiciassetteControAsso()
    {
        ManoProbabilitaBlackjack mano = Mano(
            CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Sette);

        RisultatoCalcoloValoreAttesoBlackjack s17 = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Asso,
            mano,
            resaConsentita: true);
        RisultatoCalcoloValoreAttesoBlackjack h17 = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Asso,
            mano,
            h17: true,
            resaConsentita: true);

        Assert.Equal(-0.4670407356993756d, s17.EvStand, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, s17.AzioneMigliore);
        Assert.Equal(-0.5038857658281062d, h17.EvStand, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.Surrender, h17.AzioneMigliore);
    }

    [Fact]
    public void H17_ModificaLEvDiDiciottoControAsso()
    {
        ManoProbabilitaBlackjack mano = Mano(
            CategoriaCartaBlackjack.Dieci,
            CategoriaCartaBlackjack.Otto);

        RisultatoCalcoloValoreAttesoBlackjack s17 = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Asso,
            mano);
        RisultatoCalcoloValoreAttesoBlackjack h17 = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Asso,
            mano,
            h17: true);

        Assert.Equal(-0.0820202922856676d, s17.EvStand, precision: 12);
        Assert.Equal(-0.21114579239054065d, h17.EvStand, precision: 12);
    }

    [Theory]
    [InlineData(1, CategoriaCartaBlackjack.Nove, CategoriaCartaBlackjack.Quattro, CategoriaCartaBlackjack.Sei, 0.16463270824942222)]
    [InlineData(1, CategoriaCartaBlackjack.Due, CategoriaCartaBlackjack.Quattro, CategoriaCartaBlackjack.Cinque, 0.11350921341900194)]
    public void RiferimentiVersionati_DoubleDown(
        int mazzi,
        CategoriaCartaBlackjack cartaBanco,
        CategoriaCartaBlackjack prima,
        CategoriaCartaBlackjack seconda,
        double evAtteso)
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            mazzi,
            cartaBanco,
            Mano(prima, seconda));

        Assert.Equal(evAtteso, risultato.EvDoubleDown!.Value, precision: 12);
        Assert.Equal(AzioneGiocatoreBlackjack.DoubleDown, risultato.AzioneMigliore);
    }

    [Fact]
    public void Hit_UsaContinuazioneOttimaleEMemorizzazione()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Nove,
            Mano(CategoriaCartaBlackjack.Due, CategoriaCartaBlackjack.Tre));

        Assert.NotNull(risultato.EvHit);
        Assert.True(risultato.StatiContinuazioneMemorizzati > 0);
        Assert.True(risultato.DistribuzioniBancoCalcolate > 1);
        Assert.True(risultato.StatiBancoMemorizzatiTotali > 0);
    }

    [Fact]
    public void Calcolo_RipetutoConLoStessoInput_EIdentico()
    {
        RichiestaValoreAttesoGiocatoreBlackjack richiesta = RichiestaStandard(
            1,
            CategoriaCartaBlackjack.Dieci,
            Mano(CategoriaCartaBlackjack.Dieci, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        RisultatoCalcoloValoreAttesoBlackjack primo = _calcolatore.Calcola(richiesta);
        RisultatoCalcoloValoreAttesoBlackjack secondo = _calcolatore.Calcola(richiesta);

        Assert.Equal(primo.EvStand, secondo.EvStand, precision: 15);
        Assert.Equal(primo.EvHit, secondo.EvHit);
        Assert.Equal(primo.EvDoubleDown, secondo.EvDoubleDown);
        Assert.Equal(primo.AzioneMigliore, secondo.AzioneMigliore);
    }

    [Fact]
    public void Calcolo_NonMutaComposizioneOMano()
    {
        ComposizioneSabotBlackjack composizione = ComposizioneDopoCarteNote(
            1,
            CategoriaCartaBlackjack.Sei,
            CategoriaCartaBlackjack.Cinque,
            CategoriaCartaBlackjack.Sei);
        ManoProbabilitaBlackjack mano = Mano(
            CategoriaCartaBlackjack.Cinque,
            CategoriaCartaBlackjack.Sei);
        int cartePrima = composizione.TotaleCarte;
        CategoriaCartaBlackjack[] manoPrima = mano.Carte.ToArray();

        _calcolatore.Calcola(new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            mano,
            CategoriaCartaBlackjack.Sei,
            RegoleBancoBlackjack.StaSuSoft17()));

        Assert.Equal(cartePrima, composizione.TotaleCarte);
        Assert.Equal(manoPrima, mano.Carte.ToArray());
    }

    [Fact]
    public void ValoriAttesi_SonoFinitiECompatibiliConLEsposizioneMassima()
    {
        RisultatoCalcoloValoreAttesoBlackjack risultato = CalcolaStandard(
            1,
            CategoriaCartaBlackjack.Sei,
            Mano(CategoriaCartaBlackjack.Cinque, CategoriaCartaBlackjack.Sei),
            resaConsentita: true);

        Assert.All(
            risultato.ValoriAttesi.Values,
            valore =>
            {
                Assert.True(double.IsFinite(valore));
                Assert.InRange(valore, -2d, 2d);
            });
    }

    [Fact]
    public void Assicurazione_RichiedeAssoScoperto()
    {
        Assert.Throws<ArgumentException>(() => _calcolatore.CalcolaAssicurazione(
            ComposizioneSabotBlackjack.CreaStandard(1),
            CategoriaCartaBlackjack.Dieci));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-0.5)]
    [InlineData(double.PositiveInfinity)]
    public void Assicurazione_RifiutaFrazioneNonPositivaONonFinita(double frazione)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _calcolatore.CalcolaAssicurazione(
            ComposizioneSabotBlackjack.CreaStandard(1),
            CategoriaCartaBlackjack.Asso,
            frazionePuntataAssicurazione: frazione));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    [InlineData(double.NaN)]
    public void Assicurazione_RifiutaPagamentoNonPositivoONonFinito(double pagamento)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _calcolatore.CalcolaAssicurazione(
            ComposizioneSabotBlackjack.CreaStandard(1),
            CategoriaCartaBlackjack.Asso,
            moltiplicatoreVincitaAssicurazione: pagamento));
    }

    [Fact]
    public void Assicurazione_RispettaFrazioneEPagamentoConfigurati()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 1);

        RisultatoValoreAttesoAssicurazioneBlackjack risultato =
            _calcolatore.CalcolaAssicurazione(
                composizione,
                CategoriaCartaBlackjack.Asso,
                frazionePuntataAssicurazione: 0.25,
                moltiplicatoreVincitaAssicurazione: 3.0);

        Assert.Equal(0.5d, risultato.ProbabilitaBlackjackBanco, precision: 12);
        Assert.Equal(1d, risultato.ValoreAttesoPerUnitaAssicurazione, precision: 12);
        Assert.Equal(0.25d, risultato.ValoreAttesoPerUnitaPuntataPrincipale, precision: 12);
    }

    [Fact]
    public void Assicurazione_AlPuntoDiPareggio_HaEvZero()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 2, 0, 0, 0, 0, 0, 0, 0, 1);

        RisultatoValoreAttesoAssicurazioneBlackjack risultato =
            _calcolatore.CalcolaAssicurazione(
                composizione,
                CategoriaCartaBlackjack.Asso);

        Assert.Equal(1d / 3d, risultato.ProbabilitaBlackjackBanco, precision: 12);
        Assert.Equal(0d, risultato.ValoreAttesoPerUnitaAssicurazione, precision: 12);
        Assert.Equal(0d, risultato.ValoreAttesoPerUnitaPuntataPrincipale, precision: 12);
    }

    [Fact]
    public void Assicurazione_UnMazzoDopoAssoScoperto_ESfavorevole()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(1).Rimuovi(CategoriaCartaBlackjack.Asso);

        RisultatoValoreAttesoAssicurazioneBlackjack risultato =
            _calcolatore.CalcolaAssicurazione(
                composizione,
                CategoriaCartaBlackjack.Asso);

        Assert.Equal(16d / 51d, risultato.ProbabilitaBlackjackBanco, precision: 12);
        Assert.Equal(-1d / 17d, risultato.ValoreAttesoPerUnitaAssicurazione, precision: 12);
        Assert.Equal(-1d / 34d, risultato.ValoreAttesoPerUnitaPuntataPrincipale, precision: 12);
        Assert.False(risultato.IsFavorevole);
    }

    [Fact]
    public void Assicurazione_ComposizioneRiccaDiDieci_PuoDiventareFavorevole()
    {
        var composizione = new ComposizioneSabotBlackjack(0, 1, 0, 0, 0, 0, 0, 0, 0, 2);

        RisultatoValoreAttesoAssicurazioneBlackjack risultato =
            _calcolatore.CalcolaAssicurazione(
                composizione,
                CategoriaCartaBlackjack.Asso);

        Assert.Equal(2d / 3d, risultato.ProbabilitaBlackjackBanco, precision: 12);
        Assert.Equal(1d, risultato.ValoreAttesoPerUnitaAssicurazione, precision: 12);
        Assert.Equal(0.5d, risultato.ValoreAttesoPerUnitaPuntataPrincipale, precision: 12);
        Assert.True(risultato.IsFavorevole);
    }

    private RisultatoCalcoloValoreAttesoBlackjack CalcolaStandard(
        int mazzi,
        CategoriaCartaBlackjack cartaBanco,
        ManoProbabilitaBlackjack mano,
        bool h17 = false,
        bool resaConsentita = false) =>
        _calcolatore.Calcola(RichiestaStandard(
            mazzi,
            cartaBanco,
            mano,
            h17,
            raddoppioConsentito: true,
            resaConsentita: resaConsentita));

    private static RichiestaValoreAttesoGiocatoreBlackjack RichiestaStandard(
        int mazzi,
        CategoriaCartaBlackjack cartaBanco,
        ManoProbabilitaBlackjack mano,
        bool h17 = false,
        bool raddoppioConsentito = true,
        bool resaConsentita = false)
    {
        ComposizioneSabotBlackjack composizione = ComposizioneDopoCarteNote(
            mazzi,
            cartaBanco,
            mano.Carte.ToArray());
        CondizionamentoPeekBancoBlackjack condizionamento =
            cartaBanco is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno;

        return new RichiestaValoreAttesoGiocatoreBlackjack(
            composizione,
            mano,
            cartaBanco,
            h17
                ? RegoleBancoBlackjack.PescaSuSoft17Attivo()
                : RegoleBancoBlackjack.StaSuSoft17(),
            condizionamento,
            raddoppioConsentito: raddoppioConsentito,
            resaTardivaConsentita: resaConsentita);
    }

    private static RichiestaValoreAttesoGiocatoreBlackjack RichiestaRidotta(
        ComposizioneSabotBlackjack composizione,
        ManoProbabilitaBlackjack mano,
        CategoriaCartaBlackjack cartaBanco) =>
        new(
            composizione,
            mano,
            cartaBanco,
            RegoleBancoBlackjack.StaSuSoft17(),
            CondizionamentoPeekBancoBlackjack.BlackjackEscluso);

    private static ManoProbabilitaBlackjack Mano(params CategoriaCartaBlackjack[] carte) => new(carte);

    private static ComposizioneSabotBlackjack ComposizioneDopoCarteNote(
        int mazzi,
        CategoriaCartaBlackjack cartaBanco,
        params CategoriaCartaBlackjack[] carteGiocatore)
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(mazzi).Rimuovi(cartaBanco);

        foreach (CategoriaCartaBlackjack carta in carteGiocatore)
        {
            composizione = composizione.Rimuovi(carta);
        }

        return composizione;
    }
}
