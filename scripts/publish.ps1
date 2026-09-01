[CmdletBinding()]
param()

$projectRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $projectRoot 'src\DesktopAssistant.UI\DesktopAssistant.UI.csproj'
$outputPath = Join-Path $projectRoot 'publish\Mireos-win-x64'
$expectedOutput = [IO.Path]::GetFullPath((Join-Path $projectRoot 'publish\Mireos-win-x64'))
$resolvedOutput = [IO.Path]::GetFullPath($outputPath)

if ($resolvedOutput -ne $expectedOutput) {
    throw "Ruta de publicación inesperada: $resolvedOutput"
}

if (Test-Path -LiteralPath $resolvedOutput) {
    Remove-Item -LiteralPath $resolvedOutput -Recurse -Force
}

dotnet publish $projectPath `
    --configuration Release `
    --runtime win-x64 `
    --self-contained false `
    --output $resolvedOutput `
    -p:PublishSingleFile=false `
    -p:PublishTrimmed=false `
    -p:PublishReadyToRun=false

if ($LASTEXITCODE -ne 0) {
    throw "La publicación ha fallado con código $LASTEXITCODE."
}

$executable = Join-Path $resolvedOutput 'Mireos.exe'
if (-not (Test-Path -LiteralPath $executable)) {
    throw "No se encontró el ejecutable publicado: $executable"
}

Write-Host "Publicación completada: $executable" -ForegroundColor Green
