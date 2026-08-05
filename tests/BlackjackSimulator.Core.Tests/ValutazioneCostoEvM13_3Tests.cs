using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;
using BlackjackSimulator.Training;

namespace BlackjackSimulator.Core.Tests;

public sealed class ValutazioneCostoEvM13_3Tests
{
    [Fact]
    public void DecisioneSenzaEv_EClassificataNonValutabile()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione([CreaDecisioneSenzaEv()])).Decisioni.Single();

        Assert.Equal(ClassificazioneCostoEvBlackjack.NonValutabile, decisione.ClassificazioneEv);
        Assert.Null(decisione.PerditaEvStimata);
    }

    [Fact]
    public void DecisioneMigliore_EClassificataOttimale()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand, 0.25, 0.25)])).Decisioni.Single();

        Assert.Equal(ClassificazioneCostoEvBlackjack.Ottimale, decisione.ClassificazioneEv);
        Assert.Equal(0d, decisione.PerditaEvPerUnitaPuntata.GetValueOrDefault(), 12);
    }

    [Fact]
    public void AzioneAlternativaAPariEv_RestaOttimaleAncheSeNonConformeAlRiferimento()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.25, 0.25)])).Decisioni.Single();

        Assert.False(decisione.SceltaConforme);
        Assert.Equal(ClassificazioneCostoEvBlackjack.Ottimale, decisione.ClassificazioneEv);
    }

    [Fact]
    public void PerditaSottoTolleranza_EQuasiEquivalente()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.246, 0.25)])).Decisioni.Single();

        Assert.Equal(ClassificazioneCostoEvBlackjack.QuasiEquivalente, decisione.ClassificazioneEv);
    }

    [Fact]
    public void PerditaSulLimiteDellaTolleranza_EQuasiEquivalente()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.245, 0.25)])).Decisioni.Single();

        Assert.Equal(ClassificazioneCostoEvBlackjack.QuasiEquivalente, decisione.ClassificazioneEv);
    }

    [Fact]
    public void PerditaOltreTolleranza_EErroreRilevante()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.244, 0.25)])).Decisioni.Single();

        Assert.Equal(ClassificazioneCostoEvBlackjack.ErroreRilevante, decisione.ClassificazioneEv);
    }

    [Fact]
    public void PerditaMonetaria_MoltiplicaEvUnitarioPerLaPuntata()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25, 10m)])).Decisioni.Single();

        Assert.Equal(1m, decisione.PerditaEvStimata);
    }

    [Fact]
    public void PerditaMonetaria_RispettaUnaPuntataDifferente()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25, 25m)], 25m)).Decisioni.Single();

        Assert.Equal(2.5m, decisione.PerditaEvStimata);
    }

    [Fact]
    public void RiepilogoEv_ContaSoloDecisioniEsatte()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
        [
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25),
            CreaDecisioneSenzaEv(numeroDecisione: 2)
        ]));

        RiepilogoValoreAttesoValutazioneBlackjack ev = Assert.IsType<RiepilogoValoreAttesoValutazioneBlackjack>(valutazione.ValoreAtteso);
        Assert.Equal(1, ev.DecisioniValutate);
        Assert.Equal(1, ev.DecisioniNonValutabili);
    }

    [Fact]
    public void RiepilogoEv_SommaLePerditeCumulative()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
        [
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25),
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.05, 0.25, numeroDecisione: 2)
        ]));

        Assert.Equal(3m, Assert.IsType<RiepilogoValoreAttesoValutazioneBlackjack>(valutazione.ValoreAtteso).PerditaEvCumulativa);
    }

    [Fact]
    public void RiepilogoEv_CalcolaLaCopertura()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
        [
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand, 0.25, 0.25),
            CreaDecisioneSenzaEv(numeroDecisione: 2)
        ]));

        Assert.Equal(50d, Assert.IsType<RiepilogoValoreAttesoValutazioneBlackjack>(valutazione.ValoreAtteso).CoperturaPercentuale);
    }

    [Fact]
    public void FallbackM10_NonRicevePenalizzazioneEv()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione([CreaDecisioneFallback()])).Decisioni.Single();

        Assert.Equal(OrigineSupportoEvBlackjack.StrategiaM10Fallback, decisione.OrigineEv);
        Assert.Equal(ClassificazioneCostoEvBlackjack.NonValutabile, decisione.ClassificazioneEv);
        Assert.Null(decisione.PerditaEvStimata);
    }

    [Fact]
    public void AssicurazioneSfavorevolePresa_CalcolaIlCostoEv()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [],
            assicurazione: CreaAssicurazioneEv(5m, evPerUnita: -0.1))).Decisioni.Single();

        Assert.Equal(0.5m, decisione.PerditaEvStimata);
        Assert.Equal(0.05d, decisione.PerditaEvPerUnitaPuntata.GetValueOrDefault(), 12);
    }

    [Fact]
    public void AssicurazioneFavorevoleRifiutata_CalcolaIlCostoEv()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [],
            assicurazione: CreaAssicurazioneEv(0m, evPerUnita: 0.2))).Decisioni.Single();

        Assert.Equal(1m, decisione.PerditaEvStimata);
    }

    [Fact]
    public void AssicurazioneFavorevoleParziale_CalcolaSoloLaQuotaMancante()
    {
        ValutazioneDecisioneBlackjack decisione = Valuta(CreaSessione(
            [],
            assicurazione: CreaAssicurazioneEv(2m, evPerUnita: 0.2))).Decisioni.Single();

        Assert.Equal(0.6m, decisione.PerditaEvStimata);
    }

    [Fact]
    public void Valutazione_UsaSchemaAssessmentV2()
    {
        Assert.Equal("blackjack-assessment-v2", Valuta(CreaSessione([])).VersioneSchema);
    }

    [Fact]
    public void Json_IncludeRiepilogoEPerditaEv()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
            [CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25)]));

        string json = EsportatoreValutazioneJsonBlackjack.Serializza(valutazione);

        Assert.Contains("\"valoreAtteso\"", json, StringComparison.Ordinal);
        Assert.Contains("\"perditaEvCumulativa\"", json, StringComparison.Ordinal);
        Assert.Contains("\"perditaEvStimata\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public void Csv_IncludeColonneEMetricheEv()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m13-3-{Guid.NewGuid():N}");
        try
        {
            string percorso = Path.Combine(cartella, "valutazione.csv");
            PercorsiEsportazioneCsvValutazioneBlackjack file = EsportatoreValutazioneCsvBlackjack.Scrivi(
                percorso,
                Valuta(CreaSessione([CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.15, 0.25)])));

            Assert.Contains("perdita_ev_stimata", File.ReadAllText(file.Decisioni), StringComparison.Ordinal);
            Assert.Contains("perdita_ev_cumulativa", File.ReadAllText(file.Riepilogo), StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(cartella))
            {
                Directory.Delete(cartella, recursive: true);
            }
        }
    }

    [Fact]
    public void Allenamento_OrdinaPrimaLaSituazioneConCostoEvMaggiore()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
        [
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.20, 0.25, numeroDecisione: 1, totale: 16),
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, -0.20, 0.20, numeroDecisione: 2, totale: 12)
        ]));

        Assert.Equal(4m, valutazione.SituazioniAllenamento[0].PerditaEvCumulativa);
        Assert.Equal(0.5m, valutazione.SituazioniAllenamento[1].PerditaEvCumulativa);
    }

    [Fact]
    public void ErroriRicorrenti_OrdinanoPrimaIlCostoEvMaggiore()
    {
        ValutazioneSessioneBlackjack valutazione = Valuta(CreaSessione(
        [
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand, 0.20, 0.25, numeroDecisione: 1, totale: 16),
            CreaDecisioneEv(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Hit, -0.20, 0.20, numeroDecisione: 2, totale: 12)
        ]));

        Assert.Equal(4m, valutazione.ErroriRicorrenti[0].PerditaEvCumulativa);
        Assert.Equal(0.5m, valutazione.ErroriRicorrenti[1].PerditaEvCumulativa);
    }

    private static ValutazioneSessioneBlackjack Valuta(TrascrizioneSessioneBlackjack sessione) =>
        new ValutatoreSessioneBlackjack().Valuta(sessione);

    private static TrascrizioneSessioneBlackjack CreaSessione(
        IReadOnlyList<TrascrizioneDecisioneBlackjack> decisioni,
        decimal puntata = 10m,
        TrascrizioneDecisioneAssicurazioneBlackjack? assicurazione = null)
    {
        var round = new TrascrizioneRoundBlackjack(
            1,
            false,
            312,
            306,
            100m,
            puntata,
            assicurazione?.ImportoScelto ?? 0m,
            assicurazione,
            decisioni,
            Array.Empty<TrascrizioneManoFinaleBlackjack>(),
            [Carta(Rango.Asso), Carta(Rango.Sei)],
            17,
            true,
            false,
            false,
            EsitoRoundBlackjack.Push,
            CausaEsitoRoundBlackjack.PunteggioPari,
            puntata,
            puntata,
            0m,
            100m);
        return new TrascrizioneSessioneBlackjack(
            "Test EV",
            12345,
            6,
            0.75,
            new TrascrizioneRegoleBlackjack(false, 1.5m, true, true, true, 4, true, true, true, 0.5m, 2m),
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.ValoreAttesoEsatto,
            100m,
            100m,
            1,
            false,
            [round]);
    }

    private static TrascrizioneDecisioneBlackjack CreaDecisioneEv(
        AzioneGiocatoreBlackjack scelta,
        AzioneGiocatoreBlackjack consigliata,
        double evScelta,
        double evMigliore,
        decimal puntata = 10m,
        int numeroDecisione = 1,
        int totale = 16)
    {
        var valori = new Dictionary<AzioneGiocatoreBlackjack, double>
        {
            [AzioneGiocatoreBlackjack.Hit] = scelta == AzioneGiocatoreBlackjack.Hit ? evScelta : evMigliore - 0.1,
            [AzioneGiocatoreBlackjack.Stand] = scelta == AzioneGiocatoreBlackjack.Stand ? evScelta : evMigliore - 0.1
        };
        valori[scelta] = evScelta;
        valori[consigliata] = evMigliore;
        var supporto = new SupportoEvDecisioneBlackjack(
            OrigineSupportoEvBlackjack.MotoreEsattoM12,
            consigliata,
            consigliata,
            valori,
            [consigliata],
            MotivoFallbackSupportoEvBlackjack.Nessuno,
            "EV esatto di test.",
            10);
        var suggerimento = new SuggerimentoDecisioneBlackjack(
            consigliata,
            consigliata,
            false,
            "Riferimento EV di test.",
            null,
            null,
            null,
            supporto);
        Carta[] carte = [Carta(Rango.Dieci), Carta(totale == 12 ? Rango.Due : Rango.Sei)];
        return new TrascrizioneDecisioneBlackjack(
            numeroDecisione,
            0,
            carte,
            totale,
            false,
            Carta(Rango.Dieci),
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            scelta,
            puntata,
            90m,
            300,
            [new TrascrizioneManoVisibileBlackjack(0, carte, totale, false, puntata, true, false)],
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.ValoreAttesoEsatto,
            false,
            false,
            suggerimento);
    }

    private static TrascrizioneDecisioneBlackjack CreaDecisioneSenzaEv(int numeroDecisione = 1)
    {
        var suggerimento = new SuggerimentoDecisioneBlackjack(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            false,
            "Riferimento M10.",
            null,
            null,
            null);
        Carta[] carte = [Carta(Rango.Dieci), Carta(Rango.Sei)];
        return new TrascrizioneDecisioneBlackjack(
            numeroDecisione,
            0,
            carte,
            16,
            false,
            Carta(Rango.Dieci),
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            AzioneGiocatoreBlackjack.Hit,
            10m,
            90m,
            300,
            [new TrascrizioneManoVisibileBlackjack(0, carte, 16, false, 10m, true, false)],
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.StrategiaBase,
            false,
            false,
            suggerimento);
    }

    private static TrascrizioneDecisioneBlackjack CreaDecisioneFallback()
    {
        var supporto = SupportoEvDecisioneBlackjack.ProviderAssente(AzioneGiocatoreBlackjack.Stand);
        var suggerimento = new SuggerimentoDecisioneBlackjack(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            false,
            supporto.Dettaglio,
            null,
            null,
            null,
            supporto);
        Carta[] carte = [Carta(Rango.Dieci), Carta(Rango.Sei)];
        return new TrascrizioneDecisioneBlackjack(
            1,
            0,
            carte,
            16,
            false,
            Carta(Rango.Dieci),
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            AzioneGiocatoreBlackjack.Hit,
            10m,
            90m,
            300,
            [new TrascrizioneManoVisibileBlackjack(0, carte, 16, false, 10m, true, false)],
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.ValoreAttesoEsatto,
            false,
            false,
            suggerimento);
    }

    private static TrascrizioneDecisioneAssicurazioneBlackjack CreaAssicurazioneEv(
        decimal importoScelto,
        double evPerUnita)
    {
        bool consigliata = evPerUnita > 0d;
        var supporto = new SupportoEvAssicurazioneBlackjack(
            OrigineSupportoEvBlackjack.MotoreEsattoM12,
            consigliata,
            false,
            0.34,
            evPerUnita,
            evPerUnita * 0.5,
            MotivoFallbackSupportoEvBlackjack.Nessuno,
            "EV assicurazione di test.");
        return new TrascrizioneDecisioneAssicurazioneBlackjack(
            5m,
            importoScelto,
            false,
            false,
            consigliata,
            consigliata ? 5m : 0m,
            supporto.Dettaglio,
            null,
            null,
            null,
            (importoScelto > 0m) == consigliata,
            supporto);
    }

    private static Carta Carta(Rango rango) => new(rango, Seme.Cuori);
}
