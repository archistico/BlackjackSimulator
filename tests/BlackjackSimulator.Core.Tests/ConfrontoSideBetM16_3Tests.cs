using System.Text;
using BlackjackSimulator.Core.Cards;
using BlackjackSimulator.Core.Casino;
using BlackjackSimulator.Probability.SideBets;

namespace BlackjackSimulator.Core.Tests;

public sealed class ConfrontoSideBetM16_3Tests
{
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(6)]
    [InlineData(8)]
    public void ConfrontoNumeroMazzi_RiusaLeAnalisiEsatte(int numeroMazzi)
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(numeroMazzi);
        RisultatoAnalisiPerfectPairsBlackjack perfectPairs =
            CalcolatorePerfectPairsBlackjack.Calcola(numeroMazzi);
        RisultatoAnalisiVentunoPiuTreBlackjack ventunoPiuTre =
            CalcolatoreVentunoPiuTreBlackjack.Calcola(numeroMazzi);

        Assert.Equal(perfectPairs.ProbabilitaVincita, confronto.PerfectPairs.ProbabilitaVincita, 12);
        Assert.Equal(perfectPairs.MargineBanco, confronto.PerfectPairs.MargineBanco, 12);
        Assert.Equal(ventunoPiuTre.ProbabilitaVincita, confronto.VentunoPiuTre.ProbabilitaVincita, 12);
        Assert.Equal(ventunoPiuTre.MargineBanco, confronto.VentunoPiuTre.MargineBanco, 12);
        Assert.Equal(52 * numeroMazzi, confronto.CarteResidue);
    }

    [Fact]
    public void Confronto_EsponeDueMetricheOmogenee()
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(6);

        Assert.Equal(2, confronto.Metriche.Count);
        Assert.Equal(2, confronto.PerfectPairs.NumeroCarteCombinazione);
        Assert.Equal(3, confronto.VentunoPiuTre.NumeroCarteCombinazione);
        Assert.Equal("numeroMazzi", confronto.CategoriaScenario);
        Assert.Equal(6, confronto.NumeroMazzi!.Value);
    }

    [Fact]
    public void Trova_RifiutaSideBetSconosciuta()
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(6);

        Assert.Throws<InvalidOperationException>(() =>
            confronto.Trova((TipoSideBetBlackjack)999));
    }

    [Fact]
    public void Differenze_SeguonoLaConvenzioneVentunoMenoPerfectPairs()
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(6);

        Assert.Equal(
            confronto.VentunoPiuTre.ProbabilitaVincita - confronto.PerfectPairs.ProbabilitaVincita,
            confronto.DifferenzaProbabilitaVincitaVentunoPiuTreMenoPerfectPairs,
            12);
        Assert.Equal(
            confronto.VentunoPiuTre.MargineBanco - confronto.PerfectPairs.MargineBanco,
            confronto.DifferenzaMargineBancoVentunoPiuTreMenoPerfectPairs,
            12);
        Assert.Equal(
            confronto.VentunoPiuTre.VarianzaProfittoNetto - confronto.PerfectPairs.VarianzaProfittoNetto,
            confronto.DifferenzaVarianzaVentunoPiuTreMenoPerfectPairs,
            12);
    }

    [Fact]
    public void RapportoVolatilitaRendimento_UsaDeviazioneStandardSuValoreAssolutoEv()
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(6);

        Assert.Equal(
            confronto.PerfectPairs.DeviazioneStandardProfittoNetto /
            Math.Abs(confronto.PerfectPairs.ValoreAttesoNettoPerUnita),
            confronto.PerfectPairs.RapportoVolatilitaRendimento!.Value,
            12);
        Assert.Equal(
            confronto.VentunoPiuTre.DeviazioneStandardProfittoNetto /
            Math.Abs(confronto.VentunoPiuTre.ValoreAttesoNettoPerUnita),
            confronto.VentunoPiuTre.RapportoVolatilitaRendimento!.Value,
            12);
    }

    [Fact]
    public void RapportoVolatilitaRendimento_EZeroQuandoEvEZero()
    {
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(
                1,
                new PaytablePerfectPairsBlackjack(4m, 40m, 25m),
                PaytableVentunoPiuTreBlackjack.DidatticaStandard());

        Assert.Equal(0d, confronto.PerfectPairs.ValoreAttesoNettoPerUnita, 12);
        Assert.Null(confronto.PerfectPairs.RapportoVolatilitaRendimento);
        Assert.Null(confronto.DifferenzaRapportoVolatilitaRendimentoVentunoPiuTreMenoPerfectPairs);
    }

    [Fact]
    public void ScenarioResiduo_RifiutaIdVuoto()
    {
        Assert.Throws<ArgumentException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            " ",
            "Scenario",
            CreaSabot(1)));
    }

    [Fact]
    public void ScenarioResiduo_RifiutaDescrizioneVuota()
    {
        Assert.Throws<ArgumentException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            " ",
            CreaSabot(1)));
    }

    [Fact]
    public void ScenarioResiduo_RifiutaCollezioneNulla()
    {
        Assert.Throws<ArgumentNullException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            "Scenario",
            null!));
    }

    [Fact]
    public void ScenarioResiduo_RifiutaCarteNulle()
    {
        Assert.Throws<ArgumentException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            "Scenario",
            [
                new Carta(Rango.Asso, Seme.Cuori),
                new Carta(Rango.Re, Seme.Picche),
                null!
            ]));
    }

    [Fact]
    public void ScenarioResiduo_RifiutaJolly()
    {
        Assert.Throws<ArgumentException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            "Scenario",
            [
                new Carta(Rango.Asso, Seme.Cuori),
                new Carta(Rango.Re, Seme.Picche),
                Carta.CreaJolly()
            ]));
    }

    [Fact]
    public void ScenarioResiduo_RichiedeAlmenoTreCarte()
    {
        Assert.Throws<ArgumentException>(() => new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            "Scenario",
            [
                new Carta(Rango.Asso, Seme.Cuori),
                new Carta(Rango.Re, Seme.Picche)
            ]));
    }

    [Fact]
    public void ScenarioResiduo_CopiaLaCollezioneSorgente()
    {
        List<Carta> carte = CreaSabot(1);
        var scenario = new ScenarioComposizioneResiduaSideBetBlackjack(
            "scenario",
            "Scenario",
            carte);

        carte.Clear();
        Assert.Equal(52, scenario.CarteResidue.Count);
    }

    [Fact]
    public void ConfrontoResiduo_UsaLaStessaComposizionePerEntrambeLeSideBet()
    {
        ScenarioComposizioneResiduaSideBetBlackjack scenario = CreaScenarioOttoSimmetrico();
        RisultatoConfrontoSideBetBlackjack confronto =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(scenario);

        Assert.Equal(308, confronto.CarteResidue);
        Assert.Equal(308, confronto.PerfectPairs.CarteResidue);
        Assert.Equal(308, confronto.VentunoPiuTre.CarteResidue);
        Assert.Null(confronto.NumeroMazzi);
        Assert.Equal("composizioneResidua", confronto.CategoriaScenario);
    }

    [Fact]
    public void ConfrontoResiduo_RilevaLaVariazioneDallaComposizioneCompleta()
    {
        RisultatoConfrontoSideBetBlackjack completo =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(6);
        RisultatoConfrontoSideBetBlackjack residuo =
            CalcolatoreConfrontoSideBetBlackjack.Calcola(CreaScenarioOttoSimmetrico());

        Assert.NotEqual(completo.PerfectPairs.ValoreAttesoNettoPerUnita,
            residuo.PerfectPairs.ValoreAttesoNettoPerUnita);
        Assert.NotEqual(completo.VentunoPiuTre.ValoreAttesoNettoPerUnita,
            residuo.VentunoPiuTre.ValoreAttesoNettoPerUnita);
    }

    [Fact]
    public void SensibilitaNumeroMazzi_RifiutaCollezioneNulla()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaNumeroMazzi(null!));
    }

    [Fact]
    public void SensibilitaNumeroMazzi_RifiutaCollezioneVuota()
    {
        Assert.Throws<ArgumentException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaNumeroMazzi([]));
    }

    [Fact]
    public void SensibilitaNumeroMazzi_RifiutaDuplicati()
    {
        Assert.Throws<ArgumentException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaNumeroMazzi([1, 2, 2, 6]));
    }

    [Fact]
    public void SensibilitaNumeroMazzi_PreservaOrdineRichiesto()
    {
        IReadOnlyList<RisultatoConfrontoSideBetBlackjack> risultati =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaNumeroMazzi([8, 1, 6]);

        Assert.Equal(new[] { 8, 1, 6 }, risultati.Select(risultato => risultato.NumeroMazzi!.Value));
    }

    [Fact]
    public void SensibilitaComposizione_RifiutaCollezioneNulla()
    {
        Assert.Throws<ArgumentNullException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione(null!));
    }

    [Fact]
    public void SensibilitaComposizione_RifiutaCollezioneVuota()
    {
        Assert.Throws<ArgumentException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione([]));
    }

    [Fact]
    public void SensibilitaComposizione_RifiutaScenarioNullo()
    {
        Assert.Throws<ArgumentException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione([null!]));
    }

    [Fact]
    public void SensibilitaComposizione_RifiutaIdDuplicati()
    {
        ScenarioComposizioneResiduaSideBetBlackjack primo = CreaScenarioOttoSimmetrico();
        var secondo = new ScenarioComposizioneResiduaSideBetBlackjack(
            primo.Id,
            "Duplicato",
            CreaSabot(1));

        Assert.Throws<ArgumentException>(() =>
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione([primo, secondo]));
    }

    [Fact]
    public void SensibilitaComposizione_PreservaOrdineDegliScenari()
    {
        ScenarioComposizioneResiduaSideBetBlackjack primo = CreaScenarioOttoSimmetrico();
        ScenarioComposizioneResiduaSideBetBlackjack secondo = CreaScenarioOttoCuoriDepleto();
        IReadOnlyList<RisultatoConfrontoSideBetBlackjack> risultati =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaComposizione([secondo, primo]);

        Assert.Equal(new[] { secondo.Id, primo.Id }, risultati.Select(risultato => risultato.ScenarioId));
    }

    [Fact]
    public void SensibilitaPaytable_EsponeOttoEsitiVincenti()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.Equal(8, risultato.Sensibilita.Count);
        Assert.Equal(3, risultato.Sensibilita.Count(x => x.TipoSideBet == TipoSideBetBlackjack.PerfectPairs));
        Assert.Equal(5, risultato.Sensibilita.Count(x => x.TipoSideBet == TipoSideBetBlackjack.VentunoPiuTre));
        Assert.All(risultato.Sensibilita, elemento =>
        {
            Assert.Equal("mazzi-6", elemento.ScenarioId);
            Assert.Equal(6, elemento.NumeroMazzi!.Value);
            Assert.Equal(312, elemento.CarteResidue);
        });
    }

    [Fact]
    public void SensibilitaPaytable_DeltaEvCoincideConProbabilitaEsito()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.All(risultato.Sensibilita, elemento =>
            Assert.Equal(
                elemento.ProbabilitaEsito,
                elemento.DeltaValoreAttesoPerIncrementoUnitario,
                12));
    }

    [Fact]
    public void SensibilitaPaytable_DeltaRtpCoincideConDeltaEv()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.All(risultato.Sensibilita, elemento =>
            Assert.Equal(
                elemento.DeltaValoreAttesoPerIncrementoUnitario,
                elemento.DeltaRitornoAttesoPerIncrementoUnitario,
                12));
    }

    [Fact]
    public void SensibilitaPaytable_DeltaMargineELOppostoDelDeltaEv()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.All(risultato.Sensibilita, elemento =>
            Assert.Equal(
                -elemento.DeltaValoreAttesoPerIncrementoUnitario,
                elemento.DeltaMargineBancoPerIncrementoUnitario,
                12));
    }

    [Fact]
    public void SensibilitaPaytable_CoppiaPerfettaSeiMazziHaDeltaCinqueSuTrecentoundici()
    {
        SensibilitaPaytableSideBetBlackjack sensibilita =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6)
                .Trova(TipoSideBetBlackjack.PerfectPairs, "coppiaPerfetta");

        Assert.Equal(25m, sensibilita.MoltiplicatoreBase);
        Assert.Equal(5d / 311d, sensibilita.ProbabilitaEsito, 12);
        Assert.Equal(5d / 311d, sensibilita.DeltaValoreAttesoPerIncrementoUnitario, 12);
    }

    [Fact]
    public void SensibilitaPaytable_TrisStessoSemeSeiMazziHaProbabilitaEsatta()
    {
        SensibilitaPaytableSideBetBlackjack sensibilita =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6)
                .Trova(TipoSideBetBlackjack.VentunoPiuTre, "trisDelloStessoSeme");

        Assert.Equal(100m, sensibilita.MoltiplicatoreBase);
        Assert.Equal(1040d / 5013320d, sensibilita.ProbabilitaEsito, 12);
    }

    [Fact]
    public void SensibilitaPaytable_RicalcolaAncheVarianzaEDeviazioneStandard()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.All(risultato.Sensibilita, elemento =>
        {
            Assert.NotEqual(0d, elemento.DeltaVarianzaPerIncrementoUnitario);
            Assert.NotEqual(0d, elemento.DeltaDeviazioneStandardPerIncrementoUnitario);
        });
    }

    [Fact]
    public void SensibilitaPaytable_TrovaRifiutaEsitoAssente()
    {
        RisultatoSensibilitaPaytableSideBetBlackjack risultato =
            CalcolatoreConfrontoSideBetBlackjack.CalcolaSensibilitaPaytable(6);

        Assert.Throws<InvalidOperationException>(() =>
            risultato.Trova(TipoSideBetBlackjack.PerfectPairs, "inesistente"));
    }

    [Fact]
    public void DatasetStandard_ContieneMazziEComposizioniResidue()
    {
        DatasetDidatticoConfrontoSideBetBlackjack dataset =
            EsportatoreDatasetConfrontoSideBetBlackjack.CreaDatasetStandard();

        Assert.Equal(12, dataset.Confronti.Count);
        Assert.Equal(8, dataset.Confronti.Count(riga => riga.CategoriaScenario == "numeroMazzi"));
        Assert.Equal(4, dataset.Confronti.Count(riga => riga.CategoriaScenario == "composizioneResidua"));
        Assert.Equal(6, dataset.Confronti.Count(riga => riga.Metriche.TipoSideBet == TipoSideBetBlackjack.PerfectPairs));
        Assert.Equal(6, dataset.Confronti.Count(riga => riga.Metriche.TipoSideBet == TipoSideBetBlackjack.VentunoPiuTre));
    }

    [Fact]
    public void DatasetStandard_ContieneSensibilitaENotaNeutrale()
    {
        DatasetDidatticoConfrontoSideBetBlackjack dataset =
            EsportatoreDatasetConfrontoSideBetBlackjack.CreaDatasetStandard();

        Assert.Equal(8, dataset.SensibilitaPaytable.Count);
        Assert.Equal("blackjack-side-bet-didactic-dataset-v1", dataset.Schema);
        Assert.Contains("non contiene raccomandazioni", dataset.NotaNeutralita, StringComparison.Ordinal);
        Assert.Contains("valore assoluto", dataset.DefinizioneRapportoVolatilitaRendimento, StringComparison.Ordinal);
    }

    [Fact]
    public void EsportazioneJson_EDeterministicaEUsaNomiCamelCase()
    {
        DatasetDidatticoConfrontoSideBetBlackjack dataset =
            EsportatoreDatasetConfrontoSideBetBlackjack.CreaDatasetStandard();

        string primo = EsportatoreDatasetConfrontoSideBetBlackjack.EsportaJson(dataset);
        string secondo = EsportatoreDatasetConfrontoSideBetBlackjack.EsportaJson(dataset);

        Assert.Equal(primo, secondo);
        Assert.Contains("\"schema\": \"blackjack-side-bet-didactic-dataset-v1\"", primo, StringComparison.Ordinal);
        Assert.Contains("\"tipoSideBet\": \"perfectPairs\"", primo, StringComparison.Ordinal);
        Assert.Contains("\"tipoSideBet\": \"ventunoPiuTre\"", primo, StringComparison.Ordinal);
        Assert.DoesNotContain("Infinity", primo, StringComparison.Ordinal);
    }

    [Fact]
    public void EsportazioneCsv_EDeterministicaInvarianteESenzaBom()
    {
        DatasetDidatticoConfrontoSideBetBlackjack dataset =
            EsportatoreDatasetConfrontoSideBetBlackjack.CreaDatasetStandard();
        string primo = EsportatoreDatasetConfrontoSideBetBlackjack.EsportaCsv(dataset);
        string secondo = EsportatoreDatasetConfrontoSideBetBlackjack.EsportaCsv(dataset);

        Assert.Equal(primo, secondo);
        Assert.StartsWith("tipo_record,categoria_scenario,scenario_id", primo);
        Assert.Contains("confronto,numeroMazzi,mazzi-6", primo, StringComparison.Ordinal);
        Assert.Contains("sensibilita_paytable,paytable,mazzi-6", primo, StringComparison.Ordinal);
        Assert.Contains("-0.138263665594855", primo, StringComparison.Ordinal);
        Assert.Equal(21, primo.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);

        string cartella = Path.Combine(Path.GetTempPath(), $"blackjack-m16-3-{Guid.NewGuid():N}");
        Directory.CreateDirectory(cartella);
        try
        {
            string json = Path.Combine(cartella, "dataset.json");
            string csv = Path.Combine(cartella, "dataset.csv");
            EsportatoreDatasetConfrontoSideBetBlackjack.ScriviJson(json, dataset);
            EsportatoreDatasetConfrontoSideBetBlackjack.ScriviCsv(csv, dataset);

            Assert.False(HaBomUtf8(File.ReadAllBytes(json)));
            Assert.False(HaBomUtf8(File.ReadAllBytes(csv)));
        }
        finally
        {
            Directory.Delete(cartella, recursive: true);
        }
    }

    [Fact]
    public void SchemiM16_3_SonoVersionati()
    {
        Assert.Equal("blackjack-side-bet-comparison-v1",
            RisultatoConfrontoSideBetBlackjack.VersioneSchema);
        Assert.Equal("blackjack-side-bet-paytable-sensitivity-v1",
            RisultatoSensibilitaPaytableSideBetBlackjack.VersioneSchema);
        Assert.Equal("blackjack-side-bet-didactic-dataset-v1",
            DatasetDidatticoConfrontoSideBetBlackjack.VersioneSchema);
    }

    private static ScenarioComposizioneResiduaSideBetBlackjack CreaScenarioOttoSimmetrico()
    {
        List<Carta> carte = CreaSabot(6);
        foreach (Seme seme in Enum.GetValues<Seme>())
        {
            RimuoviUna(carte, new Carta(Rango.Otto, seme));
        }

        return new ScenarioComposizioneResiduaSideBetBlackjack(
            "sei-mazzi-meno-un-otto-per-seme",
            "Sei mazzi meno un Otto per seme.",
            carte);
    }

    private static ScenarioComposizioneResiduaSideBetBlackjack CreaScenarioOttoCuoriDepleto()
    {
        List<Carta> carte = CreaSabot(6);
        for (int indice = 0; indice < 5; indice++)
        {
            RimuoviUna(carte, new Carta(Rango.Otto, Seme.Cuori));
        }

        return new ScenarioComposizioneResiduaSideBetBlackjack(
            "sei-mazzi-otto-cuori-una-copia",
            "Sei mazzi con un solo Otto di Cuori.",
            carte);
    }

    private static List<Carta> CreaSabot(int numeroMazzi)
    {
        var carte = new List<Carta>(52 * numeroMazzi);
        for (int mazzo = 0; mazzo < numeroMazzi; mazzo++)
        {
            foreach (Rango rango in Enum.GetValues<Rango>().Where(rango => rango != Rango.Jolly))
            {
                foreach (Seme seme in Enum.GetValues<Seme>())
                {
                    carte.Add(new Carta(rango, seme));
                }
            }
        }

        return carte;
    }

    private static void RimuoviUna(List<Carta> carte, Carta carta)
    {
        int indice = carte.FindIndex(elemento => elemento == carta);
        Assert.True(indice >= 0);
        carte.RemoveAt(indice);
    }

    private static bool HaBomUtf8(IReadOnlyList<byte> dati) =>
        dati.Count >= 3 && dati[0] == 0xEF && dati[1] == 0xBB && dati[2] == 0xBF;
}
