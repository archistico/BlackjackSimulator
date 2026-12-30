$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot
$solution = Join-Path $root 'BlackjackProbabilitySimulator.sln'
$reportPath = Join-Path $root '.validation-report-m8'
$transcriptPath = Join-Path $root '.validation-session-m10.json'
$assessmentJsonPath = Join-Path $root '.validation-assessment-m11.json'
$assessmentCsvPath = Join-Path $root '.validation-assessment-m11.csv'
$assessmentSummaryPath = Join-Path $root '.validation-assessment-m11_riepilogo.csv'
$probabilityValidationPath = Join-Path $root '.validation-probability-m12_4'

@(
    (Join-Path $root 'README.md'),
    (Join-Path $root 'docs\ARCHITECTURE.md'),
    (Join-Path $root 'docs\VALIDATION.md'),
    (Join-Path $root 'docs\REFERENCES.md'),
    (Join-Path $root 'docs\ROADMAP.md')
) | ForEach-Object {
    if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "Required documentation file missing: $_" }
}

# Visual Studio 2022 solution compatibility contract.
$solutionBytes = [System.IO.File]::ReadAllBytes($solution)
$bareLfCount = 0
for ($i = 0; $i -lt $solutionBytes.Length; $i++) {
    if ($solutionBytes[$i] -eq 10 -and ($i -eq 0 -or $solutionBytes[$i - 1] -ne 13)) {
        $bareLfCount++
    }
}
if ($bareLfCount -ne 0) {
    throw "BlackjackProbabilitySimulator.sln must use CRLF only; found $bareLfCount bare LF line endings."
}
if (($solutionBytes | Where-Object { $_ -eq 10 }).Count -eq 0) {
    throw 'BlackjackProbabilitySimulator.sln contains no CRLF line endings.'
}

$editorConfigPath = Join-Path $root '.editorconfig'
$gitAttributesPath = Join-Path $root '.gitattributes'
if (-not (Select-String -LiteralPath $editorConfigPath -Pattern '^\[\*\.sln\]$' -Quiet) -or
    -not (Select-String -LiteralPath $editorConfigPath -Pattern '^end_of_line\s*=\s*crlf$' -Quiet)) {
    throw '.editorconfig must enforce CRLF for *.sln.'
}
if (-not (Test-Path -LiteralPath $gitAttributesPath -PathType Leaf) -or
    -not (Select-String -LiteralPath $gitAttributesPath -Pattern '^\*\.sln\s+text\s+eol=crlf$' -Quiet)) {
    throw '.gitattributes must enforce CRLF checkout for *.sln.'
}

$solutionText = [System.IO.File]::ReadAllText($solution)
$legacySolutionFolderGuid = '66A26720-8FB5-11D2-AA7E-00C04F688DDE'
$solutionFolderGuid = '2150E333-8FDC-42A3-9474-1A3956D46DE8'
if ($solutionText -match [regex]::Escape($legacySolutionFolderGuid)) {
    throw "BlackjackProbabilitySimulator.sln contains the unsupported legacy solution-folder GUID $legacySolutionFolderGuid."
}
$solutionFolderProjectPattern = '(?m)^Project\(\"\{' + [regex]::Escape($solutionFolderGuid) + '\}\"\)'
$solutionFolderCount = [regex]::Matches($solutionText, $solutionFolderProjectPattern).Count
if ($solutionFolderCount -ne 4) {
    throw "BlackjackProbabilitySimulator.sln must declare exactly 4 Visual Studio solution folders with GUID $solutionFolderGuid; found $solutionFolderCount."
}

& (Join-Path $PSScriptRoot 'clean.ps1')

