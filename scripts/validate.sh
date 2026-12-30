#!/usr/bin/env bash
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
SOLUTION="$ROOT/BlackjackProbabilitySimulator.sln"
REPORT_PATH="$ROOT/.validation-report-m8"
TRANSCRIPT_PATH="$ROOT/.validation-session-m10.json"
ASSESSMENT_JSON_PATH="$ROOT/.validation-assessment-m11.json"
ASSESSMENT_CSV_PATH="$ROOT/.validation-assessment-m11.csv"
ASSESSMENT_SUMMARY_PATH="$ROOT/.validation-assessment-m11_riepilogo.csv"
PROBABILITY_VALIDATION_PATH="$ROOT/.validation-probability-m12_4"
cleanup() { rm -rf "$REPORT_PATH" "$PROBABILITY_VALIDATION_PATH"; rm -f "$TRANSCRIPT_PATH" "$ASSESSMENT_JSON_PATH" "$ASSESSMENT_CSV_PATH" "$ASSESSMENT_SUMMARY_PATH"; }
trap cleanup EXIT

for document in README.md docs/ARCHITECTURE.md docs/VALIDATION.md docs/REFERENCES.md docs/ROADMAP.md; do
  test -f "$ROOT/$document"
done

# Visual Studio 2022 solution compatibility contract.
if ! awk 'substr($0, length($0), 1) != "\r" { exit 1 }' "$SOLUTION"; then
  echo "BlackjackProbabilitySimulator.sln must use CRLF only." >&2
  exit 1
fi
if ! grep -q '^\[\*\.sln\]$' "$ROOT/.editorconfig" || ! grep -Eq '^end_of_line[[:space:]]*=[[:space:]]*crlf$' "$ROOT/.editorconfig"; then
  echo ".editorconfig must enforce CRLF for *.sln." >&2
  exit 1
fi
if ! grep -Eq '^\*\.sln[[:space:]]+text[[:space:]]+eol=crlf$' "$ROOT/.gitattributes"; then
  echo ".gitattributes must enforce CRLF checkout for *.sln." >&2
  exit 1
fi

LEGACY_SOLUTION_FOLDER_GUID='66A26720-8FB5-11D2-AA7E-00C04F688DDE'
SOLUTION_FOLDER_GUID='2150E333-8FDC-42A3-9474-1A3956D46DE8'
if grep -qi "$LEGACY_SOLUTION_FOLDER_GUID" "$SOLUTION"; then
  echo "BlackjackProbabilitySimulator.sln contains the unsupported legacy solution-folder GUID $LEGACY_SOLUTION_FOLDER_GUID." >&2
  exit 1
fi
solution_folder_count=$(grep -Eic "^Project\(\"\{$SOLUTION_FOLDER_GUID\}\"\)" "$SOLUTION")
if [ "$solution_folder_count" -ne 4 ]; then
  echo "BlackjackProbabilitySimulator.sln must declare exactly 4 Visual Studio solution folders with GUID $SOLUTION_FOLDER_GUID; found $solution_folder_count." >&2
  exit 1
fi

"$ROOT/scripts/clean.sh"

cd "$ROOT"
dotnet --info
dotnet restore "$SOLUTION"
dotnet build "$SOLUTION" -c Release --no-restore
dotnet test "$SOLUTION" -c Release --no-build --blame-hang --blame-hang-timeout 2m --blame-hang-dump-type none
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 12345 --saldo 100 --puntata 10 --strategia base --resa --carte 5
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 54321 --saldo 100 --puntata 10 --strategia ingenua --pagamento-blackjack 1.2 --banco-pesca-soft17 --no-double --no-split --carte 0
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 24680 --saldo 100 --puntata 10 --strategia casuale --carte 0
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 112233 --round 1000 --puntata 10 --strategia base --resa
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 445566 --round 250 --puntata 10 --confronta
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 778899 --round 1000 --puntata 10 --strategia conteggio --spread-max 8
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 887766 --round 500 --puntata 10 --confronta-conteggio
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 998877 --round 100 --puntata 10 --confronta-mazzi
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --presets
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- help preset
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- preset sessione-rapida --round 10 --seed 1714 --puntata 1
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- confronta strategie --round 10 --seed 1715 --puntata 1
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --casino --seed 314159 --round 250 --giocatori 3 --puntata 10 --strategia base --assicurazione sempre --perfect-pairs 1 --ventuno-piu-tre 1
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --casino --seed 271828 --round 250 --giocatori 2 --puntata 10 --strategia conteggio --spread-max 8 --assicurazione conteggio

