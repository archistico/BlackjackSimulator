$ErrorActionPreference = 'Stop'

$root = Split-Path -Parent $PSScriptRoot

Get-ChildItem -Path $root -Directory -Recurse -Force |
    Where-Object { $_.Name -eq 'bin' -or $_.Name -eq 'obj' -or $_.Name -eq 'TestResults' } |
    Sort-Object FullName -Descending |
    ForEach-Object {
        Write-Host "Removing $($_.FullName)"
        Remove-Item -LiteralPath $_.FullName -Recurse -Force
    }

$validationReport = Join-Path $root '.validation-report-m8'
$probabilityValidationReport = Join-Path $root '.validation-probability-m12_4'
$validationFiles = @(
    (Join-Path $root '.validation-session-m9.json'),
    (Join-Path $root '.validation-session-m10.json'),
    (Join-Path $root '.validation-assessment-m11.json'),
    (Join-Path $root '.validation-assessment-m11.csv'),
    (Join-Path $root '.validation-assessment-m11_riepilogo.csv')
)
if (Test-Path -LiteralPath $validationReport) { Remove-Item -LiteralPath $validationReport -Recurse -Force }
if (Test-Path -LiteralPath $probabilityValidationReport) { Remove-Item -LiteralPath $probabilityValidationReport -Recurse -Force }
$validationFiles | ForEach-Object {
    if (Test-Path -LiteralPath $_) { Remove-Item -LiteralPath $_ -Force }
}

Write-Host 'Clean completed.'
