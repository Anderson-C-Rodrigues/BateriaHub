$ErrorActionPreference = 'Stop'
$projectFolder = Split-Path -Parent $PSScriptRoot
$version = (Get-Content -LiteralPath (Join-Path $projectFolder 'VERSION') -Raw).Trim()
if ($version -notmatch '^\d+\.\d+\.\d+$') { throw 'Versão inválida em VERSION.' }
if ($env:GITHUB_REF -like 'refs/tags/*' -and $env:GITHUB_REF -ne "refs/tags/v$version") { throw 'A tag não corresponde à versão do código.' }
$buildFolder = Join-Path $projectFolder ('artifacts/build-release-' + [Guid]::NewGuid().ToString('N'))
& (Join-Path $projectFolder 'build.ps1') -OutputDirectory $buildFolder | Out-Host
$binary = Join-Path $buildFolder 'BateriaHub.exe'
$tests = & (Join-Path $PSScriptRoot 'test.ps1') -Executable $binary
$fileVersion = (Get-Item -LiteralPath $binary).VersionInfo.FileVersion
if ($fileVersion -ne "$version.0") { throw 'A versão do executável não corresponde a VERSION.' }
$outputFolder = Join-Path $projectFolder "artifacts/releases/v$version"
New-Item -ItemType Directory -Path $outputFolder -Force | Out-Null
$packageFiles = @(
    $binary,
    ($binary + '.config'),
    (Join-Path $projectFolder 'Iniciar.cmd'),
    (Join-Path $projectFolder 'Abrir painel.cmd'),
    (Join-Path $projectFolder 'Personalizar.cmd'),
    (Join-Path $projectFolder 'Testar compatibilidade.cmd'),
    (Join-Path $projectFolder 'TESTE_EM_OUTRO_PC.md'),
    (Join-Path $projectFolder 'LEIA-ME.md'),
    (Join-Path $projectFolder 'LICENSE'),
    (Join-Path $projectFolder 'THIRD_PARTY_NOTICES.md'),
    (Join-Path $projectFolder 'VERSION')
)
foreach ($file in $packageFiles) { if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Arquivo do pacote não encontrado: $file" } }
$zipPath = Join-Path $outputFolder "BateriaHub-v$version-windows-x64.zip"
Compress-Archive -LiteralPath $packageFiles -DestinationPath $zipPath -CompressionLevel Optimal -Force
Add-Type -AssemblyName System.IO.Compression.FileSystem
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    $actual = @($archive.Entries | ForEach-Object { $_.FullName })
    $expected = @($packageFiles | ForEach-Object { Split-Path -Leaf $_ })
    $difference = @(Compare-Object ($expected | Sort-Object) ($actual | Sort-Object))
    if ($difference.Count -gt 0) { throw 'O ZIP contém arquivos fora da lista permitida ou está incompleto.' }
} finally { $archive.Dispose() }
$checksums = @(
    ((Get-FileHash -LiteralPath $zipPath -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + (Split-Path -Leaf $zipPath)),
    ((Get-FileHash -LiteralPath $binary -Algorithm SHA256).Hash.ToLowerInvariant() + '  BateriaHub.exe')
)
$checksumPath = Join-Path $outputFolder 'SHA256SUMS.txt'
[IO.File]::WriteAllLines($checksumPath, $checksums, [Text.UTF8Encoding]::new($false))
Copy-Item -LiteralPath (Join-Path $projectFolder 'CHANGELOG.md') -Destination (Join-Path $outputFolder 'RELEASE_NOTES.md') -Force
Write-Host "Pacote público pronto: $zipPath"
[pscustomobject]@{ Version = $version; ZipPath = $zipPath; ChecksumPath = $checksumPath; NotesPath = (Join-Path $outputFolder 'RELEASE_NOTES.md'); BinaryPath = $binary; TestCount = $tests.Passed }