rm -rf "$REPORT_PATH"
dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --seed 161803 --round 100 --puntata 1 --strategia base --giocatori 2 --perfect-pairs 0.25 --ventuno-piu-tre 0.25 --sessioni-report 2 --round-sessione-report 20 --punti-report 20 --report "$REPORT_PATH"
test -f "$REPORT_PATH/index.html"
test -f "$REPORT_PATH/LEGGIMI.txt"
test -f "$REPORT_PATH/dati/report.json"
test -f "$REPORT_PATH/dati/andamento.csv"
test -f "$REPORT_PATH/dati/distribuzione_sessioni.csv"
test -f "$REPORT_PATH/dati/confronto_strategie.csv"
test -f "$REPORT_PATH/dati/confronto_conteggio.csv"
test -f "$REPORT_PATH/dati/confronto_mazzi.csv"
test -f "$REPORT_PATH/dati/confronto_penetrazione.csv"
test -f "$REPORT_PATH/dati/andamento_casino.csv"
test -f "$REPORT_PATH/dati/casino_side_bet.csv"
test -f "$REPORT_PATH/grafici/andamento_capitale.svg"
test -f "$REPORT_PATH/grafici/convergenza.svg"
test -f "$REPORT_PATH/grafici/distribuzione_sessioni.svg"
test -f "$REPORT_PATH/grafici/confronto_strategie.svg"
test -f "$REPORT_PATH/grafici/confronto_conteggio.svg"
test -f "$REPORT_PATH/grafici/confronto_mazzi.svg"
test -f "$REPORT_PATH/grafici/confronto_penetrazione.svg"
test -f "$REPORT_PATH/grafici/andamento_casino.svg"
test -f "$REPORT_PATH/grafici/margini_casino.svg"
rm -rf "$REPORT_PATH"

{ printf '\n%.0s' {1..16}; printf 's\n%.0s' {1..20}; } | dotnet run --project src/BlackjackSimulator.Console -c Release --no-build -- --gioca --seed 424242 --saldo 100 --puntata 10 --max-round-partita 1 --trascrizione "$TRANSCRIPT_PATH" --valutazione-json "$ASSESSMENT_JSON_PATH" --valutazione-csv "$ASSESSMENT_CSV_PATH"
test -f "$TRANSCRIPT_PATH"
grep -q '"versioneSchema": "blackjack-session-v3"' "$TRANSCRIPT_PATH"
grep -q '"modalitaAssistente": "assistito"' "$TRANSCRIPT_PATH"
grep -q '"profiloAssistente": "valoreAttesoEsatto"' "$TRANSCRIPT_PATH"
grep -q '"supportoEv"' "$TRANSCRIPT_PATH"
test -f "$ASSESSMENT_JSON_PATH"
test -f "$ASSESSMENT_CSV_PATH"
test -f "$ASSESSMENT_SUMMARY_PATH"
grep -q '"versioneSchema": "blackjack-assessment-v2"' "$ASSESSMENT_JSON_PATH"
grep -q '"valoreAtteso"' "$ASSESSMENT_JSON_PATH"
grep -q 'perdita_ev_cumulativa' "$ASSESSMENT_SUMMARY_PATH"
rm -f "$TRANSCRIPT_PATH" "$ASSESSMENT_JSON_PATH" "$ASSESSMENT_CSV_PATH" "$ASSESSMENT_SUMMARY_PATH"

