param([string]$Executable)
$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($Executable)) { $Executable = Join-Path $projectFolder 'artifacts/build/BateriaHub.exe' }
$exePath = (Resolve-Path -LiteralPath $Executable).Path
$reportPath = Join-Path (Split-Path -Parent $exePath) 'test-results.txt'
if (Test-Path -LiteralPath $reportPath) { Remove-Item -LiteralPath $reportPath -Force }
$process = Start-Process -FilePath $exePath -ArgumentList '--self-test' -WindowStyle Hidden -Wait -PassThru
if (-not (Test-Path -LiteralPath $reportPath)) { throw 'A execução não gerou o relatório de testes.' }
$lines = @(Get-Content -LiteralPath $reportPath)
foreach ($line in $lines) { Write-Host $line }
$passed = @($lines | Where-Object { $_ -like 'PASS *' }).Count
$failed = @($lines | Where-Object { $_ -like 'FAIL *' }).Count
if ($process.ExitCode -ne 0 -or $failed -gt 0 -or $passed -eq 0) { throw "Testes falharam: código $($process.ExitCode), $passed aprovados, $failed falhos." }
Write-Host "$passed verificações aprovadas."
[pscustomobject]@{ Passed = $passed; ReportPath = $reportPath }
