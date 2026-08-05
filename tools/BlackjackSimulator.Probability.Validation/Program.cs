using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BlackjackSimulator.Core.Blackjack;
using BlackjackSimulator.Probability.Dealer;
using BlackjackSimulator.Probability.Execution;
using BlackjackSimulator.Probability.Player;
using BlackjackSimulator.Probability.Validation;

return ProgramM12_4.Esegui(args);

internal static class ProgramM12_4
{
    private const int RipetizioniPredefinite = 3;
    private const int BudgetPredefinito = 5_000_000;

    public static int Esegui(string[] args)
    {
        try
        {
            Opzioni opzioni = Opzioni.Parse(args);
            PreparaCartella(opzioni.OutputDirectory);

            var vincoli = new VincoliCalcoloProbabilitaBlackjack(opzioni.BudgetStati);
            RapportoValidazioneNumericaBlackjack riferimenti =
                new ValidatoreRiferimentiM12_4Blackjack().Valida(vincoli: vincoli);
            if (!riferimenti.TuttiSuperati)
            {
                throw new InvalidOperationException(
                    $"Validazione numerica fallita: {riferimenti.Superati}/{riferimenti.Totale} riferimenti superati.");
            }

            IReadOnlyList<RigaBenchmark> benchmark = EseguiBenchmark(opzioni, vincoli);
            Esporta(opzioni.OutputDirectory, opzioni, riferimenti, benchmark);

            Console.WriteLine($"M12.4 NUMERICAL VALIDATION PASSED ({riferimenti.Superati}/{riferimenti.Totale})");
            Console.WriteLine($"Report: {Path.GetFullPath(opzioni.OutputDirectory)}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"M12.4 VALIDATION FAILED: {ex.Message}");
            return 1;
        }
    }

    private static IReadOnlyList<RigaBenchmark> EseguiBenchmark(
        Opzioni opzioni,
        VincoliCalcoloProbabilitaBlackjack vincoli)
    {
        var scenari = new List<ScenarioBenchmark>
        {
            ScenarioBanco1D5S17(),
            ScenarioBanco8D6H17(),
            ScenarioGiocatore1D16V10(),
            ScenarioGiocatore6D11V6(),
            ScenarioSplitRidotto()
        };

        var righe = new List<RigaBenchmark>(scenari.Count);
        foreach (ScenarioBenchmark scenario in scenari)
        {
            _ = scenario.Esegui(vincoli);
            var tempi = new List<double>(opzioni.Ripetizioni);
            var allocazioni = new List<long>(opzioni.Ripetizioni);
            DiagnosticaCalcolo ultima = default;

            for (int indice = 0; indice < opzioni.Ripetizioni; indice++)
            {
                long allocazioniPrima = GC.GetAllocatedBytesForCurrentThread();
                long inizio = Stopwatch.GetTimestamp();
                ultima = scenario.Esegui(vincoli);
                long fine = Stopwatch.GetTimestamp();
                long allocazioniDopo = GC.GetAllocatedBytesForCurrentThread();

                tempi.Add(Stopwatch.GetElapsedTime(inizio, fine).TotalMilliseconds);
                allocazioni.Add(allocazioniDopo - allocazioniPrima);
            }

            tempi.Sort();
            allocazioni.Sort();
            righe.Add(new RigaBenchmark(
                scenario.Id,
                scenario.Tipo,
                scenario.Descrizione,
                Mediana(tempi),
                tempi[0],
                tempi[^1],
                allocazioni[allocazioni.Count / 2],
                ultima.StatiPrincipali,
                ultima.DistribuzioniBanco,
                ultima.StatiBanco,
                ultima.Valore));
        }

        return righe;
    }

    private static void Esporta(
        string outputDirectory,
        Opzioni opzioni,
        RapportoValidazioneNumericaBlackjack riferimenti,
        IReadOnlyList<RigaBenchmark> benchmark)
    {
        var jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        var documento = new
        {
            schema = "blackjack-probability-validation-report-v1",
            motore = "0.12.4",
            catalogo = riferimenti.VersioneSchema,
            tolleranza = CatalogoRiferimentiM12_4Blackjack.Tolleranza,
            opzioni.Ripetizioni,
            opzioni.BudgetStati,
            runtime = new
            {
                framework = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
                sistemaOperativo = System.Runtime.InteropServices.RuntimeInformation.OSDescription,
                architettura = System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString()
            },
            validazione = new
            {
                riferimenti.Totale,
                riferimenti.Superati,
                riferimenti.TuttiSuperati,
                riferimenti.ErroreMassimo,
                esiti = riferimenti.Esiti
            },
            benchmark
        };

        File.WriteAllText(
            Path.Combine(outputDirectory, "validation-report.json"),
            JsonSerializer.Serialize(documento, jsonOptions),
            new UTF8Encoding(false));

        var csv = new StringBuilder();
        csv.AppendLine("id;tipo;descrizione;mediana_ms;min_ms;max_ms;allocati_byte;stati_principali;distribuzioni_banco;stati_banco;valore");
        foreach (RigaBenchmark riga in benchmark)
        {
            csv.Append(Esc(riga.Id)).Append(';')
                .Append(Esc(riga.Tipo)).Append(';')
                .Append(Esc(riga.Descrizione)).Append(';')
                .Append(F(riga.MedianaMillisecondi)).Append(';')
                .Append(F(riga.MinimoMillisecondi)).Append(';')
                .Append(F(riga.MassimoMillisecondi)).Append(';')
                .Append(riga.ByteAllocatiMediani.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(riga.StatiPrincipali.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(riga.DistribuzioniBanco.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(riga.StatiBanco.ToString(CultureInfo.InvariantCulture)).Append(';')
                .Append(F(riga.Valore))
                .AppendLine();
        }

        File.WriteAllText(
            Path.Combine(outputDirectory, "benchmark.csv"),
            csv.ToString(),
            new UTF8Encoding(false));

        string riepilogo = $"""
            BLACKJACK PROBABILITY SIMULATOR — M12.4
            ============================================================
            Riferimenti numerici: {riferimenti.Superati}/{riferimenti.Totale} superati
            Errore massimo: {riferimenti.ErroreMassimo:R}
            Ripetizioni benchmark: {opzioni.Ripetizioni}
            Budget stati per scenario: {opzioni.BudgetStati}

            I tempi sono diagnostici e dipendono dalla macchina.
            Il gate numerico usa i riferimenti versionati e la tolleranza 1e-12.
            Il budget limita il numero complessivo di nuove voci nelle cache locali.
            """;
        File.WriteAllText(
            Path.Combine(outputDirectory, "LEGGIMI.txt"),
            riepilogo,
            new UTF8Encoding(false));
    }

    private static ScenarioBenchmark ScenarioBanco1D5S17()
    {
        ScenarioRiferimentoBancoBlackjack scenario = CatalogoRiferimentiM12_4Blackjack.Banco[0];
        return new(
            "bench-dealer-1d-5-s17",
            "banco",
            scenario.Descrizione,
            vincoli =>
            {
                RisultatoCalcoloDistribuzioneBancoBlackjack r =
                    new CalcolatoreDistribuzioneBancoBlackjack().Calcola(scenario.Richiesta, vincoli);
                return new(r.StatiMemorizzati, 1, r.StatiMemorizzati, r.Distribuzione.Sballamento);
            });
    }

    private static ScenarioBenchmark ScenarioBanco8D6H17()
    {
        ComposizioneSabotBlackjack composizione =
            ComposizioneSabotBlackjack.CreaStandard(8).Rimuovi(CategoriaCartaBlackjack.Sei);
        var richiesta = new RichiestaDistribuzioneBancoBlackjack(
            composizione,
            CategoriaCartaBlackjack.Sei,
            RegoleBancoBlackjack.PescaSuSoft17Attivo());
        return new(
            "bench-dealer-8d-6-h17",
            "banco",
            "Otto mazzi, carta scoperta 6, H17.",
            vincoli =>
            {
                RisultatoCalcoloDistribuzioneBancoBlackjack r =
                    new CalcolatoreDistribuzioneBancoBlackjack().Calcola(richiesta, vincoli);
                return new(r.StatiMemorizzati, 1, r.StatiMemorizzati, r.Distribuzione.Sballamento);
            });
    }

    private static ScenarioBenchmark ScenarioGiocatore1D16V10()
    {
        ScenarioRiferimentoGiocatoreBlackjack scenario = CatalogoRiferimentiM12_4Blackjack.Giocatore[0];
        return new(
            "bench-player-1d-16v10",
            "giocatore",
            scenario.Descrizione,
            vincoli =>
            {
                RisultatoCalcoloValoreAttesoBlackjack r =
                    new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(scenario.Richiesta, vincoli);
                return new(
                    r.StatiContinuazioneMemorizzati,
                    r.DistribuzioniBancoCalcolate,
                    r.StatiBancoMemorizzatiTotali,
                    r.ValoreAttesoMigliore);
            });
    }

    private static ScenarioBenchmark ScenarioGiocatore6D11V6()
    {
        ScenarioRiferimentoGiocatoreBlackjack scenario = CatalogoRiferimentiM12_4Blackjack.Giocatore[1];
        return new(
            "bench-player-6d-11v6",
            "giocatore",
            scenario.Descrizione,
            vincoli =>
            {
                RisultatoCalcoloValoreAttesoBlackjack r =
                    new CalcolatoreValoreAttesoGiocatoreBlackjack().Calcola(scenario.Richiesta, vincoli);
                return new(
                    r.StatiContinuazioneMemorizzati,
                    r.DistribuzioniBancoCalcolate,
                    r.StatiBancoMemorizzatiTotali,
                    r.ValoreAttesoMigliore);
            });
    }

    private static ScenarioBenchmark ScenarioSplitRidotto()
    {
        ScenarioRiferimentoSplitBlackjack scenario = CatalogoRiferimentiM12_4Blackjack.Split[0];
        return new(
            "bench-split-aa-v6-reduced",
            "split",
            scenario.Descrizione,
            vincoli =>
            {
                RisultatoCalcoloValoreAttesoSplitBlackjack r =
                    new CalcolatoreValoreAttesoSplitBlackjack().Calcola(scenario.Richiesta, vincoli);
                return new(
                    r.StatiMemorizzati,
                    r.DistribuzioniBancoCalcolate,
                    r.StatiBancoMemorizzatiTotali,
                    r.ValoreAttesoSplit);
            });
    }

    private static double Mediana(IReadOnlyList<double> valori)
    {
        int centro = valori.Count / 2;
        return valori.Count % 2 == 1
            ? valori[centro]
            : (valori[centro - 1] + valori[centro]) / 2.0;
    }

    private static string F(double valore) => valore.ToString("R", CultureInfo.InvariantCulture);

    private static string Esc(string valore) =>
        "\"" + valore.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";

    private static void PreparaCartella(string percorso)
    {
        if (Directory.Exists(percorso) && Directory.EnumerateFileSystemEntries(percorso).Any())
        {
            throw new InvalidOperationException("La cartella di output deve essere assente o vuota.");
        }

        Directory.CreateDirectory(percorso);
    }

    private sealed record ScenarioBenchmark(
        string Id,
        string Tipo,
        string Descrizione,
        Func<VincoliCalcoloProbabilitaBlackjack, DiagnosticaCalcolo> Esegui);

    private readonly record struct DiagnosticaCalcolo(
        int StatiPrincipali,
        int DistribuzioniBanco,
        long StatiBanco,
        double Valore);

    private sealed record RigaBenchmark(
        string Id,
        string Tipo,
        string Descrizione,
        double MedianaMillisecondi,
        double MinimoMillisecondi,
        double MassimoMillisecondi,
        long ByteAllocatiMediani,
        int StatiPrincipali,
        int DistribuzioniBanco,
        long StatiBanco,
        double Valore);

    private sealed record Opzioni(string OutputDirectory, int Ripetizioni, int BudgetStati)
    {
        public static Opzioni Parse(string[] args)
        {
            string output = ".validation-probability-m12_4";
            int ripetizioni = RipetizioniPredefinite;
            int budget = BudgetPredefinito;

            for (int indice = 0; indice < args.Length; indice++)
            {
                switch (args[indice])
                {
                    case "--output":
                        output = LeggiValore(args, ref indice, "--output");
                        break;
                    case "--ripetizioni":
                        ripetizioni = LeggiInteroPositivo(args, ref indice, "--ripetizioni");
                        break;
                    case "--budget-stati":
                        budget = LeggiInteroPositivo(args, ref indice, "--budget-stati");
                        break;
                    case "--help":
                    case "-h":
                        Console.WriteLine("Uso: --output CARTELLA --ripetizioni N --budget-stati N");
                        Environment.Exit(0);
                        break;
                    default:
                        throw new ArgumentException($"Opzione non riconosciuta: {args[indice]}");
                }
            }

            return new Opzioni(output, ripetizioni, budget);
        }

        private static string LeggiValore(string[] args, ref int indice, string opzione)
        {
            if (++indice >= args.Length || string.IsNullOrWhiteSpace(args[indice]))
            {
                throw new ArgumentException($"Manca il valore per {opzione}.");
            }

            return args[indice];
        }

        private static int LeggiInteroPositivo(string[] args, ref int indice, string opzione)
        {
            string testo = LeggiValore(args, ref indice, opzione);
            return int.TryParse(testo, NumberStyles.Integer, CultureInfo.InvariantCulture, out int valore) && valore > 0
                ? valore
                : throw new ArgumentException($"{opzione} richiede un intero positivo.");
        }
    }
}