rm -rf "$PROBABILITY_VALIDATION_PATH"
dotnet run --project tools/BlackjackSimulator.Probability.Validation -c Release --no-build -- --output "$PROBABILITY_VALIDATION_PATH" --ripetizioni 1 --budget-stati 5000000
test -f "$PROBABILITY_VALIDATION_PATH/validation-report.json"
test -f "$PROBABILITY_VALIDATION_PATH/benchmark.csv"
test -f "$PROBABILITY_VALIDATION_PATH/LEGGIMI.txt"
grep -q '"schema": "blackjack-probability-validation-report-v1"' "$PROBABILITY_VALIDATION_PATH/validation-report.json"
grep -q '"tuttiSuperati": true' "$PROBABILITY_VALIDATION_PATH/validation-report.json"
grep -q '"totale": 9' "$PROBABILITY_VALIDATION_PATH/validation-report.json"
test "$(tail -n +2 "$PROBABILITY_VALIDATION_PATH/benchmark.csv" | wc -l | tr -d ' ')" -eq 5
grep -q '"schema": "blackjack-probability-reference-v1"' "$ROOT/docs/data/M12_4_REFERENCE_DATASET.json"
test "$(grep -c '"id": "dealer-' "$ROOT/docs/data/M12_4_REFERENCE_DATASET.json")" -eq 2
test "$(grep -c '"id": "player-' "$ROOT/docs/data/M12_4_REFERENCE_DATASET.json")" -eq 6
test "$(grep -c '"id": "split-' "$ROOT/docs/data/M12_4_REFERENCE_DATASET.json")" -eq 1
rm -rf "$PROBABILITY_VALIDATION_PATH"

test -f "$ROOT/src/BlackjackSimulator.Coaching/BlackjackSimulator.Coaching.csproj"
test -f "$ROOT/src/BlackjackSimulator.Coaching/Ev/AdapterValoreAttesoOsservabileBlackjack.cs"
grep -R -q 'blackjack-observable-ev-adapter-v1' "$ROOT/src/BlackjackSimulator.Coaching/Ev"

test -f "$ROOT/src/BlackjackSimulator.Play/SupportoEvBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Coaching/Ev/ProviderSupportoEvOsservabileBlackjack.cs"

grep -q 'blackjack-assessment-v2' "$ROOT/src/BlackjackSimulator.Training/ModelliValutazioneBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreDistribuzioneComposizioniHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/DistribuzioneComposizioniResidueHiLoBlackjack.cs"
grep -q 'blackjack-hilo-conditioned-composition-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/DistribuzioneComposizioniResidueHiLoBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatorePosterioriRangoHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/DistribuzionePosterioriRangoHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreValoreAttesoCondizionatoHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/RisultatoValoreAttesoCondizionatoHiLoBlackjack.cs"
grep -q 'blackjack-hilo-rank-posterior-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/DistribuzionePosterioriRangoHiLoBlackjack.cs"
grep -q 'blackjack-hilo-count-conditioned-ev-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/RisultatoValoreAttesoCondizionatoHiLoBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreIndiceHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/ValutatorePuntoIndiceHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliIndiciHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CatalogoIndiciHiLoM6Blackjack.cs"
test -f "$ROOT/docs/data/M14_3_M6_INDEX_REFERENCE_DATASET.json"
grep -q 'blackjack-hilo-index-generation-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliIndiciHiLoBlackjack.cs"
grep -q '"schema": "blackjack-hilo-m6-index-reference-v1"' "$ROOT/docs/data/M14_3_M6_INDEX_REFERENCE_DATASET.json"
test "$(grep -c '"id":' "$ROOT/docs/data/M14_3_M6_INDEX_REFERENCE_DATASET.json")" -eq 15

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreFrequenzeTrueCountHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/StimatoreVantaggioFasceHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreConfrontoSpreadHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreCostoIndicePonderatoHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CatalogoSpreadHiLoM14_4Blackjack.cs"
test -f "$ROOT/docs/data/M14_4_SPREAD_REFERENCE_DATASET.json"
grep -q 'blackjack-hilo-count-frequency-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliFrequenzeSpreadHiLoBlackjack.cs"
grep -q 'blackjack-hilo-band-edge-profile-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliFrequenzeSpreadHiLoBlackjack.cs"
grep -q 'blackjack-hilo-spread-comparison-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliFrequenzeSpreadHiLoBlackjack.cs"
grep -q '"schema": "blackjack-hilo-spread-reference-v1"' "$ROOT/docs/data/M14_4_SPREAD_REFERENCE_DATASET.json"
test "$(grep -c '"id": "tc' "$ROOT/docs/data/M14_4_SPREAD_REFERENCE_DATASET.json")" -eq 8
test "$(grep -c '"id": "' "$ROOT/docs/data/M14_4_SPREAD_REFERENCE_DATASET.json")" -eq 10

