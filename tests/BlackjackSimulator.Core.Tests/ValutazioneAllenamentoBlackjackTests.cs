using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Play;
using BlackjackSimulator.Training;

namespace BlackjackSimulator.Core.Tests;

public sealed class ValutazioneAllenamentoBlackjackTests
{
    [Fact]
    public void NessunaDecisione_ProduceLivelloNessunaDecisione()
    {
        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([]));

        Assert.Equal(0, risultato.DecisioniTotali);
        Assert.Equal(0d, risultato.IndiceAutonomia);
        Assert.Equal(LivelloValutazioneBlackjack.NessunaDecisione, risultato.Livello);
    }

    [Fact]
    public void DecisioneCorrettaAutonoma_ValeCentoPunti()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(100d, risultato.IndiceAutonomia);
        Assert.Equal(100d, risultato.AderenzaComplessivaPercentuale);
        Assert.Equal(100d, risultato.AderenzaAutonomaPercentuale.GetValueOrDefault());
        Assert.Equal(LivelloValutazioneBlackjack.Eccellente, risultato.Livello);
    }

    [Fact]
    public void DecisioneCorrettaAssistita_ValeSessantaPunti()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            assistita: true);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(60d, risultato.IndiceAutonomia);
        Assert.Null(risultato.AderenzaAutonomaPercentuale);
        Assert.Equal(100d, risultato.PercentualeDecisioniAssistite);
        Assert.Equal(LivelloValutazioneBlackjack.InCrescita, risultato.Livello);
    }

    [Fact]
    public void DecisioneErrata_ValeZeroPunti()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(0d, risultato.IndiceAutonomia);
        Assert.Equal(1, risultato.DecisioniErrate);
        Assert.Equal(LivelloValutazioneBlackjack.DaRivedere, risultato.Livello);
    }

    [Fact]
    public void SaldoPositivo_NonAlzaIlPunteggioDiUnaSceltaErrata()
    {
        TrascrizioneSessioneBlackjack sessione = CreaSessione(
            [CreaDecisione(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand)],
            saldoFinale: 150m);

        ValutazioneSessioneBlackjack risultato = Valuta(sessione);

        Assert.Equal(50m, risultato.VariazioneEconomica);
        Assert.Equal(0d, risultato.IndiceAutonomia);
    }

    [Fact]
    public void SaldoNegativo_NonAbbassaIlPunteggioDiUnaSceltaCorretta()
    {
        TrascrizioneSessioneBlackjack sessione = CreaSessione(
            [CreaDecisione(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand)],
            saldoFinale: 50m);

        ValutazioneSessioneBlackjack risultato = Valuta(sessione);

        Assert.Equal(-50m, risultato.VariazioneEconomica);
        Assert.Equal(100d, risultato.IndiceAutonomia);
    }

    [Fact]
    public void StrategiaBase_ESeparataDallaDeviazioneHiLo()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            azioneBase: AzioneGiocatoreBlackjack.Hit,
            deviazione: true,
            trueCount: 2);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(1, risultato.DecisioniCorrette);
        Assert.Equal(0, risultato.DecisioniConformiStrategiaBase);
        Assert.Equal(0d, risultato.AderenzaStrategiaBasePercentuale);
        Assert.Equal(1, risultato.Conteggio.DeviazioniHiLoSeguite);
    }

    [Fact]
    public void DeviazioneHiLoMancata_VieneConteggiata()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            azioneBase: AzioneGiocatoreBlackjack.Hit,
            deviazione: true,
            trueCount: 2);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(1, risultato.Conteggio.DeviazioniHiLoDisponibili);
        Assert.Equal(1, risultato.Conteggio.DeviazioniHiLoMancate);
        Assert.Equal(0, risultato.Conteggio.DeviazioniHiLoSeguite);
    }

    [Theory]
    [InlineData(false, Rango.Dieci, Rango.Sei, CategoriaDecisioneBlackjack.ManoHard)]
    [InlineData(true, Rango.Asso, Rango.Sette, CategoriaDecisioneBlackjack.ManoSoft)]
    public void ClassificaManiHardESoft(
        bool soft,
        Rango primo,
        Rango secondo,
        CategoriaDecisioneBlackjack attesa)
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            carte: [Carta(primo), Carta(secondo)],
            totale: soft ? 18 : 16,
            soft: soft);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(attesa, Assert.Single(risultato.Decisioni).Categoria);
    }

    [Fact]
    public void ClassificaCoppiaPrimaDiSoft()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Split,
            AzioneGiocatoreBlackjack.Split,
            carte: [Carta(Rango.Asso), Carta(Rango.Asso)],
            totale: 12,
            soft: true);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        Assert.Equal(CategoriaDecisioneBlackjack.Coppia, Assert.Single(risultato.Decisioni).Categoria);
    }

    [Fact]
    public void Assicurazione_VieneValutataComeDecisioneSeparata()
    {
        TrascrizioneDecisioneAssicurazioneBlackjack assicurazione = CreaAssicurazione(
            importoScelto: 0m,
            consigliata: false);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([], assicurazione: assicurazione));

        ValutazioneDecisioneBlackjack decisione = Assert.Single(risultato.Decisioni);
        Assert.Equal(TipoDecisioneValutataBlackjack.Assicurazione, decisione.Tipo);
        Assert.Equal(CategoriaDecisioneBlackjack.Assicurazione, decisione.Categoria);
        Assert.True(decisione.SceltaConforme);
    }

    [Fact]
    public void AssicurazioneHiLoConsigliata_EUnaDeviazione()
    {
        TrascrizioneDecisioneAssicurazioneBlackjack assicurazione = CreaAssicurazione(
            importoScelto: 5m,
            consigliata: true,
            trueCount: 3);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([], assicurazione: assicurazione));

        ValutazioneDecisioneBlackjack decisione = Assert.Single(risultato.Decisioni);
        Assert.True(decisione.DeviazioneHiLoApplicata);
        Assert.False(decisione.SceltaConformeStrategiaBase);
    }

    [Fact]
    public void EsercizioAssicurazione_UsaSoloLaCartaScopertaDelBanco()
    {
        TrascrizioneDecisioneAssicurazioneBlackjack assicurazione = CreaAssicurazione(
            importoScelto: 5m,
            consigliata: false);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([], assicurazione: assicurazione));

        SituazioneAllenamentoBlackjack situazione = Assert.Single(risultato.SituazioniAllenamento);
        Assert.Equal(Rango.Asso, Assert.IsType<Carta>(situazione.CartaScopertaBanco).Rango);
        Assert.DoesNotContain(situazione.CarteGiocatore, carta => carta.Rango == Rango.Sei);
    }

    [Fact]
    public void RiepilogoPerCategoria_ContaCorretteEdErrori()
    {
        TrascrizioneDecisioneBlackjack corretta = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand);
        TrascrizioneDecisioneBlackjack errata = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([corretta, errata]));

        RiepilogoGruppoValutazioneBlackjack gruppo = Assert.Single(risultato.PerCategoria);
        Assert.Equal(2, gruppo.Decisioni);
        Assert.Equal(1, gruppo.Corrette);
        Assert.Equal(1, gruppo.Errori);
        Assert.Equal(50d, gruppo.AderenzaPercentuale);
    }

    [Fact]
    public void RiepilogoPerAzioneConsigliata_DistingueLeAzioni()
    {
        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione(
        [
            CreaDecisione(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Hit),
            CreaDecisione(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand)
        ]));

        Assert.Equal(2, risultato.PerAzioneConsigliata.Count);
        Assert.Contains(risultato.PerAzioneConsigliata, gruppo => gruppo.Chiave == "Hit");
        Assert.Contains(risultato.PerAzioneConsigliata, gruppo => gruppo.Chiave == "Stand");
    }

    [Fact]
    public void RiepilogoPerCartaBanco_DistingueAssoEDieci()
    {
        TrascrizioneDecisioneBlackjack controAsso = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Hit,
            cartaBanco: Carta(Rango.Asso));
        TrascrizioneDecisioneBlackjack controRe = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Hit,
            cartaBanco: Carta(Rango.Re));

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([controAsso, controRe]));

        Assert.Contains(risultato.PerCartaBanco, gruppo => gruppo.Chiave == "Asso");
        Assert.Contains(risultato.PerCartaBanco, gruppo => gruppo.Chiave == "10");
    }

    [Fact]
    public void ErroriRicorrenti_RaggruppanoLaStessaSituazione()
    {
        TrascrizioneDecisioneBlackjack errore = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([errore, errore]));

        ErroreRicorrenteBlackjack ricorrente = Assert.Single(risultato.ErroriRicorrenti);
        Assert.Equal(2, ricorrente.Occorrenze);
    }

    [Fact]
    public void SituazioniAllenamento_SonoSoloErroriEUniche()
    {
        TrascrizioneDecisioneBlackjack errore = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);
        TrascrizioneDecisioneBlackjack corretta = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([errore, errore, corretta]));

        SituazioneAllenamentoBlackjack situazione = Assert.Single(risultato.SituazioniAllenamento);
        Assert.Equal(2, situazione.Occorrenze);
        Assert.Equal(AzioneGiocatoreBlackjack.Stand, situazione.AzioneConsigliata);
    }

    [Fact]
    public void SituazioniAllenamento_RispettanoIlMassimo()
    {
        TrascrizioneDecisioneBlackjack primo = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            totale: 16);
        TrascrizioneDecisioneBlackjack secondo = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Hit,
            totale: 12);

        ValutazioneSessioneBlackjack risultato = new ValutatoreSessioneBlackjack().Valuta(
            CreaSessione([primo, secondo]),
            massimoSituazioniAllenamento: 1);

        Assert.Single(risultato.SituazioniAllenamento);
    }

    [Fact]
    public void MassimoAllenamentoZero_DisabilitaGliEsercizi()
    {
        ValutazioneSessioneBlackjack risultato = new ValutatoreSessioneBlackjack().Valuta(
            CreaSessione([CreaDecisione(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand)]),
            massimoSituazioniAllenamento: 0);

        Assert.Empty(risultato.SituazioniAllenamento);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void MassimoAllenamentoFuoriIntervallo_VieneRifiutato(int massimo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new ValutatoreSessioneBlackjack().Valuta(CreaSessione([]), massimo));
    }

    [Fact]
    public void RiepilogoConteggio_CalcolaMediaMinimoEMassimo()
    {
        TrascrizioneDecisioneBlackjack prima = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Hit,
            trueCount: -1);
        TrascrizioneDecisioneBlackjack seconda = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Stand,
            trueCount: 3);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([prima, seconda]));

        Assert.Equal(2, risultato.Conteggio.DecisioniConConteggio);
        Assert.Equal(1d, risultato.Conteggio.TrueCountMedio.GetValueOrDefault());
        Assert.Equal(-1, risultato.Conteggio.TrueCountMinimo);
        Assert.Equal(3, risultato.Conteggio.TrueCountMassimo);
    }

    [Fact]
    public void PuntateVariabili_VengonoDescritteMaNonVotate()
    {
        TrascrizioneSessioneBlackjack sessione = CreaSessioneConDueRound(10m, 20m);

        ValutazioneSessioneBlackjack risultato = Valuta(sessione);

        Assert.True(risultato.Puntate.PuntataVariabile);
        Assert.Equal(10m, risultato.Puntate.PuntataMinima);
        Assert.Equal(20m, risultato.Puntate.PuntataMassima);
        Assert.Contains("non valutata", risultato.Puntate.Nota, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Json_ContieneSchemaESenzaTimestamp()
    {
        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione(
            [CreaDecisione(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand)]));

        string json = EsportatoreValutazioneJsonBlackjack.Serializza(risultato);

        Assert.Contains("blackjack-assessment-v2", json, StringComparison.Ordinal);
        Assert.Contains("indiceAutonomia", json, StringComparison.Ordinal);
        Assert.DoesNotContain("timestamp", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("dateTime", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void EsportatoreJson_CreaCartellaEFile()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m11-{Guid.NewGuid():N}");
        string percorso = Path.Combine(cartella, "valutazione.json");
        try
        {
            EsportatoreValutazioneJsonBlackjack.Scrivi(percorso, Valuta(CreaSessione([])));

            Assert.True(File.Exists(percorso));
            Assert.Contains("blackjack-assessment-v2", File.ReadAllText(percorso), StringComparison.Ordinal);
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
    public void EsportatoreCsv_CreaDecisioniERiepilogo()
    {
        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m11-{Guid.NewGuid():N}");
        string percorso = Path.Combine(cartella, "valutazione.csv");
        try
        {
            PercorsiEsportazioneCsvValutazioneBlackjack percorsi = EsportatoreValutazioneCsvBlackjack.Scrivi(
                percorso,
                Valuta(CreaSessione([CreaDecisione(AzioneGiocatoreBlackjack.Stand, AzioneGiocatoreBlackjack.Stand)])));

            Assert.True(File.Exists(percorsi.Decisioni));
            Assert.True(File.Exists(percorsi.Riepilogo));
            Assert.Contains("punti_autonomia", File.ReadAllText(percorsi.Decisioni), StringComparison.Ordinal);
            Assert.Contains("indice_autonomia", File.ReadAllText(percorsi.Riepilogo), StringComparison.Ordinal);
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
    public void AllenamentoAzioneCorretta_ProduceEsitoCorretto()
    {
        SituazioneAllenamentoBlackjack situazione = CreaSituazioneAzione();
        var interfaccia = new InterfacciaAllenamentoFinta { Azione = AzioneGiocatoreBlackjack.Stand };

        RiepilogoAllenamentoBlackjack risultato = new SessioneAllenamentoBlackjack().Esegui(
            [situazione],
            interfaccia);

        Assert.Equal(1, risultato.Corretti);
        Assert.Equal(100d, risultato.PercentualeCorretta);
        Assert.True(Assert.Single(risultato.Esiti).Corretto);
    }

    [Fact]
    public void AllenamentoAzioneErrata_ProduceCorrezione()
    {
        SituazioneAllenamentoBlackjack situazione = CreaSituazioneAzione();
        var interfaccia = new InterfacciaAllenamentoFinta { Azione = AzioneGiocatoreBlackjack.Hit };

        RiepilogoAllenamentoBlackjack risultato = new SessioneAllenamentoBlackjack().Esegui(
            [situazione],
            interfaccia);

        Assert.Equal(1, risultato.Errori);
        Assert.False(Assert.Single(interfaccia.Correzioni).Corretto);
    }

    [Fact]
    public void AllenamentoAzioneIllegale_VieneRifiutato()
    {
        SituazioneAllenamentoBlackjack situazione = CreaSituazioneAzione();
        var interfaccia = new InterfacciaAllenamentoFinta { Azione = AzioneGiocatoreBlackjack.Split };

        Assert.Throws<InvalidOperationException>(() =>
            new SessioneAllenamentoBlackjack().Esegui([situazione], interfaccia));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void AllenamentoAssicurazione_ConfrontaLaScelta(bool risposta, bool attesaCorretta)
    {
        var situazione = new SituazioneAllenamentoBlackjack(
            "A1",
            1,
            0,
            TipoDecisioneValutataBlackjack.Assicurazione,
            CategoriaDecisioneBlackjack.Assicurazione,
            "Assicurazione contro Asso del banco",
            Array.Empty<Carta>(),
            Carta(Rango.Asso),
            Array.Empty<AzioneGiocatoreBlackjack>(),
            null,
            true,
            true,
            3,
            3d,
            3,
            1,
            "TC +3");
        var interfaccia = new InterfacciaAllenamentoFinta { Assicurazione = risposta };

        RiepilogoAllenamentoBlackjack risultato = new SessioneAllenamentoBlackjack().Esegui(
            [situazione],
            interfaccia);

        Assert.Equal(attesaCorretta, Assert.Single(risultato.Esiti).Corretto);
    }

    [Fact]
    public void SituazioniVisivamenteUgualiConRiferimentiDiversi_NonVengonoAggregate()
    {
        TrascrizioneDecisioneBlackjack prima = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand);
        TrascrizioneDecisioneBlackjack seconda = CreaDecisione(
            AzioneGiocatoreBlackjack.Stand,
            AzioneGiocatoreBlackjack.Hit,
            numeroDecisione: 2);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([prima, seconda]));

        Assert.Equal(2, risultato.SituazioniAllenamento.Count);
        Assert.Equal(2, risultato.ErroriRicorrenti.Count);
    }

    [Fact]
    public void AllenamentoHiLo_ConservaIlConteggioOsservabile()
    {
        TrascrizioneDecisioneBlackjack decisione = CreaDecisione(
            AzioneGiocatoreBlackjack.Hit,
            AzioneGiocatoreBlackjack.Stand,
            azioneBase: AzioneGiocatoreBlackjack.Hit,
            deviazione: true,
            trueCount: 3);

        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione([decisione]));

        SituazioneAllenamentoBlackjack situazione = Assert.Single(risultato.SituazioniAllenamento);
        Assert.True(situazione.DeviazioneHiLoApplicata);
        Assert.Equal(2, situazione.RunningCount);
        Assert.Equal(3d, situazione.TrueCount.GetValueOrDefault());
        Assert.Equal(3, situazione.TrueCountIntero);
    }

    [Fact]
    public void ValutazioneEDeterministica()
    {
        TrascrizioneSessioneBlackjack sessione = CreaSessione(
            [CreaDecisione(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand)]);
        var valutatore = new ValutatoreSessioneBlackjack();

        string prima = EsportatoreValutazioneJsonBlackjack.Serializza(valutatore.Valuta(sessione));
        string seconda = EsportatoreValutazioneJsonBlackjack.Serializza(valutatore.Valuta(sessione));

        Assert.Equal(prima, seconda);
    }

    [Fact]
    public void ValutazioneSenzaEv_NonInventaUnaPerditaNumerica()
    {
        ValutazioneSessioneBlackjack risultato = Valuta(CreaSessione(
            [CreaDecisione(AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand)]));

        RiepilogoValoreAttesoValutazioneBlackjack riepilogo = Assert.IsType<RiepilogoValoreAttesoValutazioneBlackjack>(
            risultato.ValoreAtteso);
        Assert.Equal(0, riepilogo.DecisioniValutate);
        Assert.Equal(1, riepilogo.DecisioniNonValutabili);
        Assert.Equal(0m, riepilogo.PerditaEvCumulativa);
        Assert.Contains("soltanto", risultato.NotaValoreAtteso, StringComparison.OrdinalIgnoreCase);
    }

    private static ValutazioneSessioneBlackjack Valuta(TrascrizioneSessioneBlackjack sessione) =>
        new ValutatoreSessioneBlackjack().Valuta(sessione);

    private static TrascrizioneSessioneBlackjack CreaSessione(
        IReadOnlyList<TrascrizioneDecisioneBlackjack> decisioni,
        decimal saldoFinale = 100m,
        TrascrizioneDecisioneAssicurazioneBlackjack? assicurazione = null)
    {
        TrascrizioneRoundBlackjack round = CreaRound(1, 10m, decisioni, assicurazione, saldoFinale);
        return new TrascrizioneSessioneBlackjack(
            "Test",
            12345,
            6,
            0.75,
            CreaRegole(),
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            100m,
            saldoFinale,
            1,
            false,
            [round]);
    }

    private static TrascrizioneSessioneBlackjack CreaSessioneConDueRound(decimal prima, decimal seconda)
    {
        return new TrascrizioneSessioneBlackjack(
            "Test",
            12345,
            6,
            0.75,
            CreaRegole(),
            ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            100m,
            100m,
            1,
            false,
            [CreaRound(1, prima, [], null, 100m), CreaRound(2, seconda, [], null, 100m)]);
    }

    private static TrascrizioneRoundBlackjack CreaRound(
        int numero,
        decimal puntata,
        IReadOnlyList<TrascrizioneDecisioneBlackjack> decisioni,
        TrascrizioneDecisioneAssicurazioneBlackjack? assicurazione,
        decimal saldoFinale)
    {
        return new TrascrizioneRoundBlackjack(
            numero,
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
            saldoFinale - 100m,
            saldoFinale);
    }

    private static TrascrizioneDecisioneBlackjack CreaDecisione(
        AzioneGiocatoreBlackjack scelta,
        AzioneGiocatoreBlackjack consigliata,
        AzioneGiocatoreBlackjack? azioneBase = null,
        bool assistita = false,
        bool deviazione = false,
        int? trueCount = null,
        IReadOnlyList<Carta>? carte = null,
        int totale = 16,
        bool soft = false,
        Carta? cartaBanco = null,
        int numeroDecisione = 1)
    {
        Carta[] carteEffettive = (carte ?? [Carta(Rango.Dieci), Carta(Rango.Sei)]).ToArray();
        Carta banco = cartaBanco ?? Carta(Rango.Dieci);
        AzioneGiocatoreBlackjack baseEffettiva = azioneBase ?? consigliata;
        var suggerimento = new SuggerimentoDecisioneBlackjack(
            baseEffettiva,
            consigliata,
            deviazione,
            "Motivazione didattica",
            trueCount.HasValue ? 2 : null,
            trueCount,
            trueCount);
        return new TrascrizioneDecisioneBlackjack(
            numeroDecisione,
            0,
            carteEffettive,
            totale,
            soft,
            banco,
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            scelta,
            10m,
            90m,
            300,
            [new TrascrizioneManoVisibileBlackjack(0, carteEffettive, totale, soft, 10m, true, false)],
            assistita ? ModalitaAssistenteBlackjack.Assistito : ModalitaAssistenteBlackjack.Esame,
            ProfiloAssistenteBlackjack.StrategiaBaseConDeviazioniHiLo,
            assistita,
            assistita,
            suggerimento);
    }

    private static TrascrizioneDecisioneAssicurazioneBlackjack CreaAssicurazione(
        decimal importoScelto,
        bool consigliata,
        int? trueCount = null) =>
        new(
            5m,
            importoScelto,
            false,
            false,
            consigliata,
            consigliata ? 5m : 0m,
            "Motivazione assicurazione",
            trueCount.HasValue ? 3 : null,
            trueCount,
            trueCount,
            (importoScelto > 0m) == consigliata);

    private static TrascrizioneRegoleBlackjack CreaRegole() =>
        new(false, 1.5m, true, true, true, 4, true, true, true, 0.5m, 2m);

    private static SituazioneAllenamentoBlackjack CreaSituazioneAzione() =>
        new(
            "R1-D1-Azione",
            1,
            1,
            TipoDecisioneValutataBlackjack.Azione,
            CategoriaDecisioneBlackjack.ManoHard,
            "Hard 16 contro 10",
            [Carta(Rango.Dieci), Carta(Rango.Sei)],
            Carta(Rango.Dieci),
            [AzioneGiocatoreBlackjack.Hit, AzioneGiocatoreBlackjack.Stand],
            AzioneGiocatoreBlackjack.Stand,
            null,
            false,
            null,
            null,
            null,
            1,
            "Stare secondo il riferimento di test.");

    private static Carta Carta(Rango rango) => new(rango, Seme.Cuori);

    private sealed class InterfacciaAllenamentoFinta : IInterfacciaAllenamentoBlackjack
    {
        public AzioneGiocatoreBlackjack Azione { get; init; } = AzioneGiocatoreBlackjack.Stand;
        public bool Assicurazione { get; init; }
        public List<EsitoEsercizioBlackjack> Correzioni { get; } = [];

        public void MostraInizio(int numeroEsercizi)
        {
        }

        public AzioneGiocatoreBlackjack RichiediAzione(
            SituazioneAllenamentoBlackjack situazione,
            int indice,
            int totale) => Azione;

        public bool RichiediAssicurazione(
            SituazioneAllenamentoBlackjack situazione,
            int indice,
            int totale) => Assicurazione;

        public void MostraCorrezione(EsitoEsercizioBlackjack esito) => Correzioni.Add(esito);

        public void MostraFine(RiepilogoAllenamentoBlackjack riepilogo)
        {
        }
    }
}
