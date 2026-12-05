param(
    [ValidatePattern('^[A-Za-z0-9._-]+\.exe$')]
    [string]$OutputName = 'BateriaHub.exe',
    [string]$OutputDirectory = 'artifacts/build'
)
$ErrorActionPreference = 'Stop'
$projectFolder = $PSScriptRoot
$compilerPath = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compilerPath)) { throw 'Compilador C# do .NET Framework não encontrado. Use Windows x64 com .NET Framework 4.8 ou posterior da família 4.x.' }
$version = (Get-Content -LiteralPath (Join-Path $projectFolder 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'VERSION precisa conter uma versão como 0.1.0.' }
$buildFolder = if ([IO.Path]::IsPathRooted($OutputDirectory)) { [IO.Path]::GetFullPath($OutputDirectory) } else { [IO.Path]::GetFullPath((Join-Path $projectFolder $OutputDirectory)) }
New-Item -ItemType Directory -Path $buildFolder -Force | Out-Null
$outputExe = Join-Path $buildFolder $OutputName
$versionSource = Join-Path $buildFolder 'BuildVersion.g.cs'
$versionCode = 'using System.Reflection;' + [Environment]::NewLine + '[assembly: AssemblyVersion("' + $version + '.0")]' + [Environment]::NewLine + '[assembly: AssemblyFileVersion("' + $version + '.0")]' + [Environment]::NewLine + '[assembly: AssemblyInformationalVersion("' + $version + '")]'
[IO.File]::WriteAllText($versionSource, $versionCode, [Text.UTF8Encoding]::new($false))
$manifest = Join-Path $buildFolder 'Build.app.manifest'
$manifestText = (Get-Content -LiteralPath (Join-Path $projectFolder 'app.manifest') -Raw).Replace('version="0.1.0.0"', ('version="' + $version + '.0"'))
[IO.File]::WriteAllText($manifest, $manifestText, [Text.UTF8Encoding]::new($false))
$sourceFiles = @('AssemblyInfo.cs', 'NativeHid.cs', 'WindowsDevices.cs', 'BatteryReaders.cs', 'BluetoothBattery.cs', 'CompatibilityForm.cs', 'Monitor.cs', 'Customization.cs', 'Alerts.cs', 'Theme.cs', 'NotificationLayout.cs', 'PopupForms.cs', 'TrayApplication.cs', 'Dashboard.cs', 'SettingsForm.cs', 'NotificationHistoryForm.cs', 'Tests.cs', 'Program.cs') | ForEach-Object { Join-Path $projectFolder $_ }
$sourceFiles += $versionSource
& $compilerPath /nologo /target:winexe /platform:x64 /optimize+ /utf8output /codepage:65001 "/out:$outputExe" "/win32manifest:$manifest" /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll $sourceFiles
if ($LASTEXITCODE -ne 0) { throw 'Falha ao compilar o BateriaHub.' }
Copy-Item -LiteralPath (Join-Path $projectFolder 'BateriaHub.exe.config.template') -Destination ($outputExe + '.config') -Force
foreach ($launcher in @('Iniciar.cmd', 'Abrir painel.cmd', 'Personalizar.cmd', 'Testar compatibilidade.cmd')) { Copy-Item -LiteralPath (Join-Path $projectFolder $launcher) -Destination (Join-Path $buildFolder $launcher) -Force }
Write-Host "Aplicativo v$version criado: $outputExe"