echo
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/StimatoreMomentiRendimentoFasceHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreVarianzaSpreadHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliVarianzaSpreadHiLoBlackjack.cs"
grep -q 'blackjack-hilo-band-return-moments-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliVarianzaSpreadHiLoBlackjack.cs"
grep -q 'blackjack-hilo-spread-variance-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliVarianzaSpreadHiLoBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreRischioBankrollHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliRischioBankrollHiLoBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/RischioBankrollHiLoM15_2Tests.cs"
grep -q 'blackjack-hilo-bankroll-risk-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliRischioBankrollHiLoBlackjack.cs"
grep -q 'blackjack-hilo-bankroll-risk-comparison-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliRischioBankrollHiLoBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/CalcolatoreSizingRischioHiLoBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliSizingRischioHiLoBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/SizingRischioHiLoM15_3Tests.cs"
grep -q 'blackjack-hilo-risk-constrained-sizing-v1' "$ROOT/src/BlackjackSimulator.Probability/Counting/ModelliSizingRischioHiLoBlackjack.cs"

test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/ComposizionePerfectPairsBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliPerfectPairsBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/CalcolatorePerfectPairsBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/SimulatoreMonteCarloPerfectPairsBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/PerfectPairsEsattaM16_1Tests.cs"
test -f "$ROOT/docs/data/M16_1_PERFECT_PAIRS_REFERENCE_DATASET.json"
grep -q 'blackjack-perfect-pairs-exact-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliPerfectPairsBlackjack.cs"
grep -q 'blackjack-perfect-pairs-monte-carlo-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliPerfectPairsBlackjack.cs"
grep -q 'blackjack-perfect-pairs-comparison-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliPerfectPairsBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/ComposizioneVentunoPiuTreBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliVentunoPiuTreBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/CalcolatoreVentunoPiuTreBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/SimulatoreMonteCarloVentunoPiuTreBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/VentunoPiuTreEsattaM16_2Tests.cs"
test -f "$ROOT/docs/data/M16_2_21_PLUS_3_REFERENCE_DATASET.json"
grep -q 'blackjack-21-plus-3-exact-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliVentunoPiuTreBlackjack.cs"
grep -q 'blackjack-21-plus-3-monte-carlo-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliVentunoPiuTreBlackjack.cs"
grep -q 'blackjack-21-plus-3-comparison-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliVentunoPiuTreBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliConfrontoSideBetBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/CalcolatoreConfrontoSideBetBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Probability/SideBets/EsportatoreDatasetConfrontoSideBetBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/ConfrontoSideBetM16_3Tests.cs"
test -f "$ROOT/docs/data/M16_3_SIDE_BET_COMPARISON_DATASET.json"
grep -q 'blackjack-side-bet-comparison-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliConfrontoSideBetBlackjack.cs"
grep -q 'blackjack-side-bet-paytable-sensitivity-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliConfrontoSideBetBlackjack.cs"
grep -q 'blackjack-side-bet-didactic-dataset-v1' "$ROOT/src/BlackjackSimulator.Probability/SideBets/ModelliConfrontoSideBetBlackjack.cs"
grep -q '"schema": "blackjack-side-bet-didactic-dataset-v1"' "$ROOT/docs/data/M16_3_SIDE_BET_COMPARISON_DATASET.json"

