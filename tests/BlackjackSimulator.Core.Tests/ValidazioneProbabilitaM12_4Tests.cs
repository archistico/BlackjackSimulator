namespace BlackjackSimulator.Core.Tests;

using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;
using BlackjackSimulator.Probability.Validation;

public sealed class ValidazioneProbabilitaM12_4Tests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Vincoli_RifiutanoBudgetNonPositivo(int limite)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new VincoliCalcoloProbabilitaBlackjack(limite));
    }

    [Fact]
    public void Vincoli_NessunLimite_EStabile()
    {
        VincoliCalcoloProbabilitaBlackjack vincoli =
            VincoliCalcoloProbabilitaBlackjack.NessunLimite;

        Assert.Null(vincoli.MassimoStatiMemorizzati);
        Assert.False(vincoli.CancellationToken.CanBeCanceled);
        Assert.Same(vincoli, VincoliCalcoloProbabilitaBlackjack.NessunLimite);
    }

    [Fact]
    public void Banco_RispettaCancellationTokenGiaAnnullato()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var vincoli = new VincoliCalcoloProbabilitaBlackjack(cancellationToken: source.Token);

        Assert.Throws<OperationCanceledException>(() =>
            new CalcolatoreDistribuzioneBancoBlackjack().Calcola(
                CatalogoRiferimentiM12_4Blackjack.Banco[0].Richiesta,
                vincoli));
    }

    [Fact]
    public void Giocatore_RispettaCancellationTokenGiaAnnullato()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var vincoli = new VincoliCalcoloProbabilitaBlackjack(cancellationToken: source.Token);

        Assert.Throws<OperationCanceledException>(() =>
            new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
                CatalogoRiferimentiM12_4Blackjack.Giocatore[0].Richiesta,
                vincoli));
    }

    [Fact]
    public void Split_RispettaCancellationTokenGiaAnnullato()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();
        var vincoli = new VincoliCalcoloProbabilitaBlackjack(cancellationToken: source.Token);

        Assert.Throws<OperationCanceledException>(() =>
            new CalcolatoreValoreAttesoSplitBlackjack().Calcola(
                CatalogoRiferimentiM12_4Blackjack.Split[0].Richiesta,
                vincoli));
    }

    [Fact]
    public void Banco_InterrompeIlCalcoloQuandoSuperaIlBudget()
    {
        BudgetCalcoloProbabilitaSuperatoException eccezione =
            Assert.Throws<BudgetCalcoloProbabilitaSuperatoException>(() =>
                new CalcolatoreDistribuzioneBancoBlackjack().Calcola(
                    CatalogoRiferimentiM12_4Blackjack.Banco[0].Richiesta,
                    new VincoliCalcoloProbabilitaBlackjack(1)));

        Assert.Equal(1, eccezione.Limite);
        Assert.Equal(1, eccezione.StatiGiaMemorizzati);
    }

    [Fact]
    public void Giocatore_InterrompeIlCalcoloQuandoSuperaIlBudget()
    {
        Assert.Throws<BudgetCalcoloProbabilitaSuperatoException>(() =>
            new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(
                CatalogoRiferimentiM12_4Blackjack.Giocatore[0].Richiesta,
                new VincoliCalcoloProbabilitaBlackjack(1)));
    }

    [Fact]
    public void Split_InterrompeIlCalcoloQuandoSuperaIlBudget()
    {
        Assert.Throws<BudgetCalcoloProbabilitaSuperatoException>(() =>
            new CalcolatoreValoreAttesoSplitBlackjack().Calcola(
                CatalogoRiferimentiM12_4Blackjack.Split[0].Richiesta,
                new VincoliCalcoloProbabilitaBlackjack(1)));
    }

    [Fact]
    public void OverloadSenzaVincoli_ConservaIlRisultatoDelBanco()
    {
        var calcolatore = new CalcolatoreDistribuzioneBancoBlackjack();
        RichiestaDistribuzioneBancoBlackjack richiesta =
            CatalogoRiferimentiM12_4Blackjack.Banco[0].Richiesta;

        RisultatoCalcoloDistribuzioneBancoBlackjack originale = calcolatore.Calcola(richiesta);
        RisultatoCalcoloDistribuzioneBancoBlackjack esplicito = calcolatore.Calcola(
            richiesta,
            VincoliCalcoloProbabilitaBlackjack.NessunLimite);

        Assert.Equal(originale.Distribuzione.Sballamento, esplicito.Distribuzione.Sballamento, 15);
        Assert.Equal(originale.StatiMemorizzati, esplicito.StatiMemorizzati);
    }

    [Fact]
    public void OverloadSenzaVincoli_ConservaIlRisultatoDelGiocatore()
    {
        var calcolatore = new CalcolatoreValoreAttesoGiocatoreBlackjack();
        RichiestaValoreAttesoGiocatoreBlackjack richiesta =
            CatalogoRiferimentiM12_4Blackjack.Giocatore[1].Richiesta;

        RisultatoCalcoloValoreAttesoBlackjack originale = calcolatore.Calcola(richiesta);
        RisultatoCalcoloValoreAttesoBlackjack esplicito = calcolatore.Calcola(
            richiesta,
            VincoliCalcoloProbabilitaBlackjack.NessunLimite);

        Assert.Equal(originale.ValoreAttesoMigliore, esplicito.ValoreAttesoMigliore, 15);
        Assert.Equal(originale.AzioneMigliore, esplicito.AzioneMigliore);
    }

    [Fact]
    public void OverloadSenzaVincoli_ConservaIlRisultatoDelloSplit()
    {
        var calcolatore = new CalcolatoreValoreAttesoSplitBlackjack();
        RichiestaValoreAttesoSplitBlackjack richiesta =
            CatalogoRiferimentiM12_4Blackjack.Split[0].Richiesta;

        double originale = calcolatore.Calcola(richiesta).ValoreAttesoSplit;
        double esplicito = calcolatore.Calcola(
            richiesta,
            VincoliCalcoloProbabilitaBlackjack.NessunLimite).ValoreAttesoSplit;

        Assert.Equal(originale, esplicito, 15);
    }

    [Fact]
    public void Catalogo_HaVersioneEIdentificativiUnivoci()
    {
        string[] identificativi = CatalogoRiferimentiM12_4Blackjack.Banco.Select(x => x.Id)
            .Concat(CatalogoRiferimentiM12_4Blackjack.Giocatore.Select(x => x.Id))
            .Concat(CatalogoRiferimentiM12_4Blackjack.Split.Select(x => x.Id))
            .ToArray();

        Assert.Equal("blackjack-probability-reference-v1", CatalogoRiferimentiM12_4Blackjack.VersioneSchema);
        Assert.Equal(identificativi.Length, identificativi.Distinct(StringComparer.Ordinal).Count());
        Assert.DoesNotContain(identificativi, string.IsNullOrWhiteSpace);
    }

    [Fact]
    public void Catalogo_ContieneRiferimentiPerBancoGiocatoreESplit()
    {
        Assert.Equal(2, CatalogoRiferimentiM12_4Blackjack.Banco.Count);
        Assert.Equal(6, CatalogoRiferimentiM12_4Blackjack.Giocatore.Count);
        Assert.Single(CatalogoRiferimentiM12_4Blackjack.Split);
    }

    [Fact]
    public void Validatore_SuperaTuttiIRiferimentiVersionati()
    {
        RapportoValidazioneNumericaBlackjack rapporto =
            new ValidatoreRiferimentiM12_4Blackjack().Valida();

        Assert.True(rapporto.TuttiSuperati);
        Assert.Equal(9, rapporto.Totale);
        Assert.Equal(rapporto.Totale, rapporto.Superati);
        Assert.InRange(rapporto.ErroreMassimo, 0.0, CatalogoRiferimentiM12_4Blackjack.Tolleranza);
    }

    [Fact]
    public void Validatore_RifiutaTolleranzeNonPositiveONonFinite()
    {
        var validatore = new ValidatoreRiferimentiM12_4Blackjack();

        Assert.Throws<ArgumentOutOfRangeException>(() => validatore.Valida(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => validatore.Valida(double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => validatore.Valida(double.PositiveInfinity));
    }

    [Fact]
    public void Catalogo_DocumentaLaDifferenzaCompositionDependentDiDodiciControSei()
    {
        ScenarioRiferimentoGiocatoreBlackjack scenario =
            Assert.Single(CatalogoRiferimentiM12_4Blackjack.Giocatore,
                x => x.Id == "player-1d-12v6-s17-composition");

        Assert.Equal(AzioneGiocatoreBlackjack.Hit, scenario.Atteso.AzioneMigliore);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, scenario.AzioneTabellareM10);
        Assert.False(scenario.ConcordanzaTabellareAttesa);
    }

    [Fact]
    public void RiferimentoSplitRidotto_CorrispondeAEnumerazioneIndipendente()
    {
        ScenarioRiferimentoSplitBlackjack scenario =
            CatalogoRiferimentiM12_4Blackjack.Split[0];

        double ottenuto = new CalcolatoreValoreAttesoSplitBlackjack()
            .Calcola(scenario.Richiesta)
            .ValoreAttesoSplit;

        Assert.Equal(1.6, ottenuto, 12);
    }

    [Theory]
    [InlineData(CategoriaCartaBlackjack.Asso, false)]
    [InlineData(CategoriaCartaBlackjack.Due, false)]
    [InlineData(CategoriaCartaBlackjack.Cinque, false)]
    [InlineData(CategoriaCartaBlackjack.Sei, true)]
    [InlineData(CategoriaCartaBlackjack.Nove, true)]
    [InlineData(CategoriaCartaBlackjack.Dieci, true)]
    public void DistribuzioniStandard_RestanoNormalizzateConS17EH17(
        CategoriaCartaBlackjack cartaScoperta,
        bool h17)
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(6).Rimuovi(cartaScoperta);
        CondizionamentoPeekBancoBlackjack peek =
            cartaScoperta is CategoriaCartaBlackjack.Asso or CategoriaCartaBlackjack.Dieci
                ? CondizionamentoPeekBancoBlackjack.BlackjackEscluso
                : CondizionamentoPeekBancoBlackjack.Nessuno;
        var richiesta = new RichiestaDistribuzioneBancoBlackjack(
            composizione,
            cartaScoperta,
            h17 ? RegoleBancoBlackjack.PescaSuSoft17Attivo() : RegoleBancoBlackjack.StaSuSoft17(),
            peek);

        RisultatoCalcoloDistribuzioneBancoBlackjack risultato =
            new CalcolatoreDistribuzioneBancoBlackjack().Calcola(
                richiesta,
                new VincoliCalcoloProbabilitaBlackjack(50_000));

        Assert.True(risultato.Normalizzato);
        Assert.True(risultato.Distribuzione.IsCompleta);
        Assert.Equal(1.0, risultato.Distribuzione.Totale, 12);
    }

    [Fact]
    public void ComposizioniRidotteDeterministiche_ConservanoLaMassaDiProbabilita()
    {
        var random = new Random(1204);
        var calcolatore = new CalcolatoreDistribuzioneBancoBlackjack();

        for (int scenario = 0; scenario < 40; scenario++)
        {
            int[] conteggi = new int[10];
            for (int carta = 0; carta < 8; carta++)
            {
                conteggi[random.Next(conteggi.Length)]++;
            }

            var composizione = new ComposizioneSabotBlackjack(
                conteggi[0], conteggi[1], conteggi[2], conteggi[3], conteggi[4],
                conteggi[5], conteggi[6], conteggi[7], conteggi[8], conteggi[9]);
            CategoriaCartaBlackjack upcard = (CategoriaCartaBlackjack)random.Next(2, 10);
            var richiesta = new RichiestaDistribuzioneBancoBlackjack(
                composizione,
                upcard,
                scenario % 2 == 0
                    ? RegoleBancoBlackjack.StaSuSoft17()
                    : RegoleBancoBlackjack.PescaSuSoft17Attivo());

            DistribuzioneEsitiBancoBlackjack distribuzione =
                calcolatore.Calcola(richiesta).Distribuzione;

            Assert.Equal(1.0, distribuzione.Totale, 12);
            Assert.All(
                Enum.GetValues<EsitoFinaleBancoBlackjack>(),
                esito => Assert.InRange(distribuzione[esito], 0.0, 1.0));
        }
    }
}
