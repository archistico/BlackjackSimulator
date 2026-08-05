using BlackjackSimulator.Probability.Counting;

namespace BlackjackSimulator.Core.Tests;

public sealed class SizingRischioHiLoM15_3Tests
{
    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.NegativeInfinity)]
    public void Richiesta_RifiutaBankrollNonFinito(double bankroll)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(bankroll: bankroll));
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    public void Richiesta_RichiedeBankrollPositivo(double bankroll)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(bankroll: bankroll, soglia: -10d));
    }

    [Theory]
    [InlineData(100d)]
    [InlineData(101d)]
    public void Richiesta_RichiedeSogliaInferioreAlBankroll(double soglia)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(soglia: soglia));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Richiesta_RifiutaOrizzonteNonPositivo(int osservazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(osservazioni: osservazioni));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Richiesta_RifiutaNumeroSimulazioniNonPositivo(int simulazioni)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(simulazioni: simulazioni));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(-0.01d)]
    [InlineData(1.01d)]
    public void Richiesta_RifiutaVincoloDiRischioNonValido(double rischio)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(rischioMassimo: rischio));
    }

    [Fact]
    public void Richiesta_RifiutaListaMoltiplicatoriNulla()
    {
        Assert.Throws<ArgumentNullException>(() => new RichiestaSizingRischioHiLoBlackjack(
            100d, 0d, 10, 10, 1, 0.1d, null!));
    }

    [Fact]
    public void Richiesta_RifiutaListaMoltiplicatoriVuota()
    {
        Assert.Throws<ArgumentException>(() => CreaRichiesta(moltiplicatori: []));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-0.1d)]
    public void Richiesta_RifiutaMoltiplicatoriNonValidi(double moltiplicatore)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(moltiplicatori: [moltiplicatore]));
    }

    [Fact]
    public void Richiesta_RifiutaMoltiplicatoriDuplicati()
    {
        Assert.Throws<ArgumentException>(() => CreaRichiesta(moltiplicatori: [1d, 0.5d, 1d]));
    }

    [Fact]
    public void Richiesta_RifiutaCriterioSconosciuto()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CreaRichiesta(
            criterio: (CriterioVincoloRischioSizingHiLoBlackjack)999));
    }

    [Fact]
    public void Richiesta_OrdinaECopiaIMoltiplicatori()
    {
        var sorgente = new List<double> { 1d, 0d, 0.5d };
        RichiestaSizingRischioHiLoBlackjack richiesta = CreaRichiesta(moltiplicatori: sorgente);

        sorgente.Clear();
        Assert.Equal(new[] { 0d, 0.5d, 1d }, richiesta.MoltiplicatoriSpread);
        Assert.Equal(100d, richiesta.CapitaleARischio);
    }

    [Fact]
    public void Calcolatore_RifiutaSpreadIncoerenteAncheConMoltiplicatoreZero()
    {
        RisultatoVarianzaSpreadHiLoBlackjack incoerente = CreaSpread(0.1d, 1d) with
        {
            SecondoMomentoProfittoPerOsservazione = 99d
        };

        Assert.Throws<ArgumentException>(() => Calcola(
            incoerente, CreaRichiesta(moltiplicatori: [0d])));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(-1d)]
    public void ScalaSpread_RifiutaMoltiplicatoreNonValido(double moltiplicatore)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CalcolatoreSizingRischioHiLoBlackjack.ScalaSpread(
            CreaSpread(0.1d, 4d), moltiplicatore));
    }

    [Fact]
    public void ScalaSpread_RifiutaOverflowDeiMomenti()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CalcolatoreSizingRischioHiLoBlackjack.ScalaSpread(
            CreaSpread(1d, 1d), double.MaxValue));
    }

    [Fact]
    public void ScalaSpread_PropagaCorrettamentePrimiDueMomenti()
    {
        RisultatoVarianzaSpreadHiLoBlackjack scalato = CalcolatoreSizingRischioHiLoBlackjack.ScalaSpread(
            CreaSpread(0.2d, 4d, unitaMedie: 3d), 2.5d);

        Assert.Equal(7.5d, scalato.UnitaMedie, 12);
        Assert.Equal(0.5d, scalato.ProfittoAttesoPerOsservazione, 12);
        Assert.Equal(25d, scalato.VarianzaProfittoPerOsservazione, 12);
        Assert.Equal(5d, scalato.DeviazioneStandardProfittoPerOsservazione, 12);
        Assert.Equal((4d + 0.04d) * 6.25d, scalato.SecondoMomentoProfittoPerOsservazione, 12);
    }

    [Fact]
    public void ScalaSpread_ZeroProduceEsposizioneERendimentoNulli()
    {
        RisultatoVarianzaSpreadHiLoBlackjack scalato = CalcolatoreSizingRischioHiLoBlackjack.ScalaSpread(
            CreaSpread(0.2d, 4d), 0d);

        Assert.Equal(0d, scalato.UnitaMedie);
        Assert.Equal(0d, scalato.ProfittoAttesoPerOsservazione);
        Assert.Equal(0d, scalato.VarianzaProfittoPerOsservazione);
        Assert.Equal(0d, scalato.DeviazioneStandardProfittoPerOsservazione);
        Assert.True(double.IsPositiveInfinity(scalato.RapportoDeviazioneSuProfittoAtteso));
    }

    [Fact]
    public void KellyBrowniano_UsaMediaCapitaleEVarianza()
    {
        double? risultato = CalcolatoreSizingRischioHiLoBlackjack.CalcolaMoltiplicatoreKellyBrowniano(
            CreaSpread(0.1d, 2d), 100d);

        Assert.Equal(5d, risultato!.Value, 12);
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-0.1d)]
    public void KellyBrowniano_NonDisponibileConVantaggioNonPositivo(double media)
    {
        Assert.Null(CalcolatoreSizingRischioHiLoBlackjack.CalcolaMoltiplicatoreKellyBrowniano(
            CreaSpread(media, 2d), 100d));
    }

    [Fact]
    public void KellyBrowniano_NonDisponibileConVarianzaNulla()
    {
        Assert.Null(CalcolatoreSizingRischioHiLoBlackjack.CalcolaMoltiplicatoreKellyBrowniano(
            CreaSpread(0.1d, 0d), 100d));
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(0d)]
    [InlineData(-1d)]
    public void KellyBrowniano_RifiutaCapitaleARischioNonPositivo(double capitale)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            CalcolatoreSizingRischioHiLoBlackjack.CalcolaMoltiplicatoreKellyBrowniano(
                CreaSpread(0.1d, 1d), capitale));
    }

    [Fact]
    public void PercorsoDeterministicoPositivo_SelezionaIlMoltiplicatoreConProfittoMaggiore()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(0.5d, 0d),
            CreaRichiesta(moltiplicatori: [0d, 1d, 2d], rischioMassimo: 0d));

        Assert.Equal(2d, risultato.CandidatoSelezionato!.MoltiplicatoreSpread);
        Assert.All(risultato.Candidati, candidato => Assert.True(candidato.RispettaVincolo));
    }

    [Fact]
    public void PercorsoDeterministicoNegativo_EscludeIlSizingCheRaggiungeLaBarriera()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(-1d, 0d),
            CreaRichiesta(
                bankroll: 10d,
                osservazioni: 10,
                moltiplicatori: [0.5d, 1d],
                rischioMassimo: 0.1d,
                criterio: CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloNominale));

        Assert.Equal(0.5d, risultato.CandidatoSelezionato!.MoltiplicatoreSpread);
        Assert.Equal(0d, risultato.Trova(0.5d).MetricaRischioUsata);
        Assert.Equal(1d, risultato.Trova(1d).MetricaRischioUsata);
    }

    [Fact]
    public void MoltiplicatoreZero_NonPuoAndareInRovinaConBankrollSopraLaBarriera()
    {
        RisultatoCandidatoSizingRischioHiLoBlackjack zero = Calcola(
            CreaSpread(0.1d, 2d), CreaRichiesta(moltiplicatori: [0d])).Candidati.Single();

        Assert.Equal(0d, zero.AnalisiRischio.ProbabilitaRovinaMonteCarlo);
        Assert.Equal(0d, zero.AnalisiRischio.ProbabilitaRovinaBrownianaOrizzonte);
        Assert.Equal(0d, zero.AnalisiRischio.ProbabilitaRovinaBrownianaAsintotica);
    }

    [Fact]
    public void NessunCandidatoAmmissibile_ProduceSelezioneNulla()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(-1d, 0d),
            CreaRichiesta(
                bankroll: 10d,
                osservazioni: 10,
                moltiplicatori: [1d, 2d],
                rischioMassimo: 0d,
                criterio: CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloNominale));

        Assert.Null(risultato.CandidatoSelezionato);
        Assert.Contains("Nessun", risultato.MotivazioneSelezione, StringComparison.Ordinal);
    }

    [Fact]
    public void VantaggioNegativo_SelezionaZeroQuandoDisponibile()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(-0.1d, 1d), CreaRichiesta(moltiplicatori: [0d, 0.5d, 1d], rischioMassimo: 1d));

        Assert.Equal(0d, risultato.CandidatoSelezionato!.MoltiplicatoreSpread);
    }

    [Theory]
    [InlineData(CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloNominale)]
    [InlineData(CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloLimiteSuperiore95)]
    [InlineData(CriterioVincoloRischioSizingHiLoBlackjack.BrownianoOrizzonte)]
    public void Criterio_UsaLaMetricaDichiarata(CriterioVincoloRischioSizingHiLoBlackjack criterio)
    {
        RisultatoCandidatoSizingRischioHiLoBlackjack candidato = Calcola(
            CreaSpread(0d, 1d),
            CreaRichiesta(
                bankroll: 3d,
                osservazioni: 20,
                simulazioni: 500,
                moltiplicatori: [1d],
                criterio: criterio)).Candidati.Single();

        double atteso = criterio switch
        {
            CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloNominale =>
                candidato.AnalisiRischio.ProbabilitaRovinaMonteCarlo,
            CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloLimiteSuperiore95 =>
                candidato.AnalisiRischio.Intervallo95ProbabilitaRovinaSuperiore,
            _ => candidato.AnalisiRischio.ProbabilitaRovinaBrownianaOrizzonte
        };
        Assert.Equal(atteso, candidato.MetricaRischioUsata, 12);
    }

    [Fact]
    public void StessoSeed_ProduceLoStessoRisultato()
    {
        RichiestaSizingRischioHiLoBlackjack richiesta = CreaRichiesta(
            bankroll: 10d, osservazioni: 50, simulazioni: 500, moltiplicatori: [0.5d, 1d, 1.5d]);
        RisultatoSizingRischioHiLoBlackjack primo = Calcola(CreaSpread(0.02d, 1d), richiesta);
        RisultatoSizingRischioHiLoBlackjack secondo = Calcola(CreaSpread(0.02d, 1d), richiesta);

        Assert.Equal(primo.Candidati.ToArray(), secondo.Candidati.ToArray());
        Assert.Equal(primo.CandidatoSelezionato, secondo.CandidatoSelezionato);
    }

    [Fact]
    public void Risultato_EImmutabileRispettoAllaListaSorgente()
    {
        var moltiplicatori = new List<double> { 0d, 1d };
        RichiestaSizingRischioHiLoBlackjack richiesta = CreaRichiesta(moltiplicatori: moltiplicatori);
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(CreaSpread(0.01d, 1d), richiesta);

        moltiplicatori.Clear();
        Assert.Equal(2, risultato.Candidati.Count);
        Assert.Equal(1d, risultato.Trova(1d).MoltiplicatoreSpread);
    }

    [Fact]
    public void Risultato_EsponeKellyInteroMezzoEQuarto()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(0.1d, 2d), CreaRichiesta(bankroll: 100d, soglia: 20d, moltiplicatori: [1d]));

        Assert.Equal(4d, risultato.MoltiplicatoreKellyBrowniano!.Value, 12);
        Assert.Equal(2d, risultato.MezzoKellyBrowniano!.Value, 12);
        Assert.Equal(1d, risultato.QuartoKellyBrowniano!.Value, 12);
    }

    [Fact]
    public void Risultato_DichiaraSchemaIpotesiELimiti()
    {
        RisultatoSizingRischioHiLoBlackjack risultato = Calcola(
            CreaSpread(0.01d, 1d), CreaRichiesta(moltiplicatori: [1d]));

        Assert.Equal("blackjack-hilo-risk-constrained-sizing-v1", RisultatoSizingRischioHiLoBlackjack.VersioneSchema);
        Assert.Contains("griglia discreta", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Kelly", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("non e una raccomandazione", risultato.Ipotesi, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Calcolatore_RispettaLaCancellazione()
    {
        using var sorgente = new CancellationTokenSource();
        sorgente.Cancel();

        Assert.Throws<OperationCanceledException>(() => Calcola(
            CreaSpread(0.01d, 1d),
            CreaRichiesta(osservazioni: 100, simulazioni: 100, moltiplicatori: [1d]),
            sorgente.Token));
    }

    [Fact]
    public void EsposizioneMediaSuBankroll_UsaUnitaScalateEBankrollIniziale()
    {
        RisultatoCandidatoSizingRischioHiLoBlackjack candidato = Calcola(
            CreaSpread(0.01d, 1d, unitaMedie: 2d),
            CreaRichiesta(bankroll: 100d, moltiplicatori: [1.5d])).Candidati.Single();

        Assert.Equal(3d, candidato.EsposizioneMediaPerOsservazione, 12);
        Assert.Equal(0.03d, candidato.EsposizioneMediaSuBankroll, 12);
    }

    private static RisultatoSizingRischioHiLoBlackjack Calcola(
        RisultatoVarianzaSpreadHiLoBlackjack spread,
        RichiestaSizingRischioHiLoBlackjack richiesta,
        CancellationToken cancellationToken = default) =>
        new CalcolatoreSizingRischioHiLoBlackjack().Calcola(spread, richiesta, cancellationToken);

    private static RichiestaSizingRischioHiLoBlackjack CreaRichiesta(
        double bankroll = 100d,
        double soglia = 0d,
        int osservazioni = 20,
        int simulazioni = 100,
        int seed = 42,
        double rischioMassimo = 0.05d,
        IReadOnlyList<double>? moltiplicatori = null,
        CriterioVincoloRischioSizingHiLoBlackjack criterio =
            CriterioVincoloRischioSizingHiLoBlackjack.MonteCarloLimiteSuperiore95) =>
        new(
            bankroll,
            soglia,
            osservazioni,
            simulazioni,
            seed,
            rischioMassimo,
            moltiplicatori ?? [0.5d, 1d],
            criterio);

    private static RisultatoVarianzaSpreadHiLoBlackjack CreaSpread(
        double media,
        double varianza,
        double unitaMedie = 1d)
    {
        double deviazione = Math.Sqrt(varianza);
        return new RisultatoVarianzaSpreadHiLoBlackjack(
            "Spread sintetico",
            unitaMedie,
            unitaMedie * unitaMedie,
            media,
            varianza + (media * media),
            varianza,
            deviazione,
            unitaMedie == 0d ? 0d : varianza / unitaMedie,
            unitaMedie == 0d ? 0d : deviazione / unitaMedie,
            media == 0d ? double.PositiveInfinity : deviazione / Math.Abs(media));
    }
}