# M17.1 Terminal.Gui TUI foundation contract.
test -f "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/AiutoConsole.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/CatalogoNavigazioneTui.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/CompatibilitaTerminaleTui.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/Properties/AssemblyInfo.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/FondazioneTuiM17_1Tests.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_1_HELP.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_1_TUI_NAVIGATION.txt"
grep -q '<TargetFramework>net8.0</TargetFramework>' "$ROOT/Directory.Build.props"
grep -q '<VersionPrefix>0.17.4</VersionPrefix>' "$ROOT/Directory.Build.props"
grep -q '<PackageVersion Include="Terminal.Gui" Version="1.19.0" />' "$ROOT/Directory.Packages.props"
grep -q '<PackageReference Include="Terminal.Gui" />' "$ROOT/src/BlackjackSimulator.Console/BlackjackSimulator.Console.csproj"
grep -q 'case "--tui"' "$ROOT/src/BlackjackSimulator.Console/OpzioniConsole.cs"
grep -q 'Application.Init()' "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
grep -q 'Application.Shutdown()' "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
grep -q 'Terminal.Gui' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_1_HELP.txt"

# M17.2 native Terminal.Gui table contract.
test -f "$ROOT/src/BlackjackSimulator.Console/CatalogoAzioniTavoloTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/StatoTavoloTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/PresentatoreTavoloTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/ModelloConfigurazionePartitaTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/ConfiguratorePartitaTui.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/InterfacciaPartitaTerminalGuiBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/TavoloTuiM17_2Tests.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_2_HELP.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_2_TUI_ACTIONS.txt"
grep -q 'ConfiguratorePartitaTui.Configura' "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
grep -q 'IInterfacciaPartitaBlackjack' "$ROOT/src/BlackjackSimulator.Console/InterfacciaPartitaTerminalGuiBlackjack.cs"
grep -q 'Enabled = contesto.AzioniConsentite.Contains' "$ROOT/src/BlackjackSimulator.Console/InterfacciaPartitaTerminalGuiBlackjack.cs"
grep -q '^0|Hit|_Carta|H$' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_2_TUI_ACTIONS.txt"

# M17.3 native Terminal.Gui simulation dashboards contract.
test -f "$ROOT/src/BlackjackSimulator.Console/CatalogoDashboardTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/ModelloConfigurazioneDashboardTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/PresentatoreDashboardTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/DashboardTerminalGuiBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/DashboardTuiM17_3Tests.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_HELP.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_TUI_NAVIGATION.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_TUI_DASHBOARDS.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_TUI_COLUMNS.txt"
grep -q 'DashboardTerminalGuiBlackjack.Apri' "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
grep -q 'ConfrontoStrategieBlackjack.Esegui' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'ConfrontoConteggioBlackjack.Esegui' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'ConfrontoNumeroMazziBlackjack.Esegui' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'RunnerSessioneCasinoBlackjack' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'EsportatoreCsvSessioniBlackjack.Scrivi' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'EsportatoreCsvCasinoBlackjack.Scrivi' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q '^dashboard|Dashboard simulazioni|Alt+S|DashboardSimulazioni$' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_TUI_NAVIGATION.txt"
grep -q '^voce|round|puntato|profittoGiocatore|evGiocatore|rtp|margineBanco|varianzaRound|icMedia$' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_3_TUI_COLUMNS.txt"