Push-Location $root
try {
    dotnet --info
    if ($LASTEXITCODE -ne 0) { throw 'dotnet --info failed.' }

    dotnet restore $solution
    if ($LASTEXITCODE -ne 0) { throw 'dotnet restore failed.' }

    dotnet build $solution -c Release --no-restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed.' }

    dotnet test $solution -c Release --no-build --blame-hang --blame-hang-timeout 2m --blame-hang-dump-type none
    if ($LASTEXITCODE -ne 0) { throw 'dotnet test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 12345 --saldo 100 --puntata 10 --strategia base --resa --carte 5
    if ($LASTEXITCODE -ne 0) { throw 'Base-strategy S17/3:2 console smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 54321 --saldo 100 --puntata 10 --strategia ingenua --pagamento-blackjack 1.2 --banco-pesca-soft17 --no-double --no-split --carte 0
    if ($LASTEXITCODE -ne 0) { throw 'Naive-strategy H17/6:5 console smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 24680 --saldo 100 --puntata 10 --strategia casuale --carte 0
    if ($LASTEXITCODE -ne 0) { throw 'Random-strategy console smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 112233 --round 1000 --puntata 10 --strategia base --resa
    if ($LASTEXITCODE -ne 0) { throw 'Monte Carlo session smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 445566 --round 250 --puntata 10 --confronta
    if ($LASTEXITCODE -ne 0) { throw 'Strategy comparison smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 778899 --round 1000 --puntata 10 --strategia conteggio --spread-max 8
    if ($LASTEXITCODE -ne 0) { throw 'Hi-Lo session smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 887766 --round 500 --puntata 10 --confronta-conteggio
    if ($LASTEXITCODE -ne 0) { throw 'Counting comparison smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 998877 --round 100 --puntata 10 --confronta-mazzi
    if ($LASTEXITCODE -ne 0) { throw 'Deck-count comparison smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --presets
    if ($LASTEXITCODE -ne 0) { throw 'M17.4 preset catalog smoke test failed.' }
    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- help preset
    if ($LASTEXITCODE -ne 0) { throw 'M17.4 contextual help smoke test failed.' }
    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- preset sessione-rapida --round 10 --seed 1714 --puntata 1
    if ($LASTEXITCODE -ne 0) { throw 'M17.4 preset override smoke test failed.' }
    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- confronta strategie --round 10 --seed 1715 --puntata 1
    if ($LASTEXITCODE -ne 0) { throw 'M17.4 readable comparison command smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --casino --seed 314159 --round 250 --giocatori 3 --puntata 10 --strategia base --assicurazione sempre --perfect-pairs 1 --ventuno-piu-tre 1
    if ($LASTEXITCODE -ne 0) { throw 'M7 casino and side-bet smoke test failed.' }

    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --casino --seed 271828 --round 250 --giocatori 2 --puntata 10 --strategia conteggio --spread-max 8 --assicurazione conteggio
    if ($LASTEXITCODE -ne 0) { throw 'M7 shared-table Hi-Lo smoke test failed.' }

    if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath -Recurse -Force }
    dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --seed 161803 --round 100 --puntata 1 --strategia base --giocatori 2 --perfect-pairs 0.25 --ventuno-piu-tre 0.25 --sessioni-report 2 --round-sessione-report 20 --punti-report 20 --report $reportPath
    if ($LASTEXITCODE -ne 0) { throw 'M8 didactic report smoke test failed.' }
    @(
        (Join-Path $reportPath 'index.html'),
        (Join-Path $reportPath 'LEGGIMI.txt'),
        (Join-Path $reportPath 'dati\report.json'),
        (Join-Path $reportPath 'dati\andamento.csv'),
        (Join-Path $reportPath 'dati\distribuzione_sessioni.csv'),
        (Join-Path $reportPath 'dati\confronto_strategie.csv'),
        (Join-Path $reportPath 'dati\confronto_conteggio.csv'),
        (Join-Path $reportPath 'dati\confronto_mazzi.csv'),
        (Join-Path $reportPath 'dati\confronto_penetrazione.csv'),
        (Join-Path $reportPath 'dati\andamento_casino.csv'),
        (Join-Path $reportPath 'dati\casino_side_bet.csv'),
        (Join-Path $reportPath 'grafici\andamento_capitale.svg'),
        (Join-Path $reportPath 'grafici\convergenza.svg'),
        (Join-Path $reportPath 'grafici\distribuzione_sessioni.svg'),
        (Join-Path $reportPath 'grafici\confronto_strategie.svg'),
        (Join-Path $reportPath 'grafici\confronto_conteggio.svg'),
        (Join-Path $reportPath 'grafici\confronto_mazzi.svg'),
        (Join-Path $reportPath 'grafici\confronto_penetrazione.svg'),
        (Join-Path $reportPath 'grafici\andamento_casino.svg'),
        (Join-Path $reportPath 'grafici\margini_casino.svg')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M8 report missing expected file: $_" }
    }
    Remove-Item -LiteralPath $reportPath -Recurse -Force

    $scriptedInput = @()
    1..16 | ForEach-Object { $scriptedInput += '' }
    1..20 | ForEach-Object { $scriptedInput += 's' }
    $scriptedInput | dotnet run --project 'src/BlackjackSimulator.Console' -c Release --no-build -- --gioca --seed 424242 --saldo 100 --puntata 10 --max-round-partita 1 --trascrizione $transcriptPath --valutazione-json $assessmentJsonPath --valutazione-csv $assessmentCsvPath
    if ($LASTEXITCODE -ne 0) { throw 'M10 assisted interactive CLI smoke test failed.' }
    if (-not (Test-Path -LiteralPath $transcriptPath -PathType Leaf)) { throw 'M10 transcript was not created.' }
    $transcript = Get-Content -LiteralPath $transcriptPath -Raw | ConvertFrom-Json
    if ($transcript.versioneSchema -ne 'blackjack-session-v3') { throw 'M13.2 transcript schema is invalid.' }
    if ($transcript.modalitaAssistente -ne 'assistito') { throw 'M10 assistant mode was not recorded.' }
    if ($transcript.round.Count -ne 1) { throw 'M10 interactive smoke test did not complete exactly one round.' }
    if ($transcript.profiloAssistente -ne 'valoreAttesoEsatto') { throw 'M13.2 EV assistant profile was not recorded.' }
    $decisioniEv = @($transcript.round | ForEach-Object { $_.decisioni } | Where-Object { $_.supportoEv -ne $null })
    if ($decisioniEv.Count -eq 0) { throw 'M13.2 transcript contains no EV support decision.' }
    if (-not (Test-Path -LiteralPath $assessmentJsonPath -PathType Leaf)) { throw 'M11 assessment JSON was not created.' }
    if (-not (Test-Path -LiteralPath $assessmentCsvPath -PathType Leaf)) { throw 'M11 assessment decisions CSV was not created.' }
    if (-not (Test-Path -LiteralPath $assessmentSummaryPath -PathType Leaf)) { throw 'M11 assessment summary CSV was not created.' }
    $assessment = Get-Content -LiteralPath $assessmentJsonPath -Raw | ConvertFrom-Json
    if ($assessment.versioneSchema -ne 'blackjack-assessment-v2') { throw 'M13.3 assessment schema is invalid.' }
    if ($assessment.decisioniTotali -lt 0) { throw 'M13.3 assessment decision count is invalid.' }
    if ($null -eq $assessment.valoreAtteso) { throw 'M13.3 assessment EV summary is missing.' }
    if ($assessment.valoreAtteso.decisioniValutate -lt 0) { throw 'M13.3 assessed EV decision count is invalid.' }
    if (-not (Select-String -LiteralPath $assessmentSummaryPath -Pattern 'perdita_ev_cumulativa' -Quiet)) { throw 'M13.3 assessment summary does not contain EV metrics.' }
    Remove-Item -LiteralPath $transcriptPath -Force
    Remove-Item -LiteralPath $assessmentJsonPath -Force
    Remove-Item -LiteralPath $assessmentCsvPath -Force
    Remove-Item -LiteralPath $assessmentSummaryPath -Force

    if (Test-Path -LiteralPath $probabilityValidationPath) { Remove-Item -LiteralPath $probabilityValidationPath -Recurse -Force }
    dotnet run --project 'tools/BlackjackSimulator.Probability.Validation' -c Release --no-build -- --output $probabilityValidationPath --ripetizioni 1 --budget-stati 5000000
    if ($LASTEXITCODE -ne 0) { throw 'M12.4 numerical validation tool failed.' }

    $probabilityReportPath = Join-Path $probabilityValidationPath 'validation-report.json'
    $probabilityBenchmarkPath = Join-Path $probabilityValidationPath 'benchmark.csv'
    $probabilityReadmePath = Join-Path $probabilityValidationPath 'LEGGIMI.txt'
    @($probabilityReportPath, $probabilityBenchmarkPath, $probabilityReadmePath) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M12.4 validation output missing expected file: $_" }
    }

    $probabilityReport = Get-Content -LiteralPath $probabilityReportPath -Raw | ConvertFrom-Json
    if ($probabilityReport.schema -ne 'blackjack-probability-validation-report-v1') { throw 'M12.4 validation report schema is invalid.' }
    if (-not $probabilityReport.validazione.tuttiSuperati) { throw 'M12.4 numerical references did not all pass.' }
    if ($probabilityReport.validazione.totale -ne 9) { throw 'M12.4 numerical reference count is invalid.' }
    if ($probabilityReport.benchmark.Count -ne 5) { throw 'M12.4 benchmark scenario count is invalid.' }

    $referenceDatasetPath = Join-Path $root 'docs\data\M12_4_REFERENCE_DATASET.json'
    $referenceDataset = Get-Content -LiteralPath $referenceDatasetPath -Raw | ConvertFrom-Json
    if ($referenceDataset.schema -ne 'blackjack-probability-reference-v1') { throw 'M12.4 reference dataset schema is invalid.' }
    if ($referenceDataset.dealer.Count -ne 2 -or $referenceDataset.player.Count -ne 6 -or $referenceDataset.split.Count -ne 1) {
        throw 'M12.4 reference dataset counts are invalid.'
    }
    Remove-Item -LiteralPath $probabilityValidationPath -Recurse -Force

    $coachingProject = Join-Path $root 'src\BlackjackSimulator.Coaching\BlackjackSimulator.Coaching.csproj'
    $coachingAdapter = Join-Path $root 'src\BlackjackSimulator.Coaching\Ev\AdapterValoreAttesoOsservabileBlackjack.cs'
    @($coachingProject, $coachingAdapter) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M13.1 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath $coachingAdapter -Pattern 'blackjack-observable-ev-adapter-v1' -Quiet)) {
        $contractModel = Join-Path $root 'src\BlackjackSimulator.Coaching\Ev\ModelliAdapterEvOsservabileBlackjack.cs'
        if (-not (Select-String -LiteralPath $contractModel -Pattern 'blackjack-observable-ev-adapter-v1' -Quiet)) {
            throw 'M13.1 adapter contract version is missing.'
        }
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Play\SupportoEvBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Coaching\Ev\ProviderSupportoEvOsservabileBlackjack.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M13.2 required file missing: $_" }
    }

    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Training\ModelliValutazioneBlackjack.cs') -Pattern 'blackjack-assessment-v2' -Quiet)) {
        throw 'M13.3 assessment schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreDistribuzioneComposizioniHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\DistribuzioneComposizioniResidueHiLoBlackjack.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M14.1 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\DistribuzioneComposizioniResidueHiLoBlackjack.cs') -Pattern 'blackjack-hilo-conditioned-composition-v1' -Quiet)) {
        throw 'M14.1 conditioned-composition schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatorePosterioriRangoHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\DistribuzionePosterioriRangoHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreValoreAttesoCondizionatoHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\RisultatoValoreAttesoCondizionatoHiLoBlackjack.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M14.2 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\DistribuzionePosterioriRangoHiLoBlackjack.cs') -Pattern 'blackjack-hilo-rank-posterior-v1' -Quiet)) {
        throw 'M14.2 rank-posterior schema version is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\RisultatoValoreAttesoCondizionatoHiLoBlackjack.cs') -Pattern 'blackjack-hilo-count-conditioned-ev-v1' -Quiet)) {
        throw 'M14.2 count-conditioned EV schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreIndiceHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ValutatorePuntoIndiceHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliIndiciHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CatalogoIndiciHiLoM6Blackjack.cs'),
        (Join-Path $root 'docs\data\M14_3_M6_INDEX_REFERENCE_DATASET.json')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M14.3 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliIndiciHiLoBlackjack.cs') -Pattern 'blackjack-hilo-index-generation-v1' -Quiet)) {
        throw 'M14.3 index-generation schema version is missing.'
    }
    $indexDataset = Get-Content -LiteralPath (Join-Path $root 'docs\data\M14_3_M6_INDEX_REFERENCE_DATASET.json') -Raw | ConvertFrom-Json
    if ($indexDataset.schema -ne 'blackjack-hilo-m6-index-reference-v1') { throw 'M14.3 M6 index dataset schema is invalid.' }
    if ($indexDataset.indices.Count -ne 15) { throw 'M14.3 M6 index reference count is invalid.' }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreFrequenzeTrueCountHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\StimatoreVantaggioFasceHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreConfrontoSpreadHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreCostoIndicePonderatoHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CatalogoSpreadHiLoM14_4Blackjack.cs'),
        (Join-Path $root 'docs\data\M14_4_SPREAD_REFERENCE_DATASET.json')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M14.4 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliFrequenzeSpreadHiLoBlackjack.cs') -Pattern 'blackjack-hilo-count-frequency-v1' -Quiet)) {
        throw 'M14.4 count-frequency schema version is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliFrequenzeSpreadHiLoBlackjack.cs') -Pattern 'blackjack-hilo-band-edge-profile-v1' -Quiet)) {
        throw 'M14.4 edge-profile schema version is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliFrequenzeSpreadHiLoBlackjack.cs') -Pattern 'blackjack-hilo-spread-comparison-v1' -Quiet)) {
        throw 'M14.4 spread-comparison schema version is missing.'
    }
    $spreadDataset = Get-Content -LiteralPath (Join-Path $root 'docs\data\M14_4_SPREAD_REFERENCE_DATASET.json') -Raw | ConvertFrom-Json
    if ($spreadDataset.schema -ne 'blackjack-hilo-spread-reference-v1') { throw 'M14.4 spread dataset schema is invalid.' }
    if ($spreadDataset.fasce.Count -ne 8) { throw 'M14.4 band count is invalid.' }
    if ($spreadDataset.spread.Count -ne 2) { throw 'M14.4 spread reference count is invalid.' }

    Write-Host

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\StimatoreMomentiRendimentoFasceHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreVarianzaSpreadHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliVarianzaSpreadHiLoBlackjack.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M15.1 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliVarianzaSpreadHiLoBlackjack.cs') -Pattern 'blackjack-hilo-band-return-moments-v1' -Quiet)) {
        throw 'M15.1 band-moments schema version is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliVarianzaSpreadHiLoBlackjack.cs') -Pattern 'blackjack-hilo-spread-variance-v1' -Quiet)) {
        throw 'M15.1 spread-variance schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreRischioBankrollHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliRischioBankrollHiLoBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\RischioBankrollHiLoM15_2Tests.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M15.2 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliRischioBankrollHiLoBlackjack.cs') -Pattern 'blackjack-hilo-bankroll-risk-v1' -Quiet)) {
        throw 'M15.2 bankroll-risk schema version is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliRischioBankrollHiLoBlackjack.cs') -Pattern 'blackjack-hilo-bankroll-risk-comparison-v1' -Quiet)) {
        throw 'M15.2 bankroll-risk comparison schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\CalcolatoreSizingRischioHiLoBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliSizingRischioHiLoBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\SizingRischioHiLoM15_3Tests.cs')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M15.3 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Probability\Counting\ModelliSizingRischioHiLoBlackjack.cs') -Pattern 'blackjack-hilo-risk-constrained-sizing-v1' -Quiet)) {
        throw 'M15.3 risk-constrained sizing schema version is missing.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ComposizionePerfectPairsBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliPerfectPairsBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\CalcolatorePerfectPairsBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\SimulatoreMonteCarloPerfectPairsBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\PerfectPairsEsattaM16_1Tests.cs'),
        (Join-Path $root 'docs\data\M16_1_PERFECT_PAIRS_REFERENCE_DATASET.json')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M16.1 required file missing: $_" }
    }
    $perfectPairsModels = Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliPerfectPairsBlackjack.cs'
    if (-not (Select-String -LiteralPath $perfectPairsModels -Pattern 'blackjack-perfect-pairs-exact-v1' -Quiet) -or
        -not (Select-String -LiteralPath $perfectPairsModels -Pattern 'blackjack-perfect-pairs-monte-carlo-v1' -Quiet) -or
        -not (Select-String -LiteralPath $perfectPairsModels -Pattern 'blackjack-perfect-pairs-comparison-v1' -Quiet)) {
        throw 'M16.1 Perfect Pairs schema versions are missing.'
    }
    $perfectPairsDataset = Get-Content -LiteralPath (Join-Path $root 'docs\data\M16_1_PERFECT_PAIRS_REFERENCE_DATASET.json') -Raw | ConvertFrom-Json
    if ($perfectPairsDataset.schema -ne 'blackjack-perfect-pairs-reference-v1') {
        throw 'M16.1 reference dataset schema is invalid.'
    }
    if ($perfectPairsDataset.casi.Count -ne 4) {
        throw 'M16.1 reference dataset must contain 4 deck-count cases.'
    }
    $casoSeiMazzi = @($perfectPairsDataset.casi | Where-Object { $_.numeroMazzi -eq 6 })
    if ($casoSeiMazzi.Count -ne 1 -or [Math]::Abs([double]$casoSeiMazzi[0].valoreAttesoNettoPerUnita - (-43.0 / 311.0)) -gt 1e-12) {
        throw 'M16.1 six-deck Perfect Pairs EV reference is invalid.'
    }
    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ComposizioneVentunoPiuTreBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliVentunoPiuTreBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\CalcolatoreVentunoPiuTreBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\SimulatoreMonteCarloVentunoPiuTreBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\VentunoPiuTreEsattaM16_2Tests.cs'),
        (Join-Path $root 'docs\data\M16_2_21_PLUS_3_REFERENCE_DATASET.json')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M16.2 required file missing: $_" }
    }
    $ventunoPiuTreModels = Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliVentunoPiuTreBlackjack.cs'
    if (-not (Select-String -LiteralPath $ventunoPiuTreModels -Pattern 'blackjack-21-plus-3-exact-v1' -Quiet) -or
        -not (Select-String -LiteralPath $ventunoPiuTreModels -Pattern 'blackjack-21-plus-3-monte-carlo-v1' -Quiet) -or
        -not (Select-String -LiteralPath $ventunoPiuTreModels -Pattern 'blackjack-21-plus-3-comparison-v1' -Quiet)) {
        throw 'M16.2 21+3 schema versions are missing.'
    }
    $ventunoPiuTreDataset = Get-Content -LiteralPath (Join-Path $root 'docs\data\M16_2_21_PLUS_3_REFERENCE_DATASET.json') -Raw | ConvertFrom-Json
    if ($ventunoPiuTreDataset.schema -ne 'blackjack-21-plus-3-reference-v1') {
        throw 'M16.2 reference dataset schema is invalid.'
    }
    if ($ventunoPiuTreDataset.casi.Count -ne 4) {
        throw 'M16.2 reference dataset must contain 4 deck-count cases.'
    }
    $casoVentunoSeiMazzi = @($ventunoPiuTreDataset.casi | Where-Object { $_.numeroMazzi -eq 6 })
    if ($casoVentunoSeiMazzi.Count -ne 1 -or [Math]::Abs([double]$casoVentunoSeiMazzi[0].valoreAttesoNettoPerUnita - (-28958.0 / 626665.0)) -gt 1e-12) {
        throw 'M16.2 six-deck 21+3 EV reference is invalid.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliConfrontoSideBetBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\CalcolatoreConfrontoSideBetBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\EsportatoreDatasetConfrontoSideBetBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\ConfrontoSideBetM16_3Tests.cs'),
        (Join-Path $root 'docs\data\M16_3_SIDE_BET_COMPARISON_DATASET.json')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M16.3 required file missing: $_" }
    }
    $sideBetComparisonModels = Join-Path $root 'src\BlackjackSimulator.Probability\SideBets\ModelliConfrontoSideBetBlackjack.cs'
    if (-not (Select-String -LiteralPath $sideBetComparisonModels -Pattern 'blackjack-side-bet-comparison-v1' -Quiet) -or
        -not (Select-String -LiteralPath $sideBetComparisonModels -Pattern 'blackjack-side-bet-paytable-sensitivity-v1' -Quiet) -or
        -not (Select-String -LiteralPath $sideBetComparisonModels -Pattern 'blackjack-side-bet-didactic-dataset-v1' -Quiet)) {
        throw 'M16.3 side-bet comparison schema versions are missing.'
    }
    $sideBetComparisonDataset = Get-Content -LiteralPath (Join-Path $root 'docs\data\M16_3_SIDE_BET_COMPARISON_DATASET.json') -Raw | ConvertFrom-Json
    if ($sideBetComparisonDataset.schema -ne 'blackjack-side-bet-didactic-dataset-v1') {
        throw 'M16.3 didactic dataset schema is invalid.'
    }
    if ($sideBetComparisonDataset.confronti.Count -ne 12) {
        throw 'M16.3 didactic dataset must contain 12 comparison rows.'
    }
    if ($sideBetComparisonDataset.sensibilitaPaytable.Count -ne 8) {
        throw 'M16.3 didactic dataset must contain 8 paytable-sensitivity rows.'
    }
    $sensibilitaConContestoErrato = @($sideBetComparisonDataset.sensibilitaPaytable | Where-Object {
        $_.scenarioId -ne 'mazzi-6' -or $_.numeroMazzi -ne 6 -or $_.carteResidue -ne 312
    })
    if ($sensibilitaConContestoErrato.Count -ne 0) {
        throw 'M16.3 paytable-sensitivity rows must preserve their six-deck scenario context.'
    }
    $confrontiSeiMazzi = @($sideBetComparisonDataset.confronti | Where-Object {
        $_.scenarioId -eq 'mazzi-6' -and $_.categoriaScenario -eq 'numeroMazzi'
    })
    if ($confrontiSeiMazzi.Count -ne 2) {
        throw 'M16.3 six-deck comparison rows are missing.'
    }
    $confrontoPerfectPairs = @($confrontiSeiMazzi | Where-Object { $_.metriche.tipoSideBet -eq 'perfectPairs' })
    $confrontoVentunoPiuTre = @($confrontiSeiMazzi | Where-Object { $_.metriche.tipoSideBet -eq 'ventunoPiuTre' })
    if ($confrontoPerfectPairs.Count -ne 1 -or
        [Math]::Abs([double]$confrontoPerfectPairs[0].metriche.valoreAttesoNettoPerUnita - (-43.0 / 311.0)) -gt 1e-12) {
        throw 'M16.3 six-deck Perfect Pairs comparison EV is invalid.'
    }
    if ($confrontoVentunoPiuTre.Count -ne 1 -or
        [Math]::Abs([double]$confrontoVentunoPiuTre[0].metriche.valoreAttesoNettoPerUnita - (-28958.0 / 626665.0)) -gt 1e-12) {
        throw 'M16.3 six-deck 21+3 comparison EV is invalid.'
    }

    @(
        (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\AiutoConsole.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CatalogoNavigazioneTui.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CompatibilitaTerminaleTui.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CatalogoAzioniTavoloTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\StatoTavoloTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\PresentatoreTavoloTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\ModelloConfigurazionePartitaTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\ConfiguratorePartitaTui.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\InterfacciaPartitaTerminalGuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\Properties\AssemblyInfo.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\FondazioneTuiM17_1Tests.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_1_HELP.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\TavoloTuiM17_2Tests.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_1_TUI_NAVIGATION.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_2_HELP.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_2_TUI_ACTIONS.txt'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CatalogoDashboardTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\ModelloConfigurazioneDashboardTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\PresentatoreDashboardTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\DashboardTerminalGuiBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\DashboardTuiM17_3Tests.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_HELP.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_TUI_NAVIGATION.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_TUI_DASHBOARDS.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_TUI_COLUMNS.txt'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CatalogoPresetBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\NormalizzatoreComandiConsole.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\CompatibilitaUxTuiBlackjack.cs'),
        (Join-Path $root 'src\BlackjackSimulator.Console\SelettorePresetTerminalGuiBlackjack.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\ChiusuraTuiM17_4Tests.cs'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_4_HELP.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_4_PRESETS.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_4_TUI_NAVIGATION.txt'),
        (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_4_TUI_COMPATIBILITY.txt')
    ) | ForEach-Object {
        if (-not (Test-Path -LiteralPath $_ -PathType Leaf)) { throw "M17.4 required file missing: $_" }
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'Directory.Build.props') -Pattern '<TargetFramework>net8.0</TargetFramework>' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'Directory.Build.props') -Pattern '<VersionPrefix>0.17.4</VersionPrefix>' -Quiet)) {
        throw 'M17.4 must preserve net8.0 and set version 0.17.4.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'Directory.Packages.props') -Pattern '<PackageVersion Include="Terminal.Gui" Version="1.19.0" />' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\BlackjackSimulator.Console.csproj') -Pattern '<PackageReference Include="Terminal.Gui" />' -Quiet)) {
        throw 'M17.2 Terminal.Gui 1.19.0 central package contract is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\OpzioniConsole.cs') -Pattern 'case "--tui"' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs') -Pattern 'Application\.Init\(\)' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs') -Pattern 'Application\.Shutdown\(\)' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs') -Pattern 'ConfiguratorePartitaTui\.Configura' -Quiet)) {
        throw 'M17.2 TUI lifecycle or native-game startup contract is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\InterfacciaPartitaTerminalGuiBlackjack.cs') -Pattern 'IInterfacciaPartitaBlackjack' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\InterfacciaPartitaTerminalGuiBlackjack.cs') -Pattern 'Enabled = contesto\.AzioniConsentite\.Contains' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\InterfacciaPartitaTerminalGuiBlackjack.cs') -Pattern 'CONSIGLIO / EV' -Quiet)) {
        throw 'M17.2 native table separation or allowed-action contract is missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_2_HELP.txt') -Pattern 'Terminal.Gui' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_2_TUI_ACTIONS.txt') -Pattern '^0\|Hit\|_Carta\|H$' -Quiet)) {
        throw 'M17.2 snapshots are invalid.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs') -Pattern 'DashboardTerminalGuiBlackjack\.Apri' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'ConfrontoStrategieBlackjack\.Esegui' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'ConfrontoConteggioBlackjack\.Esegui' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'ConfrontoNumeroMazziBlackjack\.Esegui' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'RunnerSessioneCasinoBlackjack' -Quiet)) {
        throw 'M17.3 dashboard execution contracts are missing.'
    }
    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'EsportatoreCsvSessioniBlackjack\.Scrivi' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'EsportatoreCsvCasinoBlackjack\.Scrivi' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_TUI_NAVIGATION.txt') -Pattern '^dashboard\|Dashboard simulazioni\|Alt\+S\|DashboardSimulazioni$' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_3_TUI_COLUMNS.txt') -Pattern '^voce\|round\|puntato\|profittoGiocatore\|evGiocatore\|rtp\|margineBanco\|varianzaRound\|icMedia$' -Quiet)) {
        throw 'M17.3 export or snapshot contracts are invalid.'
    }

    if (-not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\OpzioniConsole.cs') -Pattern 'NormalizzatoreComandiConsole\.Normalizza' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\ApplicazioneTuiBlackjack.cs') -Pattern 'CatalogoPresetBlackjack\.CreaOpzioni' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'src\BlackjackSimulator.Console\EsecutoreDashboardTuiBlackjack.cs') -Pattern 'CreaStrategiaAssicurazione\(configurazione\.Assicurazione\)' -Quiet) -or
        -not (Select-String -LiteralPath (Join-Path $root 'tests\BlackjackSimulator.Core.Tests\Snapshots\M17_4_TUI_NAVIGATION.txt') -Pattern '^preset\|Preset didattici\|Ctrl\+R\|PresetDidattici$' -Quiet)) {
        throw 'M17.4 preset, command, insurance or UX compatibility contract is invalid.'
    }

    $testCases = 0
    Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Filter '*.cs' -Recurse | ForEach-Object {
        $source = Get-Content -LiteralPath $_.FullName -Raw
        $testCases += ([regex]::Matches($source, '\[Fact\]')).Count
        $testCases += ([regex]::Matches($source, '\[InlineData\(')).Count
        $testCases += ([regex]::Matches($source, '\[MemberData\(')).Count
    }
    if ($testCases -lt 1135) {
        throw "M17.4 expected at least 1135 cumulative test cases; found $testCases."
    }

    Write-Host 'BLACKJACK SIMULATOR FULL VALIDATION PASSED'

}
finally {
    if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath -Recurse -Force }
    if (Test-Path -LiteralPath $transcriptPath) { Remove-Item -LiteralPath $transcriptPath -Force }
    if (Test-Path -LiteralPath $assessmentJsonPath) { Remove-Item -LiteralPath $assessmentJsonPath -Force }
    if (Test-Path -LiteralPath $assessmentCsvPath) { Remove-Item -LiteralPath $assessmentCsvPath -Force }
    if (Test-Path -LiteralPath $assessmentSummaryPath) { Remove-Item -LiteralPath $assessmentSummaryPath -Force }
    if (Test-Path -LiteralPath $probabilityValidationPath) { Remove-Item -LiteralPath $probabilityValidationPath -Recurse -Force }
    Pop-Location
}