# M17.4 presets, readable commands, insurance and UX compatibility contract.
test -f "$ROOT/src/BlackjackSimulator.Console/CatalogoPresetBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/NormalizzatoreComandiConsole.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/CompatibilitaUxTuiBlackjack.cs"
test -f "$ROOT/src/BlackjackSimulator.Console/SelettorePresetTerminalGuiBlackjack.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/ChiusuraTuiM17_4Tests.cs"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_HELP.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_PRESETS.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_TUI_NAVIGATION.txt"
test -f "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_TUI_COMPATIBILITY.txt"
grep -q '<VersionPrefix>0.17.4</VersionPrefix>' "$ROOT/Directory.Build.props"
grep -q 'NormalizzatoreComandiConsole.Normalizza' "$ROOT/src/BlackjackSimulator.Console/OpzioniConsole.cs"
grep -q 'CatalogoPresetBlackjack.CreaOpzioni' "$ROOT/src/BlackjackSimulator.Console/ApplicazioneTuiBlackjack.cs"
grep -q 'CreaStrategiaAssicurazione(configurazione.Assicurazione)' "$ROOT/src/BlackjackSimulator.Console/EsecutoreDashboardTuiBlackjack.cs"
grep -q 'LarghezzaMinima = 90' "$ROOT/src/BlackjackSimulator.Console/CompatibilitaUxTuiBlackjack.cs"
grep -q '^preset|Preset didattici|Ctrl+R|PresetDidattici$' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_TUI_NAVIGATION.txt"
grep -q '^casino-side-bet|Casino e side bet|Dashboard|True|' "$ROOT/tests/BlackjackSimulator.Core.Tests/Snapshots/M17_4_PRESETS.txt"

python3 - "$ROOT" <<'PY_M17'
import json
import pathlib
import re
import sys
root = pathlib.Path(sys.argv[1])
data = json.loads((root / 'docs/data/M16_1_PERFECT_PAIRS_REFERENCE_DATASET.json').read_text(encoding='utf-8'))
assert data['schema'] == 'blackjack-perfect-pairs-reference-v1'
assert len(data['casi']) == 4
six = [case for case in data['casi'] if case['numeroMazzi'] == 6]
assert len(six) == 1
assert abs(six[0]['valoreAttesoNettoPerUnita'] - (-43.0 / 311.0)) <= 1e-12

data_21 = json.loads((root / 'docs/data/M16_2_21_PLUS_3_REFERENCE_DATASET.json').read_text(encoding='utf-8'))
assert data_21['schema'] == 'blackjack-21-plus-3-reference-v1'
assert len(data_21['casi']) == 4
six_21 = [case for case in data_21['casi'] if case['numeroMazzi'] == 6]
assert len(six_21) == 1
assert abs(six_21[0]['valoreAttesoNettoPerUnita'] - (-28958.0 / 626665.0)) <= 1e-12

data_comparison = json.loads((root / 'docs/data/M16_3_SIDE_BET_COMPARISON_DATASET.json').read_text(encoding='utf-8'))
assert data_comparison['schema'] == 'blackjack-side-bet-didactic-dataset-v1'
assert len(data_comparison['confronti']) == 12
assert len(data_comparison['sensibilitaPaytable']) == 8
assert all(
    row['scenarioId'] == 'mazzi-6' and
    row['numeroMazzi'] == 6 and
    row['carteResidue'] == 312
    for row in data_comparison['sensibilitaPaytable']
)
six_comparison = [
    row for row in data_comparison['confronti']
    if row['scenarioId'] == 'mazzi-6' and row['categoriaScenario'] == 'numeroMazzi'
]
assert len(six_comparison) == 2
six_by_side_bet = {row['metriche']['tipoSideBet']: row['metriche'] for row in six_comparison}
assert set(six_by_side_bet) == {'perfectPairs', 'ventunoPiuTre'}
assert abs(six_by_side_bet['perfectPairs']['valoreAttesoNettoPerUnita'] - (-43.0 / 311.0)) <= 1e-12
assert abs(six_by_side_bet['ventunoPiuTre']['valoreAttesoNettoPerUnita'] - (-28958.0 / 626665.0)) <= 1e-12
count = 0
for path in (root / 'tests').rglob('*.cs'):
    source = path.read_text(encoding='utf-8')
    count += len(re.findall(r'\[Fact\]', source))
    count += len(re.findall(r'\[InlineData\(', source))
    count += len(re.findall(r'\[MemberData\(', source))
assert count >= 1155, f'expected at least 1155 cumulative test cases, found {count}'
PY_M17

echo "BLACKJACK SIMULATOR FULL VALIDATION PASSED"
